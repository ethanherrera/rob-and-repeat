using NUnit.Framework;
using UnityEngine;
using System.Linq;

namespace RobAndRepeat.Tests
{
    public class LootBudgetTests
    {
        [TestCase("Corner",1200,16)]
        [TestCase("Market",2400,16)]
        [TestCase("Royale",8000,82)]
        public void PhysicalCountsAndDollarsReconcile(string id,int dollars,int count)
        {
            var budget=LootBudget.Load(System.Enum.Parse<GameSession.Job>(id));
            var sources=budget.cases.Concat(new[]{budget.register,budget.safe}).ToArray();
            Assert.AreEqual(dollars,budget.Total);
            Assert.AreEqual(count,sources.Sum(s=>s.count));
            foreach (var source in sources)
            {
                var amounts=Enumerable.Range(0,source.count).Select(source.ValueAt).ToArray();
                Assert.AreEqual(source.dollars,amounts.Sum());
                Assert.LessOrEqual(amounts.Max()-amounts.Min(),1);
            }
        }

        [Test]
        public void EveryBagHasAssetsAndCanBeBoughtAndMoved()
        {
            Assert.AreEqual(6,BagCatalog.All.Length);
            foreach (var spec in BagCatalog.All)
            {
                Assert.IsNotNull(Resources.Load<GameObject>(spec.model));
                Assert.IsTrue(spec.Art);
                var inv=new GarageInventory();
                for (int i=0;i<4;i++) inv.stash.AddDuffle(1000);
                Assert.IsTrue(inv.BuyBag(spec));
                Assert.AreEqual(4000-spec.price,inv.stash.Value);
                Assert.IsTrue(inv.stash.QuickTransfer(inv.stash.Count-1,inv.pack));
                Assert.AreEqual(spec.Cells,inv.pack[0].size);
                if (spec.width!=spec.height)
                {
                    Assert.IsTrue(inv.pack.Move(0,Vector2Int.zero,true));
                    Assert.AreEqual(spec.height,inv.pack[0].width);
                }
            }
        }

        [Test]
        public void CategoryCapacityAndIndividualIdentitySurviveSaveAndWithdrawal()
        {
            var data=GameSaveData.NewCareer();
            var s=data.inventory.stash;
            Assert.IsTrue(s.Receive(ItemInstance.Create("jewel_pouch")));
            var ring=ItemInstance.Loot("Solitaire",490);
            var cash=ItemInstance.Loot(ItemDefinition.Cash,187);
            s.Receive(ring);
            s.Receive(cash);
            s.Receive(ItemInstance.Loot("Solitaire",90));
            s.Receive(ItemInstance.Loot("Solitaire",90));
            Assert.AreEqual(4,s.Count);
            Assert.AreEqual(187,s.Value);
            Assert.AreEqual(857,s.LootValue);
            Assert.IsFalse(s.DepositAt(2,s,0));
            Assert.IsFalse(s.DepositAt(2,s,1));
            Assert.IsTrue(data.inventory.BuyLockpick());
            Assert.AreEqual(137,s.Value);
            var copy=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            Assert.IsTrue(SaveValidator.Valid(copy));
            var grid=copy.inventory.stash;
            Assert.IsTrue(grid.Withdraw(0));
            Assert.AreEqual(cash.uuid,grid.ItemAt(grid.Count-1).uuid);
            Assert.AreEqual(137,grid.ItemAt(grid.Count-1).Cash);
            Assert.IsTrue(grid.Withdraw(1));
            Assert.AreEqual(ring.uuid,grid.ItemAt(grid.Count-1).uuid);
            Assert.AreEqual(490,grid.ItemAt(grid.Count-1).Worth);
            Assert.IsTrue(SaveValidator.Valid(copy));
            s.ItemAt(1).contents[0]=new ItemInstance.Entry{kind="Ruby",value=501};
            Assert.IsFalse(SaveValidator.Valid(data));
            s.ItemAt(1).contents[0]=new ItemInstance.Entry{kind=ItemDefinition.Cash,value=10};
            Assert.IsFalse(SaveValidator.Valid(data));
        }

        [Test]
        public void LargerBagWinsThenFullestAndOverflowStaysWhole()
        {
            var grid=Backpack.Stash();
            grid.AddDuffle(800);
            grid.Receive(ItemInstance.Create("duffle_standard"));
            grid.Receive(ItemInstance.Create("duffle_standard"));
            grid.Receive(ItemInstance.Loot(ItemDefinition.Cash,2900));
            grid.Receive(ItemInstance.Loot(ItemDefinition.Cash,63));
            grid.Receive(ItemInstance.Loot(ItemDefinition.Cash,187));
            Assert.AreEqual(800,grid.StoredAt(0));
            Assert.AreEqual(2963,grid.StoredAt(1));
            Assert.AreEqual(187,grid.StoredAt(2));
        }

        [Test]
        public void OldBagsAndJewelryRetainOriginalValuesAndIds()
        {
            var data=GameSaveData.NewCareer();
            var stash=data.inventory.stash;
            var old=stash.ItemAt(0);
            old.cashIds.Add(System.Guid.NewGuid().ToString());
            old.cashIds.Add(System.Guid.NewGuid().ToString());
            old.changeCount=1;
            old.contents=null;
            var ring=ItemInstance.Create("Solitaire");
            ring.amount=0;
            ring.extraIds.Add(System.Guid.NewGuid().ToString());
            stash.Import(new RectInt(2,0,1,1),ring);
            Assert.IsTrue(SaveValidator.Valid(data));
            Assert.AreEqual(1750,stash.LootValue);
            Assert.IsTrue(stash.Separate(1));
            Assert.IsTrue(stash.Withdraw(0));
            Assert.AreEqual(50,stash.ItemAt(3).Cash);
            Assert.AreEqual(1750,stash.LootValue);
            Assert.IsTrue(SaveValidator.Valid(data));
        }

        [Test]
        public void SpendingOddBundlesNeverCreatesMoney()
        {
            var inv=new GarageInventory();
            inv.stash.Receive(ItemInstance.Loot(ItemDefinition.Cash,63));
            Assert.IsTrue(inv.BuyZipTie());
            Assert.AreEqual(13,inv.stash.Value);
            inv.stash.Receive(ItemInstance.Loot(ItemDefinition.Cash,187));
            Assert.IsTrue(inv.BuyAmmo(true));
            Assert.AreEqual(100,inv.stash.Value);
            Assert.IsTrue(inv.BuyLockpick());
            Assert.AreEqual(50,inv.stash.Value);
        }
    }
}
