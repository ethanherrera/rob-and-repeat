using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class PistolAmmoTests
    {
        [Test]
        public void OnlyTheInsertedMagazineFeedsShotsAndReloadExchangesRealItems()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            var old=data.equippedMagazine;
            var spare=pack.ItemAt(3);
            var position=pack[3];
            var ammo=new PistolAmmo(pack,old);
            Assert.AreEqual(30,ammo.Total);
            for (int i=0;i<15;i++) Assert.IsTrue(ammo.Fire());
            Assert.IsFalse(ammo.Fire());
            Assert.AreEqual(15,ammo.Total);
            Assert.IsTrue(ammo.Reload());
            Assert.AreSame(spare,ammo.Equipped);
            Assert.AreSame(old,pack.ItemAt(3));
            Assert.AreEqual(position,pack[3]);
            Assert.AreEqual(15,ammo.Total);
            for (int i=0;i<15;i++) Assert.IsTrue(ammo.Fire());
            Assert.IsFalse(ammo.Reload());
            Assert.IsFalse(ammo.Fire());
            Assert.AreEqual(0,ammo.Total);
            Assert.AreEqual(10,pack.ItemAt(4).Quantity);
            Assert.IsTrue(pack.LoadBullets(4));
            Assert.IsTrue(ammo.Reload());
            Assert.AreEqual(10,ammo.Loaded);
        }

        [Test]
        public void FullestSpareWinsAndPartialMagazineKeepsItsRounds()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            var ammo=new PistolAmmo(pack,data.equippedMagazine);
            Assert.IsTrue(pack.Separate(3));
            var full=ItemInstance.LoadedMagazine();
            Assert.IsTrue(pack.Receive(full));
            ammo.Fire(); ammo.Fire();
            Assert.IsTrue(ammo.Reload());
            Assert.AreSame(full,ammo.Equipped);
            Assert.AreEqual(13,pack.ItemAt(pack.Count-1).Rounds);
            Assert.IsFalse(ammo.CanReload);
            Assert.IsFalse(ammo.Reload());
            Assert.AreSame(full,ammo.Equipped);
            ammo.Fire(); ammo.Fire();
            Assert.IsTrue(ammo.CanReload);
            Assert.IsTrue(ammo.Reload());
            Assert.AreEqual(14,ammo.Loaded);
            Assert.AreSame(full,pack.ItemAt(3));
        }

        [Test]
        public void EqualAndEmptySparesStayInPackAndLooseRoundsAreExcluded()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            var ammo=new PistolAmmo(pack,data.equippedMagazine);
            Assert.IsFalse(ammo.CanReload);
            Assert.IsFalse(ammo.Reload());
            Assert.AreSame(data.equippedMagazine,ammo.Equipped);
            for (int i=0;i<15;i++) Assert.IsTrue(pack.Separate(3));
            Assert.AreEqual(15,ammo.Total);
            Assert.IsFalse(ammo.CanReload);
            Assert.IsFalse(ammo.Reload());
            for (int i=0;i<15;i++) Assert.IsTrue(ammo.Fire());
            Assert.IsFalse(ammo.Fire());
            pack.Discard(3);
            Assert.IsFalse(ammo.CanReload);
            Assert.IsFalse(ammo.Reload());
            Assert.AreEqual(0,ammo.Total);
        }

        [TestCase(ItemDefinition.Lockpick)]
        [TestCase(ItemDefinition.ZipTie)]
        [TestCase(ItemDefinition.Bullet)]
        public void IntentionalSplitsStaySeparateAndAutomaticStackingUsesLargestFirst(string id)
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            if (id!=ItemDefinition.Bullet)
                for (int i=0;i<5;i++) Assert.True(pack.Receive(ItemInstance.Create(id)));
            int index=pack.SmallestStack(id);
            var first=pack.ItemAt(index);
            int before=first.Quantity;
            Assert.IsTrue(pack.Separate(index));
            Assert.IsTrue(pack.Separate(index));
            Assert.AreEqual(before-2,first.Quantity);
            Assert.IsTrue(pack.QuickTransfer(index,data.inventory.stash));
            Assert.IsTrue(data.inventory.stash.QuickTransfer(1,pack));
            Assert.AreEqual(before-1,pack.ItemAt(pack.Count-2).Quantity);
            Assert.AreEqual(1,pack.ItemAt(pack.Count-1).Quantity);
            Assert.IsTrue(SaveValidator.Valid(data));
        }

        [TestCase(ItemDefinition.Bullet)]
        [TestCase(ItemDefinition.Lockpick)]
        [TestCase(ItemDefinition.ZipTie)]
        public void AutomaticStackingSkipsAnEarlierSmallerPile(string definition)
        {
            var pack=new Backpack();
            var small=ItemInstance.Create(definition);
            var large=ItemInstance.Create(definition);
            for (int i=0;i<7;i++) large.extraIds.Add(System.Guid.NewGuid().ToString("D"));
            pack.Import(new RectInt(0,0,1,1),small);
            pack.Import(new RectInt(1,0,1,1),large);
            Assert.IsTrue(pack.Receive(ItemInstance.Create(definition)));
            Assert.AreEqual(1,small.Quantity);
            Assert.AreEqual(9,large.Quantity);
        }

        [Test]
        public void UnloadFillsLargestPartialStackAndDragPreservesExcessAndIdentity()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            var mag=pack.ItemAt(3);
            var bullet=mag.extraIds[^1];
            pack.Separate(4);
            Assert.IsTrue(pack.Separate(3));
            Assert.AreEqual(10,pack.ItemAt(4).Quantity);
            Assert.AreEqual(bullet,pack.ItemAt(4).extraIds[^1]);
            Assert.IsTrue(pack.Move(4,pack[3].position,false));
            Assert.AreEqual(15,mag.Rounds);
            Assert.AreEqual(9,pack.ItemAt(4).Quantity);
            Assert.AreEqual(bullet,mag.extraIds[^1]);
            Assert.IsTrue(SaveValidator.Valid(data));
        }

        [Test]
        public void FullPackCannotLoseRoundsOrSplitButCanReload()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            while (pack.Used<pack.Width*pack.Height) Assert.IsTrue(pack.Receive(ItemInstance.LoadedMagazine()));
            var before=JsonUtility.ToJson(pack);
            Assert.IsFalse(pack.Separate(3));
            Assert.IsFalse(pack.Separate(4));
            Assert.AreEqual(before,JsonUtility.ToJson(pack));
            var ammo=new PistolAmmo(pack,data.equippedMagazine);
            ammo.Fire();
            Assert.IsTrue(ammo.Reload());
            Assert.AreEqual(pack.Width*pack.Height,pack.Used);
        }

        [Test]
        public void PickupFillsMagazineThenStacksWithoutLosingRemainder()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            var stack=pack.ItemAt(4);
            pack.Discard(4);
            for (int i=0;i<4;i++) pack.Separate(3);
            Assert.IsTrue(pack.Receive(stack));
            Assert.AreEqual(15,pack.ItemAt(3).Rounds);
            Assert.AreEqual(10,pack.ItemAt(pack.SmallestStack(ItemDefinition.Bullet)).Quantity);
            Assert.IsTrue(SaveValidator.Valid(data));
        }

        [Test]
        public void DepositFillsOnlyTheFullestAvailableMagazine()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            var empty=ItemInstance.Create(ItemDefinition.Magazine);
            var almostFull=ItemInstance.LoadedMagazine();
            almostFull.extraIds.RemoveAt(0);
            Assert.IsTrue(pack.Receive(empty));
            Assert.IsTrue(pack.Receive(almostFull));
            var stack=pack.ItemAt(4);
            var slot=pack[4];
            Assert.IsTrue(pack.LoadBullets(4));
            Assert.AreEqual(15,almostFull.Rounds);
            Assert.AreEqual(0,empty.Rounds);
            Assert.AreEqual(9,stack.Quantity);
            Assert.AreEqual(slot,pack[4]);
            Assert.IsTrue(SaveValidator.Valid(data));
        }

        [Test]
        public void TransferPlaysOncePerSuccessNeverOnFailure()
        {
            var pack=GameSaveData.NewCareer().inventory.pack;
            var played=new List<Cue>();
            var actions=new InventoryActions(played.Add);
            Assert.IsFalse(actions.LoadBullets(pack,4));
            Assert.IsTrue(actions.Separate(pack,3));
            Assert.IsTrue(actions.LoadBullets(pack,pack.SmallestStack(ItemDefinition.Bullet)));
            CollectionAssert.AreEqual(new[]{Cue.ItemPickup,Cue.ItemPickup},played);
        }
    }
}
