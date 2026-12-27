using System;
using System.IO;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed class SaveManager
    {
        public const int SlotCount = 3;
        readonly SaveFileStore[] files = new SaveFileStore[SlotCount];
        readonly string deletedMarker;
        public bool WriteBlocked { get; private set; }
        public bool Recovered { get; private set; }

        public SaveManager(string path)
        {
            for (int i=0;i<SlotCount;i++) files[i] = new SaveFileStore(path,i+1);
            deletedMarker = Path.Combine(path,"legacy-retired");
        }

        public sealed class Slot
        {
            public int Number { get; }
            public GameSaveData Data { get; }
            public bool Unavailable { get; }
            public bool Backup { get; }
            internal Slot(int number, GameSaveData data, bool backup=false, bool unavailable=false)
            {
                Number=number;
                Data=data;
                Backup=backup;
                Unavailable=unavailable;
            }
        }

        public Slot Inspect(int number)
        {
            if (number<1 || number>SlotCount) throw new ArgumentOutOfRangeException(nameof(number));
            try
            {
                var data = files[number-1].Load(out bool recovered);
                return new Slot(number,data,recovered);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Save slot {number} is protected. {ex.Message}");
                return new Slot(number,null,unavailable:true);
            }
        }

        public GameSaveData Load(string legacy)
        {
            Slot latest = null;
            bool damaged = false;
            for (int i=1;i<=SlotCount;i++)
            {
                var slot = Inspect(i);
                damaged |= slot.Unavailable;
                if (slot.Data != null && (latest == null ||
                    string.CompareOrdinal(slot.Data.savedUtc,latest.Data.savedUtc)>0)) latest = slot;
            }
            WriteBlocked = damaged && latest == null;
            Recovered = latest?.Backup == true;
            if (latest != null) return latest.Data;
            if (damaged || legacy == null || File.Exists(deletedMarker)) return GameSaveData.NewCareer();
            try { return SaveMigrator.FromLegacy(legacy); }
            catch (Exception ex)
            {
                WriteBlocked = true;
                Debug.LogWarning("Legacy inventory unavailable. " + ex.Message);
                return GameSaveData.NewCareer();
            }
        }

        // Confirmations apply to the exact revision the player saw.
        bool Unchanged(Slot shown, out GameSaveData data)
        {
            var now = Inspect(shown.Number);
            data = now.Data;
            return !shown.Unavailable && !now.Unavailable && shown.Data?.careerId == data?.careerId &&
                shown.Data?.savedUtc == data?.savedUtc;
        }

        public bool TryLoad(Slot shown, out GameSaveData data)
        {
            if (Unchanged(shown,out data) && data != null) return true;
            data = null;
            return false;
        }

        public bool TryDelete(Slot shown)
        {
            if (!TryLoad(shown,out _)) return false;
            try
            {
                // Deleting the final slot must not re-import the old PlayerPrefs snapshot.
                if (!File.Exists(deletedMarker)) File.WriteAllText(deletedMarker,"1");
                files[shown.Number-1].Delete();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Could not delete save. " + ex.Message);
                return false;
            }
        }

        public bool TrySave(GameSaveData data) => !WriteBlocked && TrySave(data,Inspect(1));

        public bool TrySave(GameSaveData data, Slot shown)
        {
#if UNITY_EDITOR || DEBUG
            if(data?.DebugTainted==true) return false;
#endif
            if (data == null || !Unchanged(shown,out _)) return false;
            string version = data.gameVersion, timestamp = data.savedUtc;
            try
            {
                data.progress.AppraiseCareer(data);
                data.gameVersion = Application.version;
                data.savedUtc = DateTime.UtcNow.ToString("O");
                files[shown.Number-1].Write(data);
                WriteBlocked = Recovered = false;
                return true;
            }
            catch (Exception ex)
            {
                data.gameVersion = version;
                data.savedUtc = timestamp;
                Debug.LogWarning("Game save failed. " + ex.Message);
                return false;
            }
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class GameSession
    {
        static GameSaveData current;
        internal enum Job { Corner, Market, Royale, MissionBend, Airport, Hotel, Train, Ship, Museum }
        internal static Job Selected;
        internal static bool MarketSelected
        {
            get => Selected==Job.Market;
            set => Selected=value ? Job.Market : Job.Corner;
        }
        // Keep old site IDs for existing test scenarios. Only districts appear at the garage.
        internal static int MapIndex
        {
            get
            {
                for (int i=0;i<AlphaLevel.Maps.Length;i++)
                    if (AlphaLevel.Maps[i].job==Selected) return i;
                return -1;
            }
        }
        internal static Job Destination(int row) => row==0 ? Job.MissionBend : AlphaLevel.Maps[row-1].job;
        internal static string JobName => Selected switch
        {
            Job.MissionBend=>"SAN ROSARIO", Job.Royale=>"ROYALE", Job.Market=>"8/12 MARKET",
            Job.Corner=>"CORNER SHOP", _=>AlphaLevel.Maps[MapIndex].title
        };
        static SaveManager manager;
        internal static SaveManager Saves => manager ??= new SaveManager(Path.Combine(Application.persistentDataPath,"Saves"));
        internal static GameSaveData Current => current ??= Saves.Load(null);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            RaidFacts.Active=null;
            current = null;
            MarketSelected = false;
            manager = null;
        }

        // The controller retains a serialized copy through Editor script reloads.
        internal static void Reattach(GameSaveData data) => current = data;
    }
}
