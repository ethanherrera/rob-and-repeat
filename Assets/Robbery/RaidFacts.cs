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
        internal enum Source { Register, Counter, Safe, Case, Pocket }
        readonly Dictionary<string,(Store site,Source kind)> origins=new();
        readonly HashSet<Store> doors=new(), safes=new(), sequences=new(), carried=new();
        readonly Dictionary<string,string> issued=new();
        readonly List<MissionCareer.Kill> log=new();
        readonly MissionCareer career;
        readonly float start=Time.time;
        internal int kills,heads,locks,cash,jewelry,picked;
        internal bool till,inside,ledger,crown,settled;
        internal int Stores=>carried.Count;
        internal string summary;
        internal RaidFacts(MissionCareer career) { this.career=career; }
        internal void TagPockets(Backpack pockets,Store site)
        {
            for(int i=0;i<pockets.Count;i++)
            {
                var item=pockets.ItemAt(i);
                if(item.IsCash) origins.TryAdd(item.uuid,(site,Source.Pocket));
            }
        }
        internal bool ReceiveCash(Backpack pack,ItemInstance loot,Store store,Source source)
        {
            // Receive can cut a fragment to finish a partially full loose stack.
            int amount=loot.Cash;
            origins[loot.uuid]=(store,source);
            if(!pack.Receive(loot)) { origins.Remove(loot.uuid);return false; }
            picked+=amount;
            return true;
        }
        internal void Register(ItemInstance loot,Store site,Source source)
        {
            origins[loot.uuid]=(site,source);
            picked+=loot.Cash;
        }
        internal void Split(string original,string part)
        {
            if (origins.TryGetValue(original,out var origin)) origins[part]=origin;
        }
        internal void Pick(Store site,bool office)
        {
            locks++;
            if(office) doors.Add(site);
        }
        internal void OpenSafe(Store site)
        {
            if(safes.Add(site)&&doors.Contains(site)) sequences.Add(site);
        }
        internal void Kill(Store store,StrikeKind kind,bool head,string actor)
        {
            if(settled) return;
            kills++;
            if(head) heads++;
            if(log.Count==64) log.RemoveAt(0);
            log.Add(new MissionCareer.Kill{raid=career.raids+1,seconds=(int)(Time.time-start),weapon=kind,
                head=head,actor=actor,location=store.Royale?"Royale":store.Market?"8/12 Market":"Corner Shop"});
        }
        internal string Special(Store store)
        {
            string id=!store.Royale && store.Market && career.Open(Objective.Ledger) ? "red_ledger" :
                store.Royale && career.Open(Objective.Crown) ? "royale_crown" : null;
            return id!=null&&!issued.ContainsKey(id)?id:null;
        }
        internal void Issue(ItemInstance item)=>issued.Add(item.definitionId,item.uuid);

        internal void Inspect(Backpack pack)
        {
            carried.Clear();
            cash=jewelry=0;
            till=inside=ledger=crown=false;
            void Count(string uuid,int value,bool jewel)
            {
                if(value<=0||!origins.TryGetValue(uuid,out var src)) return;
                carried.Add(src.site);
                if(jewel) jewelry+=value; else cash+=value;
                till|=src.kind is Source.Register or Source.Counter;
                inside|=src.kind==Source.Safe&&sequences.Contains(src.site);
            }
            for(int i=0;i<pack.Count;i++)
            {
                var item=pack.ItemAt(i);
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
            Objective.Till=>till?1:0,Objective.TwoStores=>Stores,Objective.Ledger=>ledger?1:0,
            Objective.Clean=>kills==0?cash+jewelry:0,Objective.Office=>inside?1:0,Objective.Crown=>crown?1:0,
            Objective.Safes=>career.safes+safes.Count,Objective.Headshots=>career.heads+heads,
            _=>Math.Max(career.bestStores,Stores)
        };

        internal void Finish(JobOutcome outcome,Backpack pack)
        {
            if(settled) return;
            settled=true;
            Inspect(pack);
            bool escaped=outcome==JobOutcome.Escaped;
            var earned=new List<Objective>();
            foreach(var job in Contract.All)
                if((escaped||job.id is Objective.Safes or Objective.Headshots)&&career.Open(job.id)&&Progress(job.id)>=job.threshold)
                    earned.Add(job.id);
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
            foreach(var id in earned) career.Award(id);
            if(earned.Count>0) summary=Contract.Get(earned[0]).name+(earned.Count>1?"  +"+(earned.Count-1):"");
        }
    }
}
