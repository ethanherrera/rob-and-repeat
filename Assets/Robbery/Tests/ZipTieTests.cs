using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class ZipTieTests
    {
        [Test]
        public void EleventhTieStartsNewCellAndEachIdSurvivesSaving()
        {
            var data=GameSaveData.NewCareer();
            var inv=data.inventory;
            for (int i=0;i<6;i++) inv.stash.Pack();
            for (int i=0;i<11;i++) Assert.IsTrue(inv.BuyZipTie());
            Assert.AreEqual(50,inv.stash.Value);
            Assert.AreEqual(6,inv.stash.Used);
            Assert.AreEqual(10,inv.stash.ItemAt(1).Quantity);
            Assert.AreEqual(1,inv.stash.ItemAt(2).Quantity);
            var json=JsonUtility.ToJson(data);
            var saved=JsonUtility.FromJson<GameSaveData>(json);
            Assert.IsTrue(SaveValidator.Valid(saved));
            Assert.AreEqual(json,JsonUtility.ToJson(saved));
            var bag=saved.inventory.stash;
            Assert.IsTrue(bag.UseZipTie());
            Assert.AreEqual(5,bag.Used);
            bag.ItemAt(1).extraIds[0]=bag.ItemAt(1).uuid;
            Assert.IsFalse(SaveValidator.Valid(saved));
        }

        [Test]
        public void ChangeIsSpendableAndGearNeverCountsAsCash()
        {
            var inv=new GarageInventory();
            var s=inv.stash;
            Assert.IsFalse(inv.BuyZipTie());
            s.Pack();
            Assert.IsTrue(inv.BuyZipTie());
            Assert.AreEqual(50,s.Value);
            Assert.IsTrue(s.AddDuffle(0));
            Assert.IsFalse(s.MoveToDuffle(s.ZipTieIndex));
            Assert.IsTrue(s.MoveToDuffle(0));
            Assert.IsTrue(s.Withdraw(1));
            Assert.AreEqual(50,s.ItemAt(2).Cash);
            Assert.IsTrue(inv.BuyZipTie());
            Assert.AreEqual(0,s.Value);
            Assert.AreEqual(2,s.ItemAt(s.ZipTieIndex).Quantity);
            Assert.IsTrue(s.UseZipTie());
            Assert.IsTrue(s.UseZipTie());
            Assert.IsFalse(s.UseZipTie());
        }

        [Test]
        public void QuickTransferFillsExistingStackBeforeOverflow()
        {
            var inv=new GarageInventory();
            inv.stash.AddDuffle(1000);
            for (int i=0;i<7;i++) inv.BuyZipTie();
            Assert.IsTrue(inv.stash.QuickTransfer(1,inv.pack));
            for (int i=0;i<5;i++) inv.BuyZipTie();
            Assert.IsTrue(inv.stash.QuickTransfer(1,inv.pack));
            Assert.AreEqual(10,inv.pack.ItemAt(0).Quantity);
            Assert.AreEqual(2,inv.pack.ItemAt(1).Quantity);
            Assert.AreEqual(400,inv.stash.Value);
        }

        [Test]
        public void FullStashNeverChargesForFailedDelivery()
        {
            var inv=new GarageInventory();
            for(int i=0;i<12;i++) Assert.IsTrue(inv.stash.AddDuffle(100));
            Assert.IsFalse(inv.BuyZipTie());
            Assert.AreEqual(1200,inv.stash.Value);
        }

        [Test]
        public void DragFillsTargetAndLeavesExcessInSource()
        {
            var data=GameSaveData.NewCareer();
            var inv=data.inventory;
            for (int i=0;i<7;i++) inv.stash.Pack();
            for (int i=0;i<3;i++) inv.BuyZipTie();
            Assert.IsTrue(inv.stash.QuickTransfer(1,inv.pack));
            int target=inv.pack.ZipTieIndex;
            Assert.AreEqual(8,inv.pack.ItemAt(target).Quantity);
            for (int i=0;i<5;i++) inv.BuyZipTie();
            Assert.IsTrue(inv.stash.Transfer(1,inv.pack,inv.pack[target].position,false));
            Assert.AreEqual(10,inv.pack.ItemAt(target).Quantity);
            Assert.AreEqual(3,inv.stash.ItemAt(1).Quantity);
            Assert.IsTrue(SaveValidator.Valid(data));
        }

        [Test]
        public void OldCashAndNewChangeValidateIndependently()
        {
            var data=GameSaveData.NewCareer();
            data.inventory.stash.Pack();
            string legacy=JsonUtility.ToJson(data).Replace("\"changeCount\":0,","").Replace("\"extraIds\":[],","");
            var restored=JsonUtility.FromJson<GameSaveData>(legacy);
            Assert.IsTrue(SaveValidator.Valid(restored));
            Assert.IsTrue(restored.inventory.BuyZipTie());
            Assert.AreEqual(50,restored.inventory.stash.Value);
            restored.inventory.stash.ItemAt(0).changeCount=2;
            Assert.IsFalse(SaveValidator.Valid(restored));
        }
    }
}
