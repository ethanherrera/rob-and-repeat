using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class GoodsTests
    {
        [Test]
        public void AislesSupplyThePouchAndFridgesNeverStockCigarettes()
        {
            for(int seed=0;seed<500;seed++)
            {
                var random=new System.Random(seed);
                int corner=0,market=0;
                foreach(var source in Merchandise.All.sources)
                for(int i=0;i<source.count;i++)
                {
                    if(!source.Stock(random,i) || source.Roll(random,i)!="cigarettes")continue;
                    Assert.AreNotEqual("Coolers",source.fixture);
                    if(source.fixture!="Shelves")continue;
                    if(source.site=="Corner")corner++;
                    if(source.site=="Market")market++;
                }
                Assert.GreaterOrEqual(corner,1);
                Assert.GreaterOrEqual(market,2);
            }
        }

        [Test]
        public void CompareStoreBudgetsOnMatchingSeeds()
        {
            const int trials=5000;
            int trades=0;
            var loose=new int[3];
            var stored=new int[3];
            var baseline=new int[3];
            for(int seed=0;seed<trials;seed++)
            {
                var random=new System.Random(seed);
                int alcohol=0,batteries=0;
                foreach(var source in Merchandise.All.sources)
                {
                    int site=source.site=="Corner"?0:source.site=="Market"?1:2;
                    for(int i=0;i<source.count;i++)
                    {
                        bool counter=source.fixture=="Counter" && i==0;
                        if(!counter)baseline[site]++;
                        if(!source.Stock(random,i))continue;
                        if(counter)loose[site]++;else stored[site]++;
                        var id=source.Roll(random,i);
                        if(site==2)continue;
                        if(id=="batteries")batteries++;
                        if(id=="alcohol")alcohol++;
                    }
                }
                if(alcohol>=2 && batteries>=2)trades++;
            }
            for(int i=0;i<3;i++)
            {
                TestContext.WriteLine($"Store {i} containers {baseline[i]/trials} to {(float)stored[i]/trials}, loose {(float)loose[i]/trials}");
                Assert.That((float)stored[i]/baseline[i],Is.InRange(.5f,.85f));
                if(i<2)Assert.That((float)loose[i]/trials,Is.InRange(.55f,.75f));
            }
            TestContext.WriteLine($"Pouch barter available in {trades} of {trials} runs");
            Assert.Greater(trades,trials/4);
        }

        [Test]
        public void StashCountsUnitsRatherThanCellsOrStackCount()
        {
            var inventory=GameSaveData.NewCareer().inventory;
            Assert.AreEqual(1,inventory.stash.UnitsOf(ItemDefinition.Duffle));
            Assert.Zero(inventory.stash.UnitsOf(ItemDefinition.Ibuprofen));
            for(int i=0;i<13;i++)inventory.stash.Receive(ItemInstance.Create(ItemDefinition.Ibuprofen));
            Assert.AreEqual(13,inventory.stash.UnitsOf(ItemDefinition.Ibuprofen));
            Assert.True(inventory.stash.Receive(ItemInstance.LoadedMagazine()));
            Assert.AreEqual(1,inventory.stash.UnitsOf(ItemDefinition.Magazine));
            Assert.Zero(inventory.stash.UnitsOf(ItemDefinition.Bullet));
        }

        [Test] public void EveryGoodHasArtAndPersistentStacksRoundTrip()
        {
            foreach(var g in Merchandise.All.items)
            {
                Assert.IsNotNull(g.Icon,g.id);
                Assert.IsNotNull(Resources.Load<GameObject>("Merchandise/"+g.id).GetComponentInChildren<MeshRenderer>(),g.id);
                var data=GameSaveData.NewCareer();
                for(int n=0;n<=g.limit;n++)Assert.True(data.inventory.stash.Receive(ItemInstance.Create(g.id)),g.id);
                Assert.AreEqual(g.limit,data.inventory.stash.ItemAt(1).Quantity,g.id);
                var copy=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
                Assert.AreEqual(g.id is not ("parcel" or "records"),SaveValidator.Valid(copy),g.id);
            }
        }

        [Test] public void FullStashRejectsTradeWithoutTakingPayment()
        {
            var d=GameSaveData.NewCareer();
            var stash=d.inventory.stash;
            stash.Receive(ItemInstance.Create("Royale"));
            stash.Receive(ItemInstance.Create("Royale"));
            for(int i=0;i<3;i++) stash.Receive(ItemInstance.Create(Barter.Ring));
            d.progress.Award(Objective.Till);
            d.progress.Award(Objective.TwoStores);
            d.progress.Award(Objective.Office);
            while(stash.Receive(ItemInstance.Create("module"))) {}
            var original=JsonUtility.ToJson(stash);
            Assert.AreEqual("Make room in your stash",SupplyRequest.Repeatable[3].Exchange(d));
            Assert.AreEqual(original,JsonUtility.ToJson(d.inventory.stash));
        }

        [Test] public void FinalObjectiveSettlesChapterOnce()
        {
            var d=GameSaveData.NewCareer();
            var p=d.progress;
            p.Award(Objective.Till);
            p.Award(Objective.TwoStores);
            foreach(var id in MissionCareer.Chapter)if(id!=Objective.Reserve)p.Award(id);
            Assert.False(p.ChapterComplete);
            var facts=new RaidFacts(p);
            var bag=new Backpack();
            var bar=ItemInstance.Loot("GoldBar",1300);
            bag.Receive(bar);
            facts.Register(bar,null,RaidFacts.Source.Bullion);
            facts.Finish(JobOutcome.Escaped,bag);
            Assert.True(facts.chapterCompleted);
            var next=new RaidFacts(p);
            next.Finish(JobOutcome.Escaped,bag);
            Assert.False(next.chapterCompleted);
        }

        [Test] public void ShoppingListIsAtomicAndCanOnlyBeRedeemedOnce()
        {
            var d=GameSaveData.NewCareer();
            d.progress.Award(Objective.Till);
            var r=SupplyRequest.HandIn(Objective.Shopping);
            foreach(var id in new[]{"energy","energy","energy","cigarettes","cigarettes"})d.inventory.stash.Receive(ItemInstance.Create(id));
            var before=JsonUtility.ToJson(d);
            Assert.NotNull(r.Exchange(d));
            Assert.AreEqual(before,JsonUtility.ToJson(d));
            d.inventory.stash.Receive(ItemInstance.Create("lighter"));
            Assert.IsNull(r.Exchange(d));
            Assert.AreEqual(500,d.inventory.stash.Value);
            Assert.AreEqual(-1,d.inventory.stash.SmallestStack("duffle_standard"));
            Assert.NotNull(r.Exchange(d));
            Assert.True(SaveValidator.Valid(JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(d))));
        }

        [Test] public void MixedSalePaysOnceAndOnlyJewelryAdvancesContract()
        {
            var d=GameSaveData.NewCareer();
            d.inventory.stash.Receive(ItemInstance.Loot("Royale",2600));
            d.inventory.stash.Receive(ItemInstance.Create("board"));
            var f=new FenceMarket(d);
            for(int i=0;i<f.Lots.Count;i++)f.Stage(i,1);
            Assert.False(f.Commit(d));
            f.Confirming=true;
            Assert.True(f.Commit(d));
            Assert.False(f.Commit(d));
            Assert.AreEqual(2680,d.progress.sales);
            Assert.AreEqual(2600,d.progress.jewelrySales);
            Assert.True(d.progress.Done(Objective.Business));
            Assert.True(SaveValidator.Valid(JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(d))));
        }

        [Test] public void DeliveryRequiresOriginalAndEscape()
        {
            var d=GameSaveData.NewCareer();
            d.progress.Award(Objective.Till);
            d.progress.Award(Objective.Shopping);
            var facts=new RaidFacts(d.progress);
            var box=Backpack.Pockets();
            box.Delivery=facts;
            var bag=new Backpack();
            var parcel=ItemInstance.Create("parcel");
            facts.Issue(parcel);
            bag.Receive(ItemInstance.Create("parcel"));
            bag.Receive(parcel);
            Assert.False(bag.QuickTransfer(0,box));
            Assert.True(bag.QuickTransfer(1,box));
            Assert.False(box.QuickTransfer(0,bag));
            Assert.True(facts.delivered);
            facts.Finish(JobOutcome.Busted,bag);
            Assert.False(d.progress.Done(Objective.Delivery));
        }

        [Test] public void DisplayKeepsTheGapAndRemovesOnlyTheTakenModel()
        {
            var tray=new Store.Tray{Capacity=3};
            var root=new GameObject();
            try
            {
                for(int i=0;i<3;i++)
                {
                    var t=new GameObject().transform;
                    t.SetParent(root.transform);
                    tray.Pieces.Add(new Store.Tray.Piece{item=ItemInstance.Loot("Ruby",60),model=t});
                }
                var grid=tray.Open(null,null).Grid;
                var id=grid.ItemAt(1).uuid;
                var bag=new Backpack();
                Assert.True(grid.QuickTransfer(1,bag));
                Assert.AreEqual(id,bag.ItemAt(0).uuid);
                Assert.False(root.transform.GetChild(1).gameObject.activeSelf);
                Assert.AreEqual(2,tray.Pieces.Count);
                Assert.AreEqual(2,grid[1].x);
                Assert.AreSame(grid,tray.Open(null,null).Grid);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
