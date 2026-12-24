using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class GoodsTests
    {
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
            while(stash.Receive(ItemInstance.Create("module"))) {}
            var original=JsonUtility.ToJson(stash);
            Assert.NotNull(SupplyRequest.Repeatable[3].Exchange(d));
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
