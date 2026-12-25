using NUnit.Framework;
using UnityEngine;
using System.Linq;

namespace RobAndRepeat.Tests
{
    public class LootBudgetTests
    {
        [TestCase("Corner",1200,16)]
        [TestCase("Market",2400,16)]
        [TestCase("Royale",2000,16)]
        public void PhysicalCountsAndDollarsReconcile(string id,int dollars,int count)
        {
            var budget=LootBudget.Load(System.Enum.Parse<GameSession.Job>(id));
            var sources=new[]{budget.register,budget.safe};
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
        public void RoyaleUsesAllAuthoredSlotsAndOnlyEligiblePieces()
        {
            var cases=LootBudget.Load(GameSession.Job.Royale).cases;
            Assert.AreEqual(14,cases.Select(c=>c.id).Distinct().Count());
            var slots=cases.SelectMany(c=>c.slots).ToArray();
            Assert.AreEqual(66,slots.Length);
            Assert.AreEqual(52,slots.Count(x=>x=="Standard"));
            Assert.AreEqual(9,slots.Count(x=>x=="Premium"));
            Assert.AreEqual(5,slots.Count(x=>x=="Featured"));
            foreach (var entry in Jewelry.Pool("Featured").entries)
                Assert.GreaterOrEqual((int)entry.definition.tier,(int)Jewelry.Tier.Rare);
        }

        [Test]
        public void EveryBagHasAssetsAndOnlyCompactCanBeBoughtForCash()
        {
            Assert.AreEqual(6,BagCatalog.All.Length);
            foreach (var spec in BagCatalog.All)
            {
                Assert.IsNotNull(Resources.Load<GameObject>(spec.model));
                Assert.IsTrue(spec.Art);
                var inv=new GarageInventory();
                for (int i=0;i<4;i++) inv.stash.AddDuffle(1000);
                bool compact=spec.id==ItemDefinition.Duffle;
                Assert.AreEqual(compact,inv.BuyBag(spec));
                Assert.AreEqual(compact?3500:4000,inv.stash.Value);
                if(!compact)
                {
                    Assert.NotNull(Barter.For(spec.id));
                    Assert.True(inv.stash.Receive(ItemInstance.Create(spec.id)));
                }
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
        public void SixPiecePouchRetainsItsContentsAndFitsThreeMoreAfterReload()
        {
            var data=GameSaveData.NewCareer();
            var stash=data.inventory.stash;
            var pouch=ItemInstance.Create("jewel_pouch");
            Assert.True(stash.Receive(pouch));
            string[] mix={"Royale","Ruby","Solitaire"};
            for(int i=0;i<6;i++)Assert.True(stash.Receive(ItemInstance.Create(mix[i%3])));
            var copy=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            Assert.True(SaveValidator.Valid(copy));
            var grid=copy.inventory.stash;
            var restored=grid.ItemAt(1);
            Assert.AreEqual(pouch.uuid,restored.uuid);
            CollectionAssert.AreEqual(pouch.cashIds,restored.cashIds);
            int used=grid.Used;
            foreach(var kind in mix)Assert.True(grid.Receive(ItemInstance.Create(kind)));
            Assert.AreEqual(used,grid.Used);
            Assert.AreEqual(9,restored.Occupied);
            var ids=restored.cashIds.ToArray();
            Assert.True(new InventoryActions(_=>{}).WithdrawAll(grid,1,Assert.Fail));
            Assert.Zero(restored.Occupied);
            for(int i=0;i<ids.Length;i++)Assert.AreEqual(ids[i],grid.ItemAt(grid.Count-1-i).uuid);
            Assert.True(SaveValidator.Valid(copy));
        }

        [TestCase("jewel_pouch",9)]
        [TestCase("jewel_roll",22)]
        [TestCase("jewel_case",66)]
        public void PieceLimitAndIndexedTransfersSurviveSaleAndSave(string kind,int limit)
        {
            var data=GameSaveData.NewCareer();
            var stash=data.inventory.stash;
            var container=ItemInstance.Create(kind);
            Assert.IsTrue(stash.Receive(container));
            int filled=0, sounds=0;
            stash.DuffleFilled+=()=>filled++;
            var actions=new InventoryActions(_=>sounds++);
            for (int i=0;i<limit;i++) Assert.IsTrue(stash.Receive(ItemInstance.Create("Royale")));
            Assert.AreEqual(limit,container.Occupied);
            Assert.AreEqual(1,filled);
            Assert.AreEqual(limit*300,stash.LootValue);
            Assert.AreEqual(0,stash.Value);
            Assert.IsTrue(stash.Receive(ItemInstance.Create("Ruby")));
            Assert.AreEqual(3,stash.Count);
            Assert.IsFalse(actions.DepositAt(stash,2,stash,1));
            Assert.IsFalse(actions.DepositAt(stash,2,stash,0));
            Assert.IsFalse(actions.TakePiece(stash,1,1,stash,1));
            Assert.AreEqual(0,sounds);
            string id=container.cashIds[1];
            Assert.IsTrue(actions.TakePiece(stash,1,1,stash));
            Assert.AreEqual(id,stash.ItemAt(3).uuid);
            Assert.IsTrue(actions.DepositAt(stash,2,stash,1));
            Assert.AreEqual(2,sounds);
            Assert.AreEqual(2,filled);
            Assert.AreEqual(limit*300+60,stash.LootValue);
            var copy=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            Assert.IsTrue(SaveValidator.Valid(copy));
            var grid=copy.inventory.stash;
            Assert.AreEqual(id,grid.ItemAt(2).uuid);
            Assert.AreEqual("Ruby",grid.ItemAt(1).EntryAt(limit-1).kind);
            Assert.IsTrue(grid.Withdraw(1));
            Assert.AreEqual(60,grid.ItemAt(3).Worth);
            Assert.IsTrue(SaveValidator.Valid(copy));
            Assert.AreEqual(limit+1,new FenceMarket(copy).Pieces);
            stash.ItemAt(1).contents[0]=new ItemInstance.Entry{kind="Ruby",value=0};
            Assert.IsFalse(SaveValidator.Valid(data));
            stash.ItemAt(1).contents[0]=new ItemInstance.Entry{kind=ItemDefinition.Cash,value=10};
            Assert.IsFalse(SaveValidator.Valid(data));
        }

        [Test]
        public void JewelryTransfersNeverConsumeTheWrongPiece()
        {
            var pack=new Backpack();
            var first=ItemInstance.Create("jewel_pouch");
            pack.Receive(first);
            var piece=ItemInstance.Create("Solitaire");
            pack.Receive(piece);
            pack.Receive(ItemInstance.Create("jewel_roll"));
            Assert.IsTrue(pack.TakePiece(0,0,pack,1));
            Assert.AreEqual(piece.uuid,pack.ItemAt(1).cashIds.Single());
            Assert.IsFalse(pack.TakePiece(1,0,pack,cell:Vector2Int.zero));
            while (pack.Used<pack.Width*pack.Height) Assert.IsTrue(pack.Receive(ItemInstance.Create(ItemDefinition.Magazine)));
            Assert.IsFalse(pack.TakePiece(1,0,pack));
            Assert.AreEqual(piece.uuid,pack.ItemAt(1).cashIds.Single());
            Assert.AreEqual(125,pack.LootValue);
        }

        [Test]
        public void CatalogRollsAreRepeatableAndAllAssetsResolve()
        {
            foreach (var id in new[]{"Standard","Premium","Featured"})
            {
                var table=Jewelry.Pool(id);
                var a=new System.Random(21);
                var b=new System.Random(21);
                foreach (var e in table.entries)
                {
                    Assert.IsTrue(e.definition.Model);
                    Assert.IsTrue(e.definition.Icon);
                    Assert.AreEqual(e.definition.price,ItemInstance.Create(e.item).Worth);
                }
                for (int i=0;i<200;i++) Assert.AreSame(table.Roll(a),table.Roll(b));
            }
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
            Assert.IsTrue(inv.BuyBullets());
            Assert.AreEqual(13,inv.stash.Value);
            inv.stash.Receive(ItemInstance.Loot(ItemDefinition.Cash,187));
            Assert.IsTrue(inv.BuyBullets());
            Assert.IsTrue(inv.BuyBullets());
            Assert.AreEqual(100,inv.stash.Value);
            Assert.IsTrue(inv.BuyBullets());
            Assert.AreEqual(50,inv.stash.Value);
        }
    }
}
