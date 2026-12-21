using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class RobmeTests
    {
        [Test]
        public void FreeReplacementChecksBothGridsAndStopsAfterDelivery()
        {
            var inventory = new GarageInventory();
            inventory.pack.AddDuffle(700);
            Assert.IsFalse(inventory.BuyDuffle());
            Assert.AreEqual(700,inventory.pack.Value);
            inventory.pack.Discard(0);
            Assert.AreEqual(0,inventory.DufflePrice);
            Assert.IsTrue(inventory.BuyDuffle());
            Assert.IsTrue(inventory.stash.IsDuffle(0));
            Assert.AreEqual(500,inventory.DufflePrice);
            Assert.IsFalse(inventory.BuyDuffle());
            Assert.AreEqual(1,inventory.stash.Count);
        }

        [Test]
        public void LooseCashThenLeastFullDufflesPayWithoutReordering()
        {
            var inv = new GarageInventory();
            var stash = inv.stash;
            stash.AddDuffle(1000);
            stash.AddDuffle(0);
            stash.AddDuffle(400);
            stash.AddDuffle(200);
            stash.AddDuffle(400);
            Assert.IsTrue(stash.Withdraw(0));
            var smallest = stash.ItemAt(3);
            Assert.IsTrue(inv.BuyDuffle());
            Assert.AreEqual(900,stash.StoredAt(0));
            Assert.AreEqual(0,stash.StoredAt(1));
            Assert.AreEqual(200,stash.StoredAt(2));
            Assert.AreSame(smallest,stash.ItemAt(3));
            Assert.AreEqual(0,stash.StoredAt(3));
            Assert.AreEqual(400,stash.StoredAt(4));
            Assert.AreEqual(1500,stash.Value);
            Assert.AreEqual(6,stash.Count);
            Assert.IsTrue(stash.IsDuffle(5));
        }

        [Test]
        public void MixedPaymentPreservesUnspentIdsAndSurvivesSerialization()
        {
            var data = GameSaveData.NewCareer();
            var inv = data.inventory;
            var stash = inv.stash;
            for (int i=0;i<8;i++) stash.Pack();
            stash.Withdraw(0);
            var original = stash.ItemAt(0);
            string first = original.cashIds[0];
            Assert.IsTrue(inv.BuyDuffle());
            Assert.AreEqual(300,stash.Value);
            Assert.AreEqual(2,stash.Count);
            Assert.AreEqual(first,original.cashIds[0]);
            Assert.IsTrue(stash.IsDuffle(1));
            Assert.AreEqual(0,stash.StoredAt(1));
            string dir = Path.Combine(Path.GetTempPath(),"rr-robme-"+System.Guid.NewGuid());
            try
            {
                var saves = new SaveManager(dir);
                Assert.IsTrue(saves.TrySave(data));
                var loaded = new SaveManager(dir).Load(null);
                Assert.IsTrue(SaveValidator.Valid(loaded));
                Assert.AreEqual(300,loaded.inventory.stash.Value);
                Assert.AreEqual(stash.ItemAt(1).uuid,loaded.inventory.stash.ItemAt(1).uuid);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir,true);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NoSpaceCannotConsumeCashOrGrantAnItem(bool paid)
        {
            var inv = new GarageInventory();
            if (paid) for (int i=0;i<12;i++) inv.stash.AddDuffle(100);
            else for (int i=0;i<24;i++) inv.stash.Pack();
            var before = JsonUtility.ToJson(inv);
            Assert.AreEqual(GarageInventory.PurchaseStatus.NoSpace,inv.QuoteDuffle(out _));
            Assert.IsFalse(inv.BuyDuffle());
            Assert.AreEqual(before,JsonUtility.ToJson(inv));
        }

        [Test]
        public void PayingWithLooseCashCreatesDeliverySpace()
        {
            var inv = new GarageInventory();
            inv.pack.AddDuffle(0);
            for (int i=0;i<24;i++) inv.stash.Pack();
            Assert.IsTrue(inv.BuyDuffle());
            Assert.AreEqual(1900,inv.stash.Value);
            Assert.AreEqual(20,inv.stash.Count);
            Assert.IsTrue(inv.stash.HasDuffle);
        }
    }
}
