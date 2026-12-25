using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class FenceTests
    {
        [Test]
        public void SelectedKindRoundsOnceAndKeepsBagsPackAndCash()
        {
            var data=GameSaveData.NewCareer();
            data.fenceRate=108;
            var inv=data.inventory;
            inv.pack.Receive(ItemInstance.Loot("Ruby",53));
            var stash=inv.stash;
            stash.Receive(ItemInstance.Loot(ItemDefinition.Cash,980));
            stash.Receive(ItemInstance.Loot("Ruby",104));
            stash.Receive(ItemInstance.Create("jewel_pouch"));
            string pouch=stash.ItemAt(2).uuid;
            stash.Receive(ItemInstance.Loot("Solitaire",104));
            stash.Receive(ItemInstance.Loot("Ruby",104));
            var offer=new FenceMarket(data);
            Assert.AreEqual(3,offer.Pieces);
            Assert.AreEqual("Ruby",offer.Selected.Kind);
            Assert.AreEqual(1,offer.Quantity);
            Assert.AreEqual(112,offer.Payout);
            offer.Select(offer.Index,2);
            Assert.AreEqual(208,offer.Value);
            Assert.AreEqual(225,offer.Payout);
            string ring=stash.ItemAt(2).cashIds[0];
            Assert.IsTrue(offer.Sell(data));
            Assert.IsFalse(offer.Sell(data));
            Assert.AreEqual(53,inv.pack.LootValue);
            Assert.AreEqual(1205,inv.stash.Value);
            Assert.AreEqual(1309,inv.stash.LootValue);
            Assert.AreEqual(1000,inv.stash.StoredAt(0));
            Assert.AreEqual(pouch,inv.stash.ItemAt(1).uuid);
            CollectionAssert.AreEqual(new[]{ring},inv.stash.ItemAt(1).cashIds);
            Assert.AreEqual(104,inv.stash.ItemAt(1).Worth);
            Assert.IsTrue(SaveValidator.Valid(data));
        }

        [Test]
        public void PartialSaleUsesStoredPricesAndRejectsStaleQuotes()
        {
            var data=GameSaveData.NewCareer();
            var stash=data.inventory.stash;
            stash.Receive(ItemInstance.Create("jewel_pouch"));
            var first=ItemInstance.Loot("Ruby",73);
            stash.Receive(first);
            stash.Receive(ItemInstance.Loot("Ruby",92));
            var offer=new FenceMarket(data);
            Assert.AreEqual(92,offer.Payout);
            Assert.Throws<System.ArgumentOutOfRangeException>(()=>offer.Select(0,3));
            stash.Receive(ItemInstance.Create("Emerald"));
            Assert.False(offer.Sell(data));
            Assert.AreEqual(3,new FenceMarket(data).Pieces);
            Assert.True(new FenceMarket(data).Sell(data));
            Assert.AreEqual(92,data.inventory.stash.Value);
            Assert.AreEqual(first.uuid,data.inventory.stash.ItemAt(1).cashIds[0]);
            Assert.AreEqual(73,new FenceMarket(data).Payout);
            Assert.True(SaveValidator.Valid(data));
        }

        [Test]
        public void FailedSaleLeavesEverythingIntact()
        {
            var data=GameSaveData.NewCareer();
            var stash=data.inventory.stash;
            for(int i=0;i<10;i++) Assert.IsTrue(stash.AddDuffle(1000));
            Assert.IsTrue(stash.Receive(ItemInstance.Create("jewel_pouch")));
            Assert.IsTrue(stash.Receive(ItemInstance.Loot("Pearls",500)));
            Assert.IsTrue(stash.Receive(ItemInstance.Loot(ItemDefinition.Cash,1000)));
            while(stash.Used<stash.Width*stash.Height) Assert.IsTrue(stash.Receive(ItemInstance.Create(ItemDefinition.Magazine)));
            string before=JsonUtility.ToJson(data);
            var offer=new FenceMarket(data);
            Assert.IsFalse(offer.Available);
            Assert.IsFalse(offer.Sell(data));
            Assert.AreEqual(before,JsonUtility.ToJson(data));
        }

        [Test]
        public void RatesClusterNearParAndNeverExceedLimits()
        {
            var rng=new System.Random(23);
            int near=0;
            for(int i=0;i<10000;i++)
            {
                int rate=FenceMarket.Roll(rng);
                Assert.That(rate,Is.InRange(70,130));
                if(Mathf.Abs(rate-100)<=10) near++;
            }
            Assert.That(near,Is.InRange(6000,7500));
            var data=GameSaveData.NewCareer();
            Assert.AreEqual(100,new FenceMarket(data).Rate);
            data.fenceRate=131;
            Assert.IsFalse(SaveValidator.Valid(data));
        }

        [Test]
        public void CashCombinesSplitsAndDepositsWithoutLosingPickupIds()
        {
            var pack=new Backpack();
            var other=Backpack.Stash();
            var a=ItemInstance.Loot(ItemDefinition.Cash,125);
            var b=ItemInstance.Loot(ItemDefinition.Cash,150);
            string first=a.uuid,second=b.uuid;
            pack.Receive(a);
            other.Receive(b);
            Assert.IsTrue(other.Transfer(0,pack,pack[0].position,false));
            Assert.AreEqual(200,a.Cash);
            Assert.AreEqual(75,b.Cash);
            Assert.IsTrue(pack.Separate(0));
            Assert.AreEqual(100,a.Cash);
            Assert.IsTrue(pack.CombineStacks(1));
            Assert.AreEqual(200,a.Cash);
            Assert.IsTrue(other.QuickTransfer(0,pack));
            Assert.IsTrue(pack.AddDuffle(0));
            Assert.IsTrue(pack.MoveToDuffle(0));
            Assert.IsTrue(pack.MoveToDuffle(0));
            Assert.AreEqual(275,pack.StoredAt(0));
            CollectionAssert.Contains(pack.ItemAt(0).cashIds,first);
            CollectionAssert.Contains(pack.ItemAt(0).cashIds,second);
            Assert.IsTrue(pack.Valid(false,new System.Collections.Generic.HashSet<System.Guid>()));
        }
    }
}
