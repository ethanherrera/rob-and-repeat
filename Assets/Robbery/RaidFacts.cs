using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class RaidFacts
    {
        // A district is one raid. The same store object survives travel between buildings.
        internal static RaidFacts Active;
        internal enum Source { Register, Counter, Safe, Case, Pocket, Bank, Bullion }
        readonly Dictionary<string,(Component site,Source kind)> origins=new();
        readonly HashSet<Component> doors=new(), safes=new(), sequences=new(), carried=new();
        readonly Dictionary<string,string> issued=new();
        readonly List<MissionCareer.Kill> log=new();
        readonly MissionCareer career;
        readonly float start=Time.time;
        internal int kills,heads,locks,cash,jewelry,picked,goods;
        internal bool till,inside,ledger,crown,bullion,settled;
        internal bool chapterCompleted;
        internal bool inspected,disabled,officeVisited,heat,delivered,records,stolenKey;
        internal readonly HashSet<MissionBend.Fixture> marked=new();
        internal readonly HashSet<string> lifted=new();
        internal bool Open(Objective id)=>career.Open(id);
        internal int Stores=>carried.Count;
        internal string summary;
        // Keep the garage snapshot unchanged until the same settlement that commits loot.
        internal readonly CareerStatistics statistics;
        internal RaidFacts(MissionCareer career)
        {
            this.career=career;
            statistics=JsonUtility.FromJson<CareerStatistics>(JsonUtility.ToJson(career.statistics));
            statistics.Begin(career.raids+1);
        }
        internal void TagPockets(Backpack pockets,Component site)
        {
            for(int i=0;i<pockets.Count;i++)
            {
                var item=pockets.ItemAt(i);
                if(item.IsCash || item.IsJewelry || item.Goods!=null) origins.TryAdd(item.uuid,(site,Source.Pocket));
                if(item.Goods!=null)foreach(var id in item.extraIds)origins.TryAdd(id,(site,Source.Pocket));
            }
        }
        internal bool ReceiveCash(Backpack pack,ItemInstance loot,Component store,Source source)
        {
            // Receive can cut a fragment to finish a partially full loose stack.
            int amount=loot.Cash;
            origins[loot.uuid]=(store,source);
            if(!pack.Receive(loot)) { origins.Remove(loot.uuid);return false; }
            statistics.Record("loot."+source,amount);
            picked+=amount;
            return true;
        }
        internal void Register(ItemInstance loot,Component site,Source source)
        {
            origins[loot.uuid]=(site,source);
            statistics.Record("loot."+source,loot.Worth);
            picked+=loot.Cash;
        }
        internal void Split(string original,string part)
        {
            if (origins.TryGetValue(original,out var origin)) origins[part]=origin;
        }
        internal void Pick(Store site,bool office)
        {
            statistics.Record("lock");
            locks++;
            if(office) doors.Add(site);
        }
        internal void OpenSafe(Component site)
        {
            if(!safes.Add(site)) return;
            statistics.Record("safe");
            if(doors.Contains(site)) sequences.Add(site);
        }
        internal void Kill(Store store,StrikeKind kind,bool head,string actor)
        {
            if(settled) return;
            statistics.Record("kill."+kind,head?1:0);
            kills++;
            if(head) heads++;
            if(log.Count==64) log.RemoveAt(0);
            log.Add(new MissionCareer.Kill{raid=career.raids+1,seconds=(int)(Time.time-start),weapon=kind,
                head=head,actor=actor,location=store.Venue?GameSession.JobName:store.AtBank?"Royale Bank":store.Royale?"Royale":store.Market?"8/12 Market":"Corner Shop"});
        }
        internal string Special(Store store)
        {
            string id=!store.Royale && store.Market && career.Open(Objective.Ledger) ? "red_ledger" :
                store.Royale && career.Open(Objective.Crown) ? "royale_crown" : null;
            return id!=null&&!issued.ContainsKey(id)?id:null;
        }
        internal bool Original(ItemInstance item)=>issued.TryGetValue(item.definitionId,out var id)&&id==item.uuid;
        internal bool Issued(string id)=>issued.ContainsKey(id);
        internal void Issue(ItemInstance item)=>issued.Add(item.definitionId,item.uuid);

        internal Backpack ProtectedItems;
        internal void Inspect(Backpack pack,bool extracting=false)
        {
            carried.Clear();
            cash=jewelry=goods=0;
            till=inside=ledger=crown=bullion=records=stolenKey=false;
            void Count(string uuid,int value,bool jewel)
            {
                if(value<=0||!origins.TryGetValue(uuid,out var src)) return;
                carried.Add(src.site);
                if(settled && extracting) statistics.Record("secured."+src.kind,value);
                bullion|=src.kind==Source.Bullion;
                if(jewel) jewelry+=value; else cash+=value;
                till|=src.kind is Source.Register or Source.Counter;
                inside|=src.kind==Source.Safe&&sequences.Contains(src.site);
            }
            for(int i=0;i<pack.Count+(ProtectedItems?.Count??0);i++)
            {
                var item=i<pack.Count ? pack.ItemAt(i) : ProtectedItems.ItemAt(i-pack.Count);
                if(item.Goods is {price:>0})
                {
                    void CountGoods(string id)
                    {
                        if(!origins.TryGetValue(id,out var src))return;
                        if(settled && extracting) statistics.Record("goods."+item.definitionId);
                        goods++;
                        carried.Add(src.site);
                    }
                    CountGoods(item.uuid);
                    foreach(var id in item.extraIds)CountGoods(id);
                }
                stolenKey|=item.definitionId==ItemDefinition.StaffKey && lifted.Contains(item.uuid);
                records|=item.definitionId=="records"&&issued.TryGetValue("records",out var recordId)&&recordId==item.uuid;
                ledger|=item.definitionId=="red_ledger"&&issued.TryGetValue(item.definitionId,out var ledgerId)&&ledgerId==item.uuid;
                crown|=item.definitionId=="royale_crown"&&issued.TryGetValue(item.definitionId,out var crownId)&&crownId==item.uuid;
                int root=item.Worth;
                for(int n=0;n<item.cashIds.Count;n++)
                {
                    int value=item.EntryAt(n).value;
                    Count(item.cashIds[n],value,item.IsJewelBag);
                    root-=value;
                }
                Count(item.uuid,root,item.IsJewelry);
            }
        }
        internal int Progress(Objective id)=>id switch {
            Objective.Reserve=>bullion?1:0,Objective.Till=>till?1:0,Objective.TwoStores=>Stores,Objective.Ledger=>ledger?1:0,
            Objective.Clean=>kills==0?cash+jewelry:0,Objective.Office=>inside?1:0,Objective.Crown=>crown?1:0,
            Objective.Safes=>career.safes+safes.Count,Objective.Headshots=>career.heads+heads,
            Objective.ThreeStores=>Math.Max(career.bestStores,Stores),
            Objective.Employees=>officeVisited?1:0,Objective.Inspect=>inspected?1:0,
            Objective.Fingers=>stolenKey&&!heat?1:0,Objective.Grid=>disabled&&jewelry>0?1:0,
            Objective.Delivery=>delivered?1:0,Objective.Track=>marked.Count,Objective.Records=>records?1:0,
            Objective.Odds=>career.escapes+(settled?1:0),Objective.Professional=>bullion&&!heat?1:0,
            _=>0
        };

        internal void Finish(JobOutcome outcome,Backpack pack)
        {
            if(settled) return;
            settled=true;
            bool escaped=outcome==JobOutcome.Escaped;
            Inspect(pack,escaped);
            var earned=new List<Objective>();
            foreach(var job in Contract.All)
                if((escaped||job.id is Objective.Safes or Objective.Headshots)&&career.Open(job.id)&&Progress(job.id)>=job.threshold)
                    earned.Add(job.id);
            career.statistics=statistics;
            career.raids++;
            career.kills+=kills; career.heads+=heads; career.locks+=locks; career.safes+=safes.Count;
            career.pickedUp+=picked;
            career.recent.AddRange(log);
            if(career.recent.Count>64) career.recent.RemoveRange(0,career.recent.Count-64);
            if(escaped)
            {
                career.escapes++; career.extracted+=cash; career.jewels+=jewelry;
                career.bestHaul=Math.Max(career.bestHaul,cash+jewelry);
                career.bestStores=Math.Max(career.bestStores,Stores);
            }
            else if(outcome==JobOutcome.Died) career.deaths++;
            else if(outcome==JobOutcome.Busted) career.arrests++;
            else career.abandons++;
            bool before=career.ChapterComplete;
            foreach(var id in earned) career.Award(id);
            career.statistics.Finish(this,outcome,safes.Count);
            chapterCompleted=!before && career.ChapterComplete;
            if(earned.Count>0) summary=Contract.Get(earned[0]).name+(earned.Count>1?"  +"+(earned.Count-1):"");
        }
    }
}
