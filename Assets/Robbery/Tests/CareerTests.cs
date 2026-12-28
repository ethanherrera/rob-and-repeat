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
        public void StatisticsTravelWithManualSaveAndSettleOnlyOnce()
        {
            var data=GameSaveData.NewCareer();
            var s=data.progress.statistics;
            s.Tick(60,true,-1,default,false);
            var facts=new RaidFacts(data.progress);
            s=facts.statistics;
            s.Tick(30,false,3,new Vector3(-1,0,6),true);
            s.Tick(4,false,3,new Vector3(-1,0,6),false);
            Assert.AreEqual(60,data.progress.statistics.Total);
            facts.Finish(JobOutcome.Died,data.inventory.pack);
            facts.Finish(JobOutcome.Escaped,data.inventory.pack);
            data.progress.Award(Objective.Till);
            Assert.False(File.Exists(Main));
            Assert.True(saves.TrySave(data));
            s.Tick(50,true,-1,default,false);
            var t=new SaveManager(dir).Load(null).progress.statistics;
            Assert.AreEqual(94,t.Total);
            Assert.AreEqual(34,t.cells.Single().seconds);
            Assert.AreEqual(30,t.robberies.Single().heatSeconds);
            Assert.AreEqual("Died",t.robberies.Single().outcome);
            Assert.AreEqual(94,t.missions.Single(m=>m.key=="Till").completed);
            Assert.AreEqual(1,t.Counter("enter.bank").count);
        }

        [Test]
        public void BoundedStatisticsKeepTotalsAndRejectInvalidTimes()
        {
            var data=GameSaveData.NewCareer();
            var s=data.progress.statistics;
            for(int i=0;i<105;i++) new RaidFacts(data.progress).Finish(JobOutcome.Abandoned,data.inventory.pack);
            s=data.progress.statistics;
            for(int i=0;i<1010;i++) s.Record("test");
            Assert.AreEqual(100,s.robberies.Count);
            Assert.AreEqual(6,s.robberies[0].number);
            Assert.AreEqual(1000,s.events.Count);
            Assert.AreEqual(1010,s.Counter("test").count);
            Assert.True(SaveValidator.Valid(data));
            s.raidSeconds=double.NaN;
            Assert.False(SaveValidator.Valid(data));
        }

        [Test]
        public void PreBarterCareerKeepsHealthEquipmentAndUnclaimedBagThroughTradeAndReload()
        {
            var data=GameSaveData.NewCareer();
            data.Health=82;
            data.progress.Award(Objective.Till);
            data.progress.Award(Objective.TwoStores);
            data.progress.grants.Insert(1,new MissionCareer.Grant{from=Objective.TwoStores,item="duffle_standard",count=1});
            data.progress.grants[0].claimed=true;
            var stash=data.inventory.stash;
            foreach(var id in new[]{"jewel_pouch","Bangle","Bangle","Ruby","Emerald"})
                Assert.True(stash.Receive(ItemInstance.Create(id)));
            string kept=stash.ItemAt(1).cashIds[3];
            string pack=JsonUtility.ToJson(data.inventory.pack);
            Assert.True(saves.TrySave(data));
            var loaded=new SaveManager(dir).Load(null);
            Assert.Null(Barter.For(ItemDefinition.ZipTie).Exchange(loaded));
            Assert.True(saves.TrySave(loaded));
            var restored=new SaveManager(dir).Load(null);
            Assert.AreEqual(82,restored.Health);
            Assert.AreEqual(data.slot1.uuid,restored.slot1.uuid);
            Assert.AreEqual(data.equippedMagazine.uuid,restored.equippedMagazine.uuid);
            Assert.AreEqual(pack,JsonUtility.ToJson(restored.inventory.pack));
            var grid=restored.inventory.stash;
            Assert.AreEqual(kept,grid.ItemAt(1).cashIds.Single());
            Assert.AreEqual(2,grid.ItemAt(grid.ZipTieIndex).Quantity);
            Assert.True(restored.progress.grants[0].claimed);
            Assert.True(restored.progress.Claim(restored.inventory,restored.progress.grants[1]));
            Assert.False(restored.progress.Claim(restored.inventory,restored.progress.grants[1]));
        }

        [Test]
        public void HealthSurvivesSaveAndDefaultsToFullForOlderCareers()
        {
            var data=GameSaveData.NewCareer();
            var old=JsonUtility.ToJson(data).Replace("\"missingHealth\":0,","");
            StringAssert.DoesNotContain("missingHealth",old);
            Assert.AreEqual(Robbery.MaxHealth,JsonUtility.FromJson<GameSaveData>(old).Health);
            data.Health=47;
            Assert.True(saves.TrySave(data));
            Assert.AreEqual(47,saves.Load(null).Health);
            data.missingHealth=-1;
            Assert.False(SaveValidator.Valid(data));
            data.missingHealth=Robbery.MaxHealth;
            Assert.False(SaveValidator.Valid(data));
        }

        [Test]
        public void NewCareerStartsWithMedicineAndEmptyDufflesWithoutTools()
        {
            var data = GameSaveData.NewCareer();
            Assert.IsTrue(SaveValidator.Valid(data));
            foreach (var grid in new[]{data.inventory.pack,data.inventory.stash})
            {

                Assert.IsTrue(grid.IsDuffle(0));
                Assert.AreEqual(0,grid.Value);
            }
            var pack=data.inventory.pack;
            Assert.AreEqual(5,pack.Count);
            Assert.AreEqual(0,pack.PickCount);
            Assert.AreEqual(-1,pack.ZipTieIndex);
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
            Assert.AreEqual(shot ? 1 : 3,item.Quantity);
            for (int i=item.Quantity;i<5;i++) Assert.True(inv.pack.Receive(ItemInstance.Create(id)));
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
        public void BarteredAndOwnedLockpicksKeepTheirIdsAcrossSaves()
        {
            var data=GameSaveData.NewCareer();
            var inventory=data.inventory;
            foreach(var cost in Barter.Picks.costs)
                for(int i=0;i<cost.count;i++) Assert.True(inventory.stash.Receive(ItemInstance.Create(cost.id)));
            Assert.Null(Barter.Picks.Exchange(data));
            Assert.AreEqual(5,inventory.stash.PickCount);
            foreach(var grid in new[]{inventory.pack,inventory.Pockets})
                Assert.True(grid.Receive(ItemInstance.Create(ItemDefinition.Lockpick)));
            var before=JsonUtility.ToJson(inventory);
            Assert.True(saves.TrySave(data));
            var loaded=new SaveManager(dir).Load(null);
            Assert.AreEqual(before,JsonUtility.ToJson(loaded.inventory));
            Assert.True(saves.TrySave(loaded));
            Assert.AreEqual(before,JsonUtility.ToJson(new SaveManager(dir).Load(null).inventory));
        }

        [Test]
        public void LoadingDoesNotRefillAcquiredTools()
        {
            var data=GameSaveData.NewCareer();
            for (int i=0;i<5;i++)
            {
                data.inventory.pack.Receive(ItemInstance.Create(ItemDefinition.Lockpick));
                data.inventory.pack.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
            }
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
        public void LeaveReminderUsesOnlyTheActiveSnapshot()
        {
            var data=GameSaveData.NewCareer();
            Assert.True(saves.TrySave(GameSaveData.NewCareer(),saves.Inspect(1)));
            StringAssert.Contains("haven’t saved",Robbery.SaveReminder(data,saves,DateTime.UtcNow));
            Assert.True(saves.TrySave(data,saves.Inspect(2)));
            Assert.True(saves.TryLoad(saves.Inspect(2),out var loaded));
            var now=DateTime.ParseExact(loaded.savedUtc,"O",System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind);
            StringAssert.Contains("just now",Robbery.SaveReminder(loaded,saves,now));
            StringAssert.Contains("1 minute ago",Robbery.SaveReminder(loaded,saves,now.AddMinutes(1)));
            StringAssert.Contains("24 minutes ago",Robbery.SaveReminder(loaded,saves,now.AddMinutes(24)));
            StringAssert.Contains(now.ToLocalTime().ToString("MMM d, yyyy 'at' h:mm tt",System.Globalization.CultureInfo.InvariantCulture),
                Robbery.SaveReminder(loaded,saves,now.AddDays(1)));
            Assert.True(saves.TrySave(data,saves.Inspect(3)));
            Assert.True(saves.TryDelete(saves.Inspect(2)));
            StringAssert.Contains("no longer available",Robbery.SaveReminder(loaded,saves,now));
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
            StringAssert.StartsWith("Last saved",Robbery.SaveReminder(data,saves,DateTime.UtcNow));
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

        [TestCase(1),TestCase(2),TestCase(3)]
        public void UnreleasedSlotsCanBeReplacedWithoutImport(int version)
        {
            var old=GameSaveData.NewCareer();
            old.formatVersion=version;
            Assert.IsNull(ReadLegacy(JsonUtility.ToJson(old)));
            var slot=saves.Inspect(1);
            Assert.IsFalse(slot.Unavailable);
            Assert.IsTrue(saves.TrySave(GameSaveData.NewCareer(),slot));
            Assert.AreNotEqual(old.careerId,saves.Inspect(1).Data.careerId);
        }

        [Test]
        public void PreTrackingSavePreservesCareerWithoutInventingChapterTime()
        {
            var data=GameSaveData.NewCareer();
            data.progress.Award(Objective.Till);
            Assert.True(saves.TrySave(data));
            string payload=JsonUtility.ToJson(data).Replace("\"statistics\":","\"ignored\":");
            var restored=ReadLegacy(payload);
            Assert.True(restored.progress.Done(Objective.Till));
            Assert.True(restored.progress.statistics.partialHistory);
            Assert.AreEqual(-1,restored.progress.statistics.chapterSeconds);
            Assert.True(saves.TrySave(restored));
        }

        [Test]
        public void ChapterClockStopsAtLastAwardAndIgnoresLaterActivity()
        {
            var data=GameSaveData.NewCareer();
            var stats=data.progress.statistics;
            foreach(var id in MissionCareer.Chapter)
            {
                if(Contract.Get(id).prerequisite is Objective prior) data.progress.Award(prior);
                stats.Tick(60,true,-1,default,false);
                data.progress.Award(id);
            }
            stats.Tick(12,true,-1,default,false);
            Assert.True(data.progress.ChapterComplete);
            Assert.AreEqual(60*MissionCareer.Chapter.Length,stats.chapterSeconds);
            Assert.True(saves.TrySave(data));
            Assert.AreEqual(stats.chapterSeconds,saves.Load(null).progress.statistics.chapterSeconds);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PreviousSixBySixPackSurvivesResizeAndManualSave(bool fullStash)
        {
            var old=GameSaveData.NewCareer();
            old.Health=73;
            old.progress.Award(Objective.Till);
            Assert.True(saves.TrySave(old));
            var pack=old.inventory.pack=new Backpack();
            var stash=old.inventory.stash=Backpack.Stash();
            for(int i=0;i<36;i++)pack.Import(new RectInt(i%6,i/6,1,1),ItemInstance.LoadedMagazine());
            if(fullStash)
                for(int i=0;i<96;i++)stash.Import(new RectInt(i%8,i/8,1,1),ItemInstance.LoadedMagazine());
            var payload=JsonUtility.ToJson(old).Replace("\"recoveredGear\":[],","");
            payload=payload.Replace(",\"pockets\":"+JsonUtility.ToJson(old.inventory.Pockets),"");
            StringAssert.DoesNotContain("\"pockets\"",payload);
            var loaded=ReadLegacy(payload);
            Assert.Zero(loaded.inventory.Pockets.Count);
            Assert.AreEqual(payload,JsonUtility.FromJson<LegacyEnvelope>(File.ReadAllText(Main)).payload);
            Assert.AreEqual(25,loaded.inventory.pack.Count);
            Assert.AreEqual(fullStash?96:11,loaded.inventory.stash.Count);
            Assert.AreEqual(fullStash?11:0,loaded.recoveredGear.Count);
            Assert.True(saves.TrySave(loaded));
            var saved=new SaveManager(dir).Load(null);
            Assert.AreEqual(73,saved.Health);
            Assert.True(saved.progress.Done(Objective.Till));
            Assert.AreEqual(old.slot1.uuid,saved.slot1.uuid);
            Assert.AreEqual(old.equippedMagazine.uuid,saved.equippedMagazine.uuid);
            System.Collections.Generic.IEnumerable<string> Contents(GameSaveData data)
            {
                foreach(var grid in new[]{data.inventory.pack,data.inventory.stash})
                    for(int i=0;i<grid.Count;i++)yield return JsonUtility.ToJson(grid.ItemAt(i));
                foreach(var item in data.recoveredGear) yield return JsonUtility.ToJson(item);
            }
            CollectionAssert.AreEquivalent(Contents(old),Contents(saved));
            if(!fullStash)return;
            Assert.False(saved.RecoverGear());
            var last=saved.recoveredGear[10];
            saved.inventory.stash.Discard(0);
            Assert.True(saved.RecoverGear());
            Assert.AreSame(last,saved.inventory.stash.ItemAt(95));
            Assert.AreEqual(10,saved.recoveredGear.Count);
            Assert.True(SaveValidator.Valid(saved));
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
        [TestCase(JobOutcome.Escaped)]
        [TestCase(JobOutcome.Abandoned)]
        public void OnlyLivePocketContentsSurviveAndCountTowardsRefill(JobOutcome outcome)
        {
            var data=GameSaveData.NewCareer();
            data.inventory=new GarageInventory();
            var original=data.inventory.Pockets;
            original.Receive(ItemInstance.Create(ItemDefinition.Ibuprofen));
            original.Receive(ItemInstance.Create(ItemDefinition.Ibuprofen));
            original.Receive(ItemInstance.Create("Ruby"));
            var working=JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(original));
            working.IsProtected=true;
            var pack=new Backpack();
            Assert.True(working.QuickTransfer(1,pack));
            Assert.True(working.UseTool(0));
            Assert.AreEqual(2,original.ItemAt(0).Quantity);
            var magazine=ItemInstance.LoadedMagazine();
            Assert.True(working.Receive(magazine));
            var cash=ItemInstance.Loot(ItemDefinition.Cash,150);
            Assert.True(working.Receive(cash));
            Assert.AreEqual(4,working.Used);
            data.CompleteJob(outcome,pack,null,working);
            Assert.AreEqual(outcome==JobOutcome.Escaped?1:0,data.inventory.pack.UnitsOf("Ruby"));
            Assert.AreEqual(3,data.inventory.stash.UnitsOf(ItemDefinition.Ibuprofen));
            Assert.Zero(data.inventory.stash.UnitsOf(ItemDefinition.Magazine));
            Assert.Zero(data.inventory.stash.UnitsOf(ItemDefinition.Bullet));
            Assert.True(saves.TrySave(data));
            var restored=new SaveManager(dir).Load(null);
            var pockets=restored.inventory.Pockets;
            Assert.AreEqual(2,pockets.Width);
            Assert.AreEqual(2,pockets.Height);
            Assert.AreEqual(1,pockets.UnitsOf(ItemDefinition.Ibuprofen));
            Assert.AreEqual(magazine.uuid,pockets.ItemAt(1).uuid);
            CollectionAssert.AreEqual(magazine.extraIds,pockets.ItemAt(1).extraIds);
            Assert.AreEqual(cash.uuid,pockets.ItemAt(2).uuid);
            Assert.AreEqual(150,pockets.Value);
            Assert.IsNull(restored.refill);
        }

        [Test]
        public void ProtectedGridRejectsBagsJobItemsAndInvalidSaves()
        {
            var data=GameSaveData.NewCareer();
            var pockets=data.inventory.Pockets;
            foreach(string id in new[]{ItemDefinition.Duffle,"jewel_pouch",ItemDefinition.StaffCard,ItemDefinition.StaffKey,"records","parcel","red_ledger","royale_crown"})
            {
                var source=new Backpack();
                Assert.True(source.Receive(ItemInstance.Create(id)));
                Assert.False(source.QuickTransfer(0,pockets),id);
                Assert.False(source.Transfer(0,pockets,Vector2Int.zero,false),id);
                Assert.AreEqual(1,source.Count);
            }
            Assert.Zero(pockets.Count);
            pockets.Import(new RectInt(2,0,1,1),ItemInstance.LoadedMagazine());
            Assert.False(SaveValidator.Valid(data));
            pockets.Discard(0);
            pockets.Import(new RectInt(0,0,1,1),data.equippedMagazine);
            Assert.False(SaveValidator.Valid(data));
        }

        [Test]
        public void PartialTopUpCountsBothGridsLoadedBulletsAndUpgradedBags()
        {
            var data=GameSaveData.NewCareer();
            data.inventory=new GarageInventory();
            var pack=data.inventory.pack;
            var stash=data.inventory.stash;
            pack.Receive(ItemInstance.Create("duffle_standard"));
            pack.Receive(ItemInstance.Create(ItemDefinition.Ibuprofen));
            stash.Receive(ItemInstance.Create(ItemDefinition.Ibuprofen));
            stash.Receive(ItemInstance.Create(ItemDefinition.Adrenaline));
            var inserted=ItemInstance.LoadedMagazine();
            while(inserted.Rounds>5)inserted.PopId();
            for(int i=0;i<2;i++)pack.Receive(ItemInstance.Create(ItemDefinition.Bullet));
            var spare=ItemInstance.Create(ItemDefinition.Magazine);
            stash.Receive(spare);
            stash.Receive(ItemInstance.Create(ItemDefinition.Bullet));
            data.CompleteJob(JobOutcome.Escaped,pack,inserted);
            Assert.AreEqual(2,data.refill.Delivered.Count);
            CollectionAssert.Contains(data.refill.Delivered,(ItemDefinition.Ibuprofen,2));
            CollectionAssert.Contains(data.refill.Delivered,(ItemDefinition.Bullet,7));
            Assert.AreEqual(8,spare.Rounds);
            Assert.AreEqual(5,inserted.Rounds);
            Assert.AreEqual(3,stash.UnitsOf(ItemDefinition.Ibuprofen));
            Assert.False(stash.HasDuffle);
            string prior=JsonUtility.ToJson(data.inventory);
            data.CompleteJob(JobOutcome.Escaped,pack,inserted);
            Assert.IsNull(data.refill);
            Assert.AreEqual(prior,JsonUtility.ToJson(data.inventory));
        }

        [Test]
        public void EmptyCareerCanFireFifteenRoundsWithoutPayingAndNeverGetsDuplicateKits()
        {
            var data=GameSaveData.NewCareer();
            data.inventory=new GarageInventory();
            data.CompleteJob(JobOutcome.Died,data.inventory.pack,null);
            Assert.AreEqual(5,data.refill.Delivered.Count);
            var stash=data.inventory.stash;
            Assert.AreEqual(1,stash.UnitsOf(ItemDefinition.Duffle));
            Assert.AreEqual(1,stash.UnitsOf(ItemDefinition.Magazine));
            Assert.Zero(stash.Value);
            string prior=JsonUtility.ToJson(stash);
            data.CompleteJob(JobOutcome.Busted,new Backpack(),null);
            Assert.IsNull(data.refill);
            Assert.AreEqual(prior,JsonUtility.ToJson(stash));
            Assert.True(stash.QuickTransfer(stash.MagazineIndex(true),data.inventory.pack));
            var gun=new PistolAmmo(data.inventory.pack,null);
            Assert.True(gun.Reload());
            for (int i=0;i<15;i++)Assert.True(gun.Fire());
            Assert.False(gun.Fire());
        }

        [Test]
        public void FullStashReservesOnlyMissingItemsAcrossSaveAndClaim()
        {
            var data=GameSaveData.NewCareer();
            data.inventory=new GarageInventory();
            var stash=data.inventory.stash;
            while(stash.Receive(ItemInstance.Create(ItemDefinition.Knife))) {}
            string before=JsonUtility.ToJson(stash);
            data.CompleteJob(JobOutcome.Died,new Backpack(),null);
            Assert.True(data.refill.Waiting);
            Assert.Zero(data.refill.Delivered.Count);
            Assert.AreEqual(before,JsonUtility.ToJson(stash));
            Assert.AreEqual(6,data.recoveredGear.Count);
            Assert.True(saves.TrySave(data));
            var loaded=new SaveManager(dir).Load(null);
            Assert.IsNull(loaded.refill);
            Assert.False(loaded.RecoverGear());
            loaded.CompleteJob(JobOutcome.Busted,new Backpack(),null);
            Assert.IsNull(loaded.refill);
            Assert.AreEqual(6,loaded.recoveredGear.Count);
            var ids=loaded.recoveredGear.Select(x=>x.uuid).ToArray();
            stash=loaded.inventory.stash;
            while(stash.Count>0)stash.Discard(0);
            Assert.True(loaded.RecoverGear());
            Assert.False(loaded.RecoverGear());
            CollectionAssert.AreEquivalent(ids,Enumerable.Range(0,stash.Count).Select(i=>stash.ItemAt(i).uuid));
            Assert.True(saves.TrySave(loaded));
            Assert.AreEqual(15,new SaveManager(dir).Load(null).inventory.stash.UnitsOf(ItemDefinition.Bullet));
        }

        [TestCase(JobOutcome.Died)]
        [TestCase(JobOutcome.Busted)]
        [TestCase(JobOutcome.Abandoned)]
        public void LossClearsCarriedGearAndRefillsMissingSupplies(JobOutcome outcome)
        {
            var data=GameSaveData.NewCareer();
            data.inventory.stash.Pack();
            data.inventory.pack.Pack();
            Assert.True(saves.TrySave(data));
            data=new SaveManager(dir).Load(null);
            string duffle=data.inventory.stash.ItemAt(0).uuid;
            string knife=data.slot1.uuid, gun=data.slot2.uuid;
            data.CompleteJob(outcome,data.inventory.pack,data.equippedMagazine);
            Assert.IsTrue(saves.TrySave(data));
            var loaded=new SaveManager(dir).Load(null);
            Assert.AreEqual(knife,loaded.slot1.uuid);
            Assert.AreEqual(gun,loaded.slot2.uuid);
            var stash=loaded.inventory.stash;
            Assert.AreEqual(duffle,stash.ItemAt(0).uuid);
            Assert.AreEqual(1,stash.UnitsOf(ItemDefinition.Duffle));
            Assert.AreEqual(4,stash.UnitsOf(ItemDefinition.Ibuprofen));
            Assert.AreEqual(1,stash.UnitsOf(ItemDefinition.Adrenaline));
            Assert.AreEqual(1,stash.UnitsOf(ItemDefinition.Magazine));
            Assert.AreEqual(15,stash.ItemAt(stash.MagazineIndex(true)).Rounds);
            Assert.IsNull(loaded.refill);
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
            data.inventory.stash.Receive(ItemInstance.Create(ItemDefinition.Ibuprofen));
            string before=JsonUtility.ToJson(data);
            data.CompleteJob(JobOutcome.Escaped,data.inventory.pack,data.equippedMagazine);
            Assert.That(data.fenceRate,Is.InRange(70,130));
            data.fenceRate=0;
            Assert.AreEqual(before,JsonUtility.ToJson(data));
        }

        [Serializable] sealed class LegacyEnvelope { public string payload,checksum; }

        // An intentional schema change requires a migration decision and updated round-trip examples.
        [TestCase(typeof(GameSaveData),"progress formatVersion missingHealth careerId gameVersion savedUtc inventory garageDrops recoveredGear slot1 slot2 inserted spareIssued fenceRate tutorialEnabled lessons")]
        [TestCase(typeof(MissionCareer),"statistics raids escapes deaths arrests abandons kills heads safes locks bestHaul bestStores peak pickedUp extracted jewels sales jewelrySales spent completed displayed grants recent")]
        [TestCase(typeof(MissionCareer.Grant),"from item count claimed")]
        [TestCase(typeof(MissionCareer.Kill),"raid seconds location actor weapon head")]
        [TestCase(typeof(GarageInventory),"pack stash pockets")]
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
