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
            Assert.AreEqual(7,pack.Count);
            Assert.AreEqual(5,pack.PickCount);
            Assert.AreEqual(5,pack.ItemAt(pack.ZipTieIndex).Quantity);
            Assert.AreEqual(1,data.inventory.stash.Count);
            Assert.IsEmpty(data.garageDrops);
            Assert.IsTrue(data.spareIssued);
            Assert.IsNull(data.savedUtc);
            Assert.AreNotEqual(data.careerId,GameSaveData.NewCareer().careerId);
            Assert.IsFalse(File.Exists(Main));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TutorialChoiceAndProgressSurviveManualSave(bool enabled)
        {
            var data=GameSaveData.NewCareer();
            data.tutorialEnabled=enabled;
            data.lessons=Lesson.Move|Lesson.Pack;
            Assert.IsTrue(saves.TrySave(data));
            var saved=saves.Load(null);
            Assert.AreEqual(enabled,saved.tutorialEnabled);
            Assert.AreEqual(data.lessons,saved.lessons);
            saved.lessons=(Lesson)(1<<29);
            Assert.IsFalse(SaveValidator.Valid(saved));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MedicineSeedPurchaseAndSavePreserveIndividualDoses(bool shot)
        {
            var data=GameSaveData.NewCareer();
            var inv=data.inventory;
            var id=GarageInventory.MedicineId(shot);
            int index=inv.pack.SmallestStack(id);
            var item=inv.pack.ItemAt(index);
            Assert.AreEqual(5,item.Quantity);
            Assert.AreEqual(10,item.MaxQuantity);
            Assert.AreEqual(1,inv.pack[index].width*inv.pack[index].height);
            Assert.IsFalse(inv.BuyMedicine(shot));
            Assert.IsTrue(inv.pack.UseTool(index));
            Assert.IsTrue(inv.pack.QuickTransfer(index,inv.stash));
            for (int i=0;i<10;i++) Assert.True(inv.stash.Pack());
            for (int i=0;i<6;i++) Assert.True(inv.BuyMedicine(shot));
            Assert.AreEqual(1000-6*GarageInventory.MedicinePrice(shot),inv.stash.Value);
            Assert.True(saves.TrySave(data));
            var saved=saves.Load(null).inventory;
            Assert.AreEqual(-1,saved.pack.SmallestStack(id));
            var restored=saved.stash.ItemAt(saved.stash.SmallestStack(id));
            Assert.AreEqual(10,restored.Quantity);
            Assert.AreEqual(item.uuid,restored.uuid);
            CollectionAssert.AreEqual(item.extraIds,restored.extraIds);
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
            var gear=WeaponLoadout.Load(data);
            var knife=data.slot1;
            var pistol=data.slot2;
            var magazine=data.equippedMagazine;
            Assert.IsFalse(gear.Swap(data,1,1));
            Assert.IsFalse(gear.Swap(data,1,3));
            Assert.IsFalse(gear.Swap(data,2,0));
            Assert.IsTrue(gear.Swap(data,1,2));
            Assert.AreSame(pistol,data.slot1);
            Assert.AreSame(knife,data.slot2);
            Assert.AreSame(magazine,data.equippedMagazine);
            Assert.AreEqual("R19 / Kitchen Knife / Fists",gear.Names);
            Assert.IsTrue(saves.TrySave(data));
            var restored=saves.Load(null);
            Assert.AreEqual(data.slot1.uuid,restored.slot1.uuid);
            Assert.AreEqual(data.slot1.definitionId,restored.slot1.definitionId);
            Assert.AreEqual(knife.uuid,restored.slot2.uuid);
            Assert.AreEqual(magazine.uuid,restored.equippedMagazine.uuid);
            var loaded=WeaponLoadout.Load(restored);
            Assert.AreEqual(1,loaded.Find(WeaponType.Pistol).Key);
            Assert.AreEqual(2,loaded.Find(WeaponType.Knife).Key);
            Assert.AreEqual(3,loaded.Find(WeaponType.Fists).Key);
            Assert.AreEqual(1,WeaponLoadout.Load(GameSaveData.NewCareer()).Find(WeaponType.Knife).Key);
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

        [Test]
        public void MagazineOwnershipSurvivesColdLoadAndRejectsDuplicateAndOverfilledRounds()
        {
            var data=GameSaveData.NewCareer();
            var ammo=new PistolAmmo(data.inventory.pack,data.equippedMagazine);
            ammo.Fire();
            ammo.Reload();
            data.equippedMagazine=ammo.Equipped;
            Assert.IsTrue(saves.TrySave(data));
            var loaded=new SaveManager(dir).Load(null);
            Assert.AreEqual(JsonUtility.ToJson(data),JsonUtility.ToJson(loaded));
            Assert.AreEqual(14,loaded.inventory.pack.ItemAt(3).Rounds);
            loaded.equippedMagazine.extraIds.Add(Guid.NewGuid().ToString("D"));
            Assert.IsFalse(SaveValidator.Valid(loaded));
            loaded.equippedMagazine.PopId();
            loaded.equippedMagazine.extraIds[0]=loaded.inventory.pack.ItemAt(3).extraIds[0];
            Assert.IsFalse(SaveValidator.Valid(loaded));
        }

        [Test]
        public void FormatOneGetsOneLoadedMagazineWithoutChangingGrid()
        {
            var data=GameSaveData.NewCareer();
            data.inventory.pack.Discard(4);
            data.inventory.pack.Discard(3);
            data.gameVersion="legacy";
            data.savedUtc=DateTime.UtcNow.ToString("O");
            data.formatVersion=1;
            var payload=JsonUtility.ToJson(data).Replace(",\"inserted\":["+JsonUtility.ToJson(data.equippedMagazine)+"]","");
            StringAssert.DoesNotContain("inserted",payload);
            var loaded=ReadLegacy(payload);
            Assert.AreEqual(15,loaded.equippedMagazine.Rounds);
            Assert.AreEqual(JsonUtility.ToJson(data.inventory),JsonUtility.ToJson(loaded.inventory));
            Assert.IsTrue(SaveValidator.Valid(loaded));
        }

        [Test]
        public void FormatTwoPreservesTheInsertedMagazineAndRounds()
        {
            var data=GameSaveData.NewCareer();
            data.formatVersion=2;
            data.gameVersion="legacy";
            data.savedUtc=DateTime.UtcNow.ToString("O");
            data.equippedMagazine.PopId();
            var mag=JsonUtility.ToJson(data.equippedMagazine);
            string payload=JsonUtility.ToJson(data).Replace("\"inserted\":["+mag+"]","\"equippedMagazine\":"+mag);
            StringAssert.Contains("equippedMagazine",payload);
            var loaded=ReadLegacy(payload);
            Assert.AreEqual(mag,JsonUtility.ToJson(loaded.equippedMagazine));
            Assert.IsTrue(SaveValidator.Valid(loaded));
        }

        GameSaveData ReadLegacy(string payload)
        {
            using var hash=System.Security.Cryptography.SHA256.Create();
            var checksum=Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload)));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Main,JsonUtility.ToJson(new LegacyEnvelope { payload=payload, checksum=checksum }));
            return new SaveFileStore(dir).Load(out _);
        }

        [TestCase(JobOutcome.Died)]
        [TestCase(JobOutcome.Busted)]
        [TestCase(JobOutcome.Abandoned)]
        public void LossClearsCarriedGearOnlyAndDoesNotMintAnEmptyMagazine(JobOutcome outcome)
        {
            var data=GameSaveData.NewCareer();
            data.inventory.stash.Pack();
            data.inventory.pack.Pack();
            string stash=JsonUtility.ToJson(data.inventory.stash);
            string knife=data.slot1.uuid, gun=data.slot2.uuid;
            data.CompleteJob(outcome,data.inventory.pack,data.equippedMagazine);
            Assert.IsTrue(saves.TrySave(data));
            var loaded=new SaveManager(dir).Load(null);
            Assert.AreEqual(knife,loaded.slot1.uuid);
            Assert.AreEqual(gun,loaded.slot2.uuid);
            Assert.AreEqual(stash,JsonUtility.ToJson(loaded.inventory.stash));
            Assert.IsNull(loaded.equippedMagazine);
            var pack=loaded.inventory.pack;
            Assert.AreEqual(0,pack.Count);
            var ammo=new PistolAmmo(pack,loaded.equippedMagazine,m=>loaded.equippedMagazine=m);
            Assert.IsFalse(ammo.Fire());
            Assert.IsFalse(ammo.CanReload);
            pack.Receive(ItemInstance.LoadedMagazine());
            Assert.IsTrue(ammo.Reload());
            Assert.AreEqual(0,pack.Count);
            Assert.AreEqual(15,loaded.equippedMagazine.Rounds);
            Assert.IsTrue(SaveValidator.Valid(loaded));
        }

        [Test]
        public void FenceRateAndCashStackSurviveManualSave()
        {
            var data=GameSaveData.NewCareer();
            data.fenceRate=93;
            var stash=data.inventory.stash;
            stash.Discard(0);
            stash.Pack();
            stash.Pack();
            stash.Receive(ItemInstance.Loot("Ruby",115));
            var id=stash.ItemAt(0).cashIds[0];
            Assert.IsTrue(saves.TrySave(data));
            var loaded=new SaveManager(dir).Load(null);
            Assert.AreEqual(93,new FenceMarket(loaded).Rate);
            Assert.AreEqual(id,loaded.inventory.stash.ItemAt(0).cashIds[0]);
            Assert.IsTrue(new FenceMarket(loaded).Sell(loaded));
            Assert.IsTrue(saves.TrySave(loaded));
            var restored=new SaveManager(dir).Load(null);
            Assert.AreEqual(307,restored.inventory.stash.Value);
            Assert.IsFalse(new FenceMarket(restored).Available);
        }

        [Test]
        public void EmptyHandedEscapeKeepsExistingEquipment()
        {
            var data=GameSaveData.NewCareer();
            string before=JsonUtility.ToJson(data);
            data.CompleteJob(JobOutcome.Escaped,data.inventory.pack,data.equippedMagazine);
            Assert.That(data.fenceRate,Is.InRange(70,130));
            data.fenceRate=0;
            Assert.AreEqual(before,JsonUtility.ToJson(data));
        }

        [Serializable] sealed class LegacyEnvelope { public string payload,checksum; }

        // An intentional schema change requires a migration decision and updated round-trip examples.
        [TestCase(typeof(GameSaveData),"formatVersion careerId gameVersion savedUtc inventory garageDrops slot1 slot2 inserted spareIssued fenceRate tutorialEnabled lessons")]
        [TestCase(typeof(GarageInventory),"pack stash")]
        [TestCase(typeof(Backpack),"slots large items")]
        [TestCase(typeof(ItemInstance),"uuid definitionId cashIds changeCount extraIds amount contents")]
        [TestCase(typeof(ItemInstance.Entry),"kind value")]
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
