using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class RobmeTests
    {
        [Test]
        public void RingExchangeSurvivesSaveAndOnlyFirstAttemptConsumesCutters()
        {
            var data=GameSaveData.NewCareer();
            var inv=data.inventory;
            inv.pack.Receive(ItemInstance.Create(Barter.Ring));
            Assert.NotNull(Barter.Cutters.Exchange(data));
            inv.stash.Receive(ItemInstance.Create("jewel_pouch"));
            inv.stash.Receive(ItemInstance.Create(Barter.Ring));
            inv.stash.Receive(ItemInstance.Create("Ruby"));
            string ruby=inv.stash.ItemAt(1).cashIds[1];
            Assert.Null(Barter.Cutters.Exchange(data));
            Assert.NotNull(Barter.Cutters.Exchange(data));
            Assert.AreEqual(ruby,inv.stash.ItemAt(1).cashIds[0]);
            var kit=inv.stash.ItemAt(2);
            Assert.True(kit.IsCutters);
            Assert.True(Barter.Art);
            Assert.True(Resources.Load<GameObject>("ReserveCutters"));
            string dir=Path.Combine(Path.GetTempPath(),"rr-barter-"+System.Guid.NewGuid());
            try
            {
                Assert.True(new SaveManager(dir).TrySave(data));
                var loaded=new SaveManager(dir).Load(null);
                Assert.True(SaveValidator.Valid(loaded));
                Assert.AreEqual(kit.uuid,loaded.inventory.stash.ItemAt(2).uuid);
                Assert.AreEqual(ruby,loaded.inventory.stash.ItemAt(1).cashIds[0]);
            }
            finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
            var pack=new Backpack();
            var vault=new BankVault(new System.Random(12)){Tools=true};
            Assert.False(vault.CommitKit(pack));
            pack.Receive(kit);
            pack.Receive(ItemInstance.Create(ItemDefinition.Cutters));
            Assert.True(vault.CanTrace(pack));
            Assert.AreEqual(2,pack.Count);
            vault.Wire=vault.Terminal(0)==3 ? 1 : 0;
            Assert.True(vault.CommitKit(pack));
            Assert.False(vault.Cut());
            Assert.True(vault.CommitKit(pack));
            Assert.AreEqual(1,pack.Count);
        }

        [Test]
        public void FullStashCannotConsumeBaggedPaymentWithoutRoomForDelivery()
        {
            var data=GameSaveData.NewCareer();
            var inv=data.inventory;
            Assert.True(inv.stash.Receive(ItemInstance.Create("jewel_pouch")));
            foreach(string id in new[]{"Ruby","Ruby","Ruby","Emerald","Emerald"})
                Assert.True(inv.stash.Receive(ItemInstance.Create(id)));
            while(inv.stash.Receive(ItemInstance.Create(ItemDefinition.Cutters))) {}
            string before=JsonUtility.ToJson(inv.stash);
            Assert.AreEqual("Make room in your stash",Barter.For("jewel_roll").Exchange(data));
            Assert.AreEqual(before,JsonUtility.ToJson(inv.stash));
            for(int i=inv.stash.Count-1;i>=0;i--)
                if(inv.stash.ItemAt(i).IsCutters) inv.stash.Discard(i);
            Assert.Null(Barter.For("jewel_roll").Exchange(data));
            Assert.AreEqual(0,inv.stash.ItemAt(1).Occupied);
            Assert.AreEqual("jewel_roll",inv.stash.ItemAt(2).definitionId);
        }

        [Test]
        public void EveryBarterRequiresItsIngredientsAndPreservesCashAndUnrelatedItems()
        {
            Assert.AreEqual(9,Barter.Gear.Length);
            foreach(var trade in Barter.Gear)
            {
                var data=GameSaveData.NewCareer();
                var inv=data.inventory;
                var keep=inv.stash.ItemAt(0).uuid;
                for(int i=0;i<5;i++) Assert.True(inv.stash.AddDuffle(1000));
                var before=JsonUtility.ToJson(inv);
                Assert.NotNull(trade.Exchange(data));
                Assert.AreEqual(before,JsonUtility.ToJson(inv));
                foreach(var cost in trade.costs)
                    for(int i=0;i<cost.count;i++) Assert.True(inv.stash.Receive(ItemInstance.Create(cost.id)),cost.id);
                if(trade==Barter.Pro)
                {
                    Assert.NotNull(trade.Exchange(data));
                    data.progress.Award(Objective.Till);
                    data.progress.Award(Objective.TwoStores);
                    data.progress.Award(Objective.Office);
                }
                Assert.Null(trade.Exchange(data),trade.title);
                Assert.AreEqual(5000,inv.stash.Value);
                Assert.AreEqual(keep,inv.stash.ItemAt(0).uuid);
                Assert.AreEqual(trade.product==ItemDefinition.Lockpick?5:trade.product==ItemDefinition.ZipTie?2:1,
                    inv.stash.ItemAt(inv.stash.SmallestStack(trade.product)).Quantity);
                foreach(var cost in trade.costs) Assert.Zero(FenceMarket.Collect(inv.stash,cost.id).Count);
                Assert.NotNull(trade.Exchange(data));
                Assert.True(SaveValidator.Valid(data),trade.title);
            }
        }

        [Test]
        public void PartialToolDeliveryRollsBackAndRepeatableRecipesMatchShop()
        {
            Assert.AreSame(Barter.Picks,SupplyRequest.Repeatable[0]);
            Assert.AreSame(Barter.Pro,SupplyRequest.Repeatable[3]);
            var data=GameSaveData.NewCareer();
            var grid=data.inventory.stash;
            for(int i=0;i<9;i++) Assert.True(grid.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
            foreach(var id in new[]{"jewel_pouch","Bangle","Bangle","Ruby"})
                Assert.True(grid.Receive(ItemInstance.Create(id)));
            while(grid.Receive(ItemInstance.Create("module"))) {}
            var before=JsonUtility.ToJson(grid);
            Assert.AreEqual("Make room in your stash",Barter.For(ItemDefinition.ZipTie).Exchange(data));
            Assert.AreEqual(before,JsonUtility.ToJson(data.inventory.stash));
            grid.Discard(grid.Count-1);
            Assert.Null(Barter.For(ItemDefinition.ZipTie).Exchange(data));
            Assert.AreEqual(10,data.inventory.stash.ItemAt(1).Quantity);
            Assert.AreEqual(1,data.inventory.stash.ItemAt(data.inventory.stash.ZipTieIndex).Quantity);
        }

        [Test]
        public void GuaranteedRingVariesAmongPremiumPads()
        {
            var budget=LootBudget.Load(GameSession.Job.Royale);
            var pads=new System.Collections.Generic.HashSet<(string,int)>();
            for(int seed=0;seed<200;seed++)
            {
                var pad=budget.RingSlot(new System.Random(seed));
                Assert.AreEqual("Premium",budget.Case(pad.Item1).slots[pad.Item2]);
                pads.Add(pad);
            }
            Assert.AreEqual(9,pads.Count);
        }

        [Test]
        public void AmmoPurchasesPayFromStashAndNeverReloadTheGun()
        {
            var data=GameSaveData.NewCareer();
            var inv=data.inventory;
            Assert.IsFalse(inv.BuyBullets());
            inv.stash.Pack();
            inv.stash.Receive(ItemInstance.Create("batteries"));
            inv.stash.Receive(ItemInstance.Create("energy"));
            Assert.Null(Barter.For(ItemDefinition.Magazine).Exchange(data));
            Assert.AreEqual(0,inv.stash.ItemAt(1).Rounds);
            Assert.IsTrue(inv.BuyBullets());
            Assert.AreEqual(0,inv.stash.ItemAt(1).Rounds);
            Assert.AreEqual(10,inv.stash.ItemAt(2).Quantity);
            Assert.IsTrue(inv.stash.LoadBullets(2));
            Assert.AreEqual(10,inv.stash.ItemAt(1).Rounds);
            Assert.AreEqual(50,inv.stash.Value);
            Assert.AreEqual(30,new PistolAmmo(inv.pack,data.equippedMagazine).Total);
            Assert.IsTrue(SaveValidator.Valid(data));
        }

        [Test]
        public void AmmoCheckoutNeedsRoomUnlessPaymentCreatesIt()
        {
            var inv=new GarageInventory();
            for (int i=0;i<24;i++) inv.stash.AddDuffle(100);
            var before=JsonUtility.ToJson(inv);
            Assert.AreEqual(GarageInventory.PurchaseStatus.NoSpace,inv.QuoteBullets());
            Assert.IsFalse(inv.BuyBullets());
            Assert.AreEqual(before,JsonUtility.ToJson(inv));
            inv=new GarageInventory();
            for (int i=0;i<96;i++) inv.stash.Pack();
            Assert.IsTrue(inv.BuyBullets());
            Assert.AreEqual(9550,inv.stash.Value);
            Assert.AreEqual(10,inv.stash.ItemAt(inv.stash.Count-1).Rounds);
        }

        [Test]
        public void EvenTheFirstCompactBagCostsStashCash()
        {
            var inventory = new GarageInventory();
            inventory.pack.AddDuffle(700);
            Assert.IsFalse(inventory.BuyDuffle());
            Assert.AreEqual(700,inventory.pack.Value);
            inventory.pack.Discard(0);
            Assert.AreEqual(500,inventory.DufflePrice);
            Assert.False(inventory.BuyDuffle());
            for(int i=0;i<5;i++)Assert.True(inventory.stash.Pack());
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
        public void NoSpaceCannotConsumeCashOrGrantAnItem(bool bagged)
        {
            var inv = new GarageInventory();
            if (bagged) for (int i=0;i<24;i++) inv.stash.AddDuffle(100);
            else
            {
                // Paying frees part of one row but cannot clear a 2x2 footprint.
                for (int i=0;i<5;i++) inv.stash.Pack();
                while (inv.stash.Receive(ItemInstance.Create(ItemDefinition.Knife))) {}
            }
            var before = JsonUtility.ToJson(inv);
            Assert.AreEqual(GarageInventory.PurchaseStatus.NoSpace,inv.QuoteDuffle(out _));
            Assert.IsFalse(inv.BuyDuffle());
            Assert.AreEqual(before,JsonUtility.ToJson(inv));
        }

        [Test]
        public void PayingWithLooseCashCreatesDeliverySpace()
        {
            var inv = new GarageInventory();
            for (int i=0;i<96;i++) inv.stash.Pack();
            Assert.IsTrue(inv.BuyDuffle());
            Assert.AreEqual(9100,inv.stash.Value);
            Assert.AreEqual(47,inv.stash.Count);
            Assert.IsTrue(inv.stash.HasDuffle);
        }
    }
}
