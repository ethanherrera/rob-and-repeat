using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed class SaveFileStore
    {
        [Serializable] sealed class Envelope { public string payload, checksum; }
        [Serializable] sealed class FormatTwo { public ItemInstance equippedMagazine=null; }
        readonly string directory, primary, backup, staging;
        public SaveFileStore(string directory, int slot = 1)
        {
            this.directory = directory;
            if (slot < 1 || slot > SaveManager.SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            string name = slot == 1 ? "career" : "career-" + slot;
            primary = Path.Combine(directory,name+".json");
            backup = Path.Combine(directory,name+".backup.json");
            staging = Path.Combine(directory,name+".tmp");
        }

        internal void Delete()
        {
            // Remove the fallback first so a deleted primary cannot return on restart.
            File.Delete(staging);
            File.Delete(backup);
            File.Delete(primary);
        }

        static string Checksum(string json)
        {
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(json)));
        }

        static GameSaveData Read(string path, string expected = null)
        {
            var file = JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
            if (file?.payload == null || file.checksum != Checksum(file.payload) ||
                (expected != null && expected != file.payload)) throw new InvalidDataException("Damaged career file");
            var data = JsonUtility.FromJson<GameSaveData>(file.payload);
            if (data != null && data.formatVersion > GameSaveData.CurrentVersion)
                throw new NotSupportedException("Career requires a newer game version");
            if (data?.formatVersion==2)
            {
                var magazine=JsonUtility.FromJson<FormatTwo>(file.payload).equippedMagazine;
                if (magazine==null) throw new InvalidDataException("Missing magazine");
                data.equippedMagazine=magazine;
                data.formatVersion=GameSaveData.CurrentVersion;
            }
            if (data?.formatVersion==1)
            {
                data.equippedMagazine=ItemInstance.LoadedMagazine();
                data.formatVersion=GameSaveData.CurrentVersion;
            }
            if (!SaveValidator.Valid(data) || string.IsNullOrEmpty(data.gameVersion) ||
                !DateTime.TryParseExact(data.savedUtc,"O",System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind,out _))
                throw new InvalidDataException("Invalid career data");
            return data;
        }

        static bool Damaged(Exception ex) => ex is InvalidDataException || ex is ArgumentException;

        public GameSaveData Load(out bool recovered)
        {
            recovered = false;
            if (File.Exists(primary))
            {
                try { return Read(primary); }
                catch (Exception ex) when (Damaged(ex) && File.Exists(backup)) { }
            }
            if (!File.Exists(backup)) return null;
            recovered = true;
            return Read(backup);
        }

        public void Write(GameSaveData data)
        {
            if (!SaveValidator.Valid(data)) throw new InvalidDataException("Invalid career snapshot");
            string payload = JsonUtility.ToJson(data);
            var file = new Envelope { payload = payload, checksum = Checksum(payload) };
            Directory.CreateDirectory(directory);
            // Never rotate a damaged primary over the last readable backup.
            bool preserveBackup = false;
            if (File.Exists(primary))
            {
                try { Read(primary); }
                catch (Exception ex) when (Damaged(ex)) { Read(backup); preserveBackup = true; }
            }
            using (var stream = new FileStream(staging,FileMode.Create,FileAccess.Write,FileShare.None))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(file));
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
            Read(staging,payload);
            if (File.Exists(primary)) File.Replace(staging,primary,preserveBackup ? null : backup);
            else File.Move(staging,primary);
        }
    }
}
