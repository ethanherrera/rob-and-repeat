using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class MissionTests
    {
        UnityEngine.Random.State random;
        GameSaveData data;
        MissionCareer career;
        Store a,b;
        RaidFacts facts;
        Backpack pack;
        [SetUp] public void Setup()
        {
            random=UnityEngine.Random.state;
            data=GameSaveData.NewCareer();
            career=data.progress;
            a=new GameObject("A").AddComponent<Store>();
            b=new GameObject("B").AddComponent<Store>();
            RaidFacts.Active=facts=new RaidFacts(career);
            pack=new Backpack();
        }
        [TearDown] public void Cleanup()
        {
            RaidFacts.Active=null;
            UnityEngine.Object.DestroyImmediate(a.gameObject);
            UnityEngine.Object.DestroyImmediate(b.gameObject);
            UnityEngine.Random.state=random;
        }
        void Loot(Store shop,RaidFacts.Source source=RaidFacts.Source.Register,int value=100)
        {
            var item=ItemInstance.Loot(ItemDefinition.Cash,value);
            facts.Register(item,shop,source);
            Assert.True(pack.Receive(item));
        }
        [Test] public void BankUsesEveryOrderAndChecksAllRingsTogether()
        {
            var seen=new System.Collections.Generic.HashSet<string>();
            for(int seed=0;seed<512;seed++)
            {
                var v=new BankVault(new System.Random(seed));
                Assert.False(v.Cut());
                v.Tools=true;
                string order="";
                for(int i=0;i<3;i++)
                {
                    order+=v.Terminal(i);
                    for(int n=0;n<4 && !v.Cut();n++) v.Move(1);
                    Assert.AreEqual(i+1,v.Cuts);
                }
                seen.Add(order);
                // No inspection flag. Knowing the digits is sufficient.
                v.Digits[0]=(v.Seal[0]-'0'+1)%10;
                Assert.True(v.SetRing());
                Assert.True(v.SetRing());
                Assert.False(v.SetRing());
                Assert.AreEqual(0,v.Ring);
                foreach(char c in v.Seal)
                {
                    for(int j=0;j<c-'0';j++) v.Move(1);
                    Assert.True(v.SetRing());
                }
                Assert.AreEqual(3,v.Ring);
            }
            Assert.AreEqual(24,seen.Count);
        }
        [Test] public void OnlyExtractedReserveGoldGrantsTheTrophy()
        {
            var bar=ItemInstance.Create("GoldBar");
            Assert.True(pack.Receive(ItemInstance.Create("jewel_pouch")));
            Assert.True(pack.Receive(bar));
            facts.Inspect(pack);
            Assert.AreEqual(0,facts.Progress(Objective.Reserve));
            facts.Register(bar,b,RaidFacts.Source.Bullion);
            facts.Finish(JobOutcome.Escaped,pack);
            Assert.True(career.displayed.Contains(Objective.Reserve));
            int slot=data.inventory.stash.Count;
            Assert.True(pack.QuickTransfer(0,data.inventory.stash));
            var restored=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            Assert.True(SaveValidator.Valid(restored));
            Assert.True(restored.progress.Done(Objective.Reserve));
            Assert.AreEqual(bar.uuid,restored.inventory.stash.ItemAt(slot).cashIds[0]);
            var offer=new FenceMarket(restored,"GoldBar");
            Assert.AreEqual(550,offer.Value);
            Assert.True(offer.Sell(restored));
            Assert.False(offer.Sell(restored));
            Assert.True(SaveValidator.Valid(restored));
        }
        [Test] public void CatalogResolvesArtAndRejectsCycles()
        {
            var text=Resources.Load<TextAsset>("Loot/Missions").text;
            foreach(var job in Contract.Parse(text)) Assert.IsNotNull(Resources.Load<Texture2D>("JobUI/"+job.art),job.name);
            Assert.Throws<InvalidOperationException>(()=>Contract.Parse(text.Replace("\"requires\": \"Till\"","\"requires\": \"Crown\"")));
        }
        [Test] public void OriginFollowsSplitAndNestedLootAndDoesNotCountExistingCash()
        {
            career.Award(Objective.Till);
            pack.AddDuffle(100);
            Loot(a); Loot(a);
            facts.Inspect(pack);
            Assert.AreEqual(1,facts.Stores);
            Loot(b,RaidFacts.Source.Safe,300);
            Assert.True(pack.Withdraw(0));
            facts.Inspect(pack);
            Assert.AreEqual(500,facts.cash);
            Assert.AreEqual(2,facts.Stores);
            pack.Discard(0);
            facts.Inspect(pack);
            Assert.AreEqual(1,facts.Stores);
            Assert.AreEqual(200,facts.cash);
        }
        [Test] public void SplitAtPickupAndPocketOriginsSurviveRepacking()
        {
            pack.Receive(ItemInstance.Loot(ItemDefinition.Cash,150));
            Assert.True(facts.ReceiveCash(pack,ItemInstance.Loot(ItemDefinition.Cash,175),a,RaidFacts.Source.Register));
            var pocket=Backpack.Pockets();
            pocket.Receive(ItemInstance.Create(ItemDefinition.Change));
            facts.TagPockets(pocket,b);
            Assert.True(pocket.QuickTransfer(0,pack));
            facts.Inspect(pack);
            Assert.AreEqual(225,facts.cash);
            Assert.AreEqual(2,facts.Stores);
            Assert.True(facts.till);
        }
        [Test] public void ObjectiveRequiresOriginalAndIsStrippedBeforeSave()
        {
            career.Award(Objective.Till);
            var ledger=ItemInstance.Create("red_ledger");
            facts.Issue(ledger);
            pack.Receive(ItemInstance.Create("red_ledger"));
            facts.Inspect(pack);
            Assert.False(facts.ledger);
            pack.Receive(ledger);
            facts.Finish(JobOutcome.Escaped,pack);
            data.CompleteJob(JobOutcome.Escaped,pack,null);
            Assert.True(career.Done(Objective.Ledger));
            Assert.AreEqual(0,pack.Count);
            Assert.True(SaveValidator.Valid(data));
        }
        [Test] public void DuplicateOrForgedGrantsAreRejected()
        {
            career.Award(Objective.Till);
            career.grants.Add(career.grants[0]);
            Assert.False(SaveValidator.Valid(data));
            career.grants.RemoveAt(1);
            career.grants[0].count=4;
            Assert.False(SaveValidator.Valid(data));
        }

        [Test] public void OneSettlementAndNoChainSkipping()
        {
            Loot(a); Loot(b);
            facts.Finish(JobOutcome.Escaped,pack);
            facts.Finish(JobOutcome.Escaped,pack);
            Assert.AreEqual(1,career.raids);
            Assert.AreEqual(1,career.Waiting);
            Assert.False(career.Done(Objective.TwoStores));
            Assert.AreEqual(200,career.extracted);
        }
        [Test] public void OfficeSequenceMustMatchTheSafe()
        {
            career.Award(Objective.Till);career.Award(Objective.TwoStores);
            facts.Pick(a,true);facts.OpenSafe(b);Loot(b,RaidFacts.Source.Safe);
            facts.Inspect(pack);Assert.False(facts.inside);
            facts.OpenSafe(a);facts.OpenSafe(a);Loot(a,RaidFacts.Source.Safe);
            facts.Finish(JobOutcome.Escaped,pack);
            Assert.True(career.Done(Objective.Office));
            Assert.AreEqual(2,career.safes);
        }
        [Test] public void FailedRaidKeepsCombatHistoryAndNoLoot()
        {
            Loot(a);Loot(b);
            for(int i=0;i<75;i++) facts.Kill(a,StrikeKind.Bullet,true,"Guard");
            facts.Finish(JobOutcome.Busted,pack);
            Assert.AreEqual(0,career.Waiting);
            Assert.AreEqual(0,career.extracted);
            Assert.AreEqual(64,career.recent.Count);
            Assert.True(career.Done(Objective.Headshots));
            Assert.True(career.Valid());
        }
        [Test] public void PendingAndClaimedAreAtomicAcrossColdLoads()
        {
            string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            try {
                career.Award(Objective.Till);career.Award(Objective.TwoStores);
                Assert.AreEqual(2,career.Waiting);
                // A pre-barter career retains the pending bag and its original grant order.
                career.grants.Insert(1,new MissionCareer.Grant{from=Objective.TwoStores,item="duffle_standard",count=1});
                var inv=data.inventory;
                inv.stash=Backpack.Stash();
                for(int i=0;i<7;i++) inv.stash.Receive(ItemInstance.Create(ItemDefinition.Lockpick));
                inv.stash.Receive(ItemInstance.Create("duffle_standard"));
                while(inv.stash.Receive(ItemInstance.Create(ItemDefinition.Knife))) {}
                Assert.False(career.Claim(inv,career.grants[1]));
                Assert.True(career.Claim(inv,career.grants[0]));
                Assert.False(career.Claim(inv,career.grants[0]));
                Assert.AreEqual(10,inv.stash.ItemAt(0).Quantity);
                var saves=new SaveManager(dir);
                Assert.True(saves.TrySave(data));
                var restored=new SaveManager(dir).Load(null);
                Assert.AreEqual(2,restored.progress.Waiting);
                restored.inventory.stash.Discard(1);
                Assert.True(restored.progress.Claim(restored.inventory,restored.progress.grants[1]));
                Assert.True(saves.TrySave(restored));
                var last=new SaveManager(dir).Load(null);
                Assert.AreEqual(1,last.progress.Waiting);
                Assert.False(last.progress.Claim(last.inventory,last.progress.grants[1]));
            } finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
        }
    }
}
