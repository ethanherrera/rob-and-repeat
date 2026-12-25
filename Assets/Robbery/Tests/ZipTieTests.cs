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
            for (int i=0;i<11;i++) Assert.IsTrue(inv.stash.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
            Assert.AreEqual(600,inv.stash.Value);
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
            Assert.False(inv.BuyBullets());
            s.Pack();
            Assert.True(inv.BuyBullets());
            Assert.AreEqual(50,s.Value);
            Assert.True(s.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
            Assert.True(s.AddDuffle(0));
            Assert.False(s.MoveToDuffle(s.ZipTieIndex));
            Assert.True(s.MoveToDuffle(0));
            Assert.True(s.Withdraw(2));
            Assert.AreEqual(50,s.ItemAt(3).Cash);
            Assert.True(inv.BuyBullets());
            Assert.AreEqual(0,s.Value);
            Assert.True(s.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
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
            for (int i=0;i<7;i++) inv.stash.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
            Assert.IsTrue(inv.stash.QuickTransfer(1,inv.pack));
            for (int i=0;i<5;i++) inv.stash.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
            Assert.IsTrue(inv.stash.QuickTransfer(1,inv.pack));
            Assert.AreEqual(10,inv.pack.ItemAt(0).Quantity);
            Assert.AreEqual(2,inv.pack.ItemAt(1).Quantity);
            Assert.AreEqual(1000,inv.stash.Value);
        }

        [Test]
        public void FullStashNeverChargesForFailedDelivery()
        {
            var inv=new GarageInventory();
            for(int i=0;i<24;i++) Assert.IsTrue(inv.stash.AddDuffle(100));
            Assert.IsFalse(inv.BuyBullets());
            Assert.AreEqual(2400,inv.stash.Value);
        }

        [Test]
        public void DragFillsTargetAndLeavesExcessInSource()
        {
            var data=GameSaveData.NewCareer();
            var inv=data.inventory;
            for (int i=0;i<5;i++) Assert.True(inv.pack.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
            for (int i=0;i<7;i++) inv.stash.Pack();
            for (int i=0;i<3;i++) inv.stash.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
            Assert.IsTrue(inv.stash.QuickTransfer(1,inv.pack));
            int target=inv.pack.ZipTieIndex;
            Assert.AreEqual(8,inv.pack.ItemAt(target).Quantity);
            for (int i=0;i<5;i++) inv.stash.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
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
            Assert.IsTrue(restored.inventory.BuyBullets());
            Assert.AreEqual(50,restored.inventory.stash.Value);
            restored.inventory.stash.ItemAt(0).changeCount=2;
            Assert.IsFalse(SaveValidator.Valid(restored));
        }
    }
}
