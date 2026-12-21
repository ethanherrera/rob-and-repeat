using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class CareerTests
    {
        string dir;
        string Main => Path.Combine(dir,"career.json");
        SaveManager saves;

        [SetUp] public void Setup()
        {
            dir = Path.Combine(Path.GetTempPath(),"rr-tests-"+Guid.NewGuid());
            saves = new SaveManager(dir);
        }

        [TearDown] public void Cleanup()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir,true);
        }

        [Test]
        public void NewCareerStartsWithFiveOfEachToolAndEmptyDuffles()
        {
            var data = GameSaveData.NewCareer();
            Assert.IsTrue(SaveValidator.Valid(data));
            foreach (var grid in new[]{data.inventory.pack,data.inventory.stash})
            {

                Assert.IsTrue(grid.IsDuffle(0));
                Assert.AreEqual(0,grid.Value);
            }
            var pack=data.inventory.pack;
            Assert.AreEqual(3,pack.Count);
            Assert.AreEqual(5,pack.PickCount);
            Assert.AreEqual(5,pack.ItemAt(pack.ZipTieIndex).Quantity);
            Assert.AreEqual(1,data.inventory.stash.Count);
            Assert.IsEmpty(data.garageDrops);
            Assert.IsTrue(data.spareIssued);
            Assert.IsNull(data.savedUtc);
            Assert.AreNotEqual(data.careerId,GameSaveData.NewCareer().careerId);
            Assert.IsFalse(File.Exists(Main));
        }

        [Test]
        public void LoadingDoesNotRefillStarterTools()
        {
            var data=GameSaveData.NewCareer();
            Assert.IsTrue(data.inventory.pack.UsePick());
            Assert.IsTrue(data.inventory.pack.UseZipTie());
            Assert.IsTrue(saves.TrySave(data));
            var pack=saves.Load(null).inventory.pack;
            Assert.AreEqual(4,pack.PickCount);
            Assert.AreEqual(4,pack.ItemAt(pack.ZipTieIndex).Quantity);
        }

        [Test]
        public void PreviousHeatFieldIsIgnoredAndRemovedOnResave()
        {
            var data=GameSaveData.NewCareer();
            var old="{\"heat\":9,"+JsonUtility.ToJson(data).Substring(1);
            var restored=JsonUtility.FromJson<GameSaveData>(old);
            Assert.IsTrue(SaveValidator.Valid(restored));
            Assert.AreEqual(JsonUtility.ToJson(data),JsonUtility.ToJson(restored));
        }

        [Test]
        public void OlderWeaponSelectionIsIgnoredWithoutLosingOwnedWeapons()
        {
            var data = GameSaveData.NewCareer();
            var old = "{\"selectedSlot\":2," + JsonUtility.ToJson(data).Substring(1);
            var restored = JsonUtility.FromJson<GameSaveData>(old);
            Assert.IsTrue(SaveValidator.Valid(restored));
            Assert.AreEqual(JsonUtility.ToJson(data),JsonUtility.ToJson(restored));
        }

        [Test]
        public void EquipmentRoundTripsByDefinitionAndRejectsUnknownOrDuplicateWeapons()
        {
            var data=GameSaveData.NewCareer();
            (data.slot1,data.slot2)=(data.slot2,data.slot1);
            Assert.IsTrue(saves.TrySave(data));
            var restored=saves.Load(null);
            Assert.AreEqual(data.slot1.uuid,restored.slot1.uuid);
            Assert.AreEqual(data.slot1.definitionId,restored.slot1.definitionId);
            restored.slot1.definitionId=restored.slot2.definitionId;
            Assert.IsFalse(SaveValidator.Valid(restored));
            restored.slot1.definitionId="unknown_weapon";
            Assert.IsFalse(SaveValidator.Valid(restored));
        }

        [Test]
        public void OnlyManualSaveCommitsAndAllOwnersRoundTrip()
        {
            var data = saves.Load(null);
            // Start this transfer scenario with one empty duffle in each grid.
            data.inventory.pack=new Backpack();
            var bag = data.inventory.pack;
            Assert.IsTrue(bag.AddDuffle(0));
            var stash = data.inventory.stash;
            Assert.IsTrue(bag.Pack());
            string cash = bag.ItemAt(0).cashIds.Single();
            Assert.IsTrue(bag.Withdraw(0));
            Assert.AreEqual(cash,bag.ItemAt(1).uuid);
            Assert.IsTrue(bag.MoveToDuffle(1));
            Assert.AreEqual(cash,bag.ItemAt(0).cashIds.Single());
            Assert.IsTrue(bag.QuickTransfer(0,stash));
            Assert.IsTrue(bag.Pack());
            Assert.IsTrue(bag.Move(0,new Vector2Int(3,1),true));
            data.garageDrops.Add(new FloorItem { item=stash.ItemAt(0), position=new Vector3(-1,.17f,2),
                rotation=Quaternion.Euler(1,87,5) });
            stash.Discard(0);
            Assert.IsFalse(File.Exists(Main));
            Assert.IsTrue(saves.TrySave(data));
            string expected = JsonUtility.ToJson(data);
            bag.Discard(0);
            var restored = new SaveManager(dir).Load(null);
            Assert.AreEqual(expected,JsonUtility.ToJson(restored));
            Assert.AreEqual(100,restored.inventory.pack.Value);
            Assert.AreEqual(100,restored.inventory.stash.Value);
            Assert.AreEqual(cash,restored.inventory.stash.ItemAt(0).cashIds.Single());
            Assert.AreEqual(new RectInt(3,1,1,2),restored.inventory.pack[0]);
        }

        [Test]
        public void LegacyMigrationPreservesRotationsContentsAndIssuedSpare()
        {
            const string json = @"{""pack"":{""large"":false,""slots"":[{""x"":2,""y"":1,""width"":1,""height"":2}],""duffles"":[]},
                ""stash"":{""large"":true,""slots"":[{""x"":4,""y"":0,""width"":2,""height"":2}],""duffles"":[{""slot"":0,""cash"":800}]},""spareIssued"":true}";
            var data = SaveMigrator.FromLegacy(json);
            Assert.AreEqual(new RectInt(2,1,1,2),data.inventory.pack[0]);
            Assert.AreEqual(1,data.inventory.stash.Count);
            Assert.AreEqual(800,data.inventory.stash.Value);
            Assert.IsTrue(saves.TrySave(data));
            Assert.AreEqual(data.careerId,saves.Load(json).careerId);
        }

        [Test]
        public void InvalidIdentityAndContentsCannotReplaceSave()
        {
            var data = saves.Load(null);
            Assert.IsTrue(saves.TrySave(data));
            var before = File.ReadAllBytes(Main);
            data.inventory.pack.ItemAt(0).cashIds.Add(data.slot1.uuid);
            Assert.IsFalse(saves.TrySave(data));
            CollectionAssert.AreEqual(before,File.ReadAllBytes(Main));
            data.inventory.pack.ItemAt(0).cashIds.Clear();
            for(int i=0;i<11;i++) data.inventory.pack.ItemAt(0).cashIds.Add(Guid.NewGuid().ToString());
            Assert.IsFalse(SaveValidator.Valid(data));
        }

        [Test]
        public void InterruptedWriteDoesNotChangeLastSave()
        {
            var data = saves.Load(null);
            Assert.IsTrue(saves.TrySave(data));
            var timestamp = data.savedUtc;
            data.inventory.pack.Pack();
            Directory.CreateDirectory(Path.Combine(dir,"career.tmp"));
            Assert.IsFalse(saves.TrySave(data));
            Assert.AreEqual(timestamp,data.savedUtc);
            Assert.AreEqual(0,saves.Load(null).inventory.pack.Value);
        }

        [Test]
        public void CorruptPrimaryRecoversWithoutRotatingDamageOverBackup()
        {
            var data = saves.Load(null);
            for (int i=0;i<3;i++)
            {
                data.inventory.pack.Pack();
                Assert.IsTrue(saves.TrySave(data));
            }
            File.WriteAllText(Main,"broken");
            var restored = saves.Load(null);
            Assert.IsTrue(saves.Recovered);
            Assert.AreEqual(200,restored.inventory.pack.Value);
            Assert.IsTrue(saves.TrySave(restored));
            File.Delete(Main);
            Assert.AreEqual(200,saves.Load(null).inventory.pack.Value);
        }

        [Test]
        public void UnreadableCareerIsProtected()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Main,"{}");
            var fallback = saves.Load(null);
            Assert.IsTrue(saves.WriteBlocked);
            Assert.IsFalse(saves.TrySave(fallback));
            Assert.AreEqual("{}",File.ReadAllText(Main));
        }

        [Test]
        public void ThreeSlotsKeepIndependentSnapshotsAndLaunchNewest()
        {
            var data = saves.Load(null);
            for (int i=1;i<=3;i++)
            {
                data.inventory.pack.Pack();
                Assert.IsTrue(saves.TrySave(data,saves.Inspect(i)));
            }
            Assert.IsTrue(File.Exists(Main));
            for (int i=1;i<=3;i++)
            {
                Assert.IsTrue(saves.TryLoad(saves.Inspect(i),out var loaded));
                Assert.AreEqual(i*100,loaded.inventory.pack.Value);
            }
            Assert.AreEqual(300,new SaveManager(dir).Load(null).inventory.pack.Value);
            Assert.IsTrue(saves.TrySave(GameSaveData.NewCareer(),saves.Inspect(2)));
            Assert.AreEqual(0,new SaveManager(dir).Load(null).inventory.pack.Value);
            Assert.IsTrue(saves.TryDelete(saves.Inspect(2)));
            Assert.IsNull(saves.Inspect(2).Data);
            Assert.IsFalse(File.Exists(Path.Combine(dir,"career-2.backup.json")));
            Assert.AreEqual(100,saves.Inspect(1).Data.inventory.pack.Value);
            Assert.AreEqual(300,saves.Inspect(3).Data.inventory.pack.Value);
        }

        [Test]
        public void StaleConfirmationCannotChangeAReplacedSlot()
        {
            var empty = saves.Inspect(3);
            Assert.IsTrue(saves.TrySave(GameSaveData.NewCareer(),empty));
            Assert.IsFalse(saves.TrySave(GameSaveData.NewCareer(),empty));
            var shown = saves.Inspect(3);
            var newer = GameSaveData.NewCareer();
            Assert.IsTrue(saves.TrySave(newer,shown));
            Assert.IsFalse(saves.TryDelete(shown));
            Assert.IsFalse(saves.TrySave(GameSaveData.NewCareer(),shown));
            Assert.IsFalse(saves.TryLoad(shown,out _));
            Assert.AreEqual(newer.careerId,saves.Inspect(3).Data.careerId);
        }

        [Test]
        public void DeleteLastSlotRemovesBackupAndRetiresLegacyImport()
        {
            var data = saves.Load(null);
            Assert.IsTrue(saves.TrySave(data,saves.Inspect(1)));
            Assert.IsTrue(saves.TrySave(data,saves.Inspect(1)));
            Assert.IsTrue(saves.TryDelete(saves.Inspect(1)));
            Assert.IsFalse(File.Exists(Main));
            Assert.IsFalse(File.Exists(Path.Combine(dir,"career.backup.json")));
            var restarted = new SaveManager(dir);
            Assert.AreNotEqual(data.careerId,restarted.Load("invalid retired legacy").careerId);
            Assert.IsFalse(restarted.WriteBlocked);
            Assert.IsTrue(restarted.TrySave(data,restarted.Inspect(1)));
        }

        [Test]
        public void CorruptSlotDoesNotBlockOtherSlots()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Main,"{}");
            var blocked = saves.Inspect(1);
            Assert.IsTrue(blocked.Unavailable);
            Assert.IsFalse(saves.TryDelete(blocked));
            Assert.IsFalse(saves.TrySave(GameSaveData.NewCareer(),blocked));
            var other = GameSaveData.NewCareer();
            Assert.IsTrue(saves.TrySave(other,saves.Inspect(2)));
            Assert.AreEqual(other.careerId,saves.Load(null).careerId);
            Assert.AreEqual("{}",File.ReadAllText(Main));
        }

        // An intentional schema change requires a migration decision and updated round-trip examples.
        [TestCase(typeof(GameSaveData),"formatVersion careerId gameVersion savedUtc inventory garageDrops slot1 slot2 spareIssued")]
        [TestCase(typeof(GarageInventory),"pack stash")]
        [TestCase(typeof(Backpack),"slots large items")]
        [TestCase(typeof(ItemInstance),"uuid definitionId cashIds changeCount extraIds")]
        [TestCase(typeof(FloorItem),"item position rotation")]
        public void PersistentFieldsAreReviewed(Type type, string expected)
        {
            var fields = type.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
                .Where(f => !typeof(Delegate).IsAssignableFrom(f.FieldType) && !f.IsNotSerialized).ToArray();
            foreach (var f in fields)
                Assert.IsTrue(f.IsPublic || f.IsDefined(typeof(SerializeField)),f.Name+" needs serialization or explicit exclusion");
            CollectionAssert.AreEquivalent(expected.Split(' '),fields.Select(f=>f.Name));
        }
    }
}
