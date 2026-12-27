using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // Persistent identifiers. Add new entries at the end.
    internal enum Objective { Till=0, TwoStores=1, Ledger=2, Clean=3, Office=4, Crown=5, Safes=6, Headshots=7, ThreeStores=8, Reserve=9, Shopping=10, Employees=11, Inspect=12, Fingers=13, Grid=14, Business=15, Delivery=16, Track=17, Tools=18, Diamond=19, Records=20, Odds=21, Professional=22 }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class Contract
    {
        [Serializable] sealed class Catalog { public int version=0; public Entry[] missions=null; }
        [Serializable] sealed class Entry
        {
            public string key=null,name=null,goal=null,reward=null,requires=null,art=null;
            public int threshold=0;
        }
        internal readonly Objective id;
        internal readonly string name,goal,reward,art;
        internal readonly Objective? prerequisite;
        internal readonly int threshold;
        Contract(Entry row,Objective key,Objective? pre)
        {
            id=key; name=row.name; goal=row.goal; reward=row.reward;
            prerequisite=pre; threshold=row.threshold;art=row.art;
        }
        static Contract[] catalog;
        internal static Contract[] All=>catalog??=Parse(Resources.Load<TextAsset>("Loot/Missions").text);
        internal static Contract[] Parse(string json)
        {
            var config=JsonUtility.FromJson<Catalog>(json);
            int count=Enum.GetValues(typeof(Objective)).Length;
            if(config?.version!=1||config.missions?.Length!=count) throw new InvalidOperationException("Invalid mission catalog");
            var result=new Contract[count];
            foreach(var row in config.missions)
            {
                if(row==null||!Enum.TryParse<Objective>(row.key,out var key)||key.ToString()!=row.key||
                    (uint)key>=count||result[(int)key]!=null||row.threshold<=0||
                    string.IsNullOrWhiteSpace(row.name)||string.IsNullOrWhiteSpace(row.goal)||
                    string.IsNullOrWhiteSpace(row.reward)||string.IsNullOrWhiteSpace(row.art))
                    throw new InvalidOperationException("Invalid mission definition");
                Objective? pre=null;
                if(!string.IsNullOrEmpty(row.requires))
                {
                    // Dependencies point backward in the stable chapter ordering.
                    if(!Enum.TryParse<Objective>(row.requires,out var required)||required.ToString()!=row.requires||
                        (uint)required>=(uint)key) throw new InvalidOperationException("Invalid prerequisite for "+row.key);
                    pre=required;
                }
                result[(int)key]=new Contract(row,key,pre);
            }
            return result;
        }
        internal static Contract Get(Objective id)=>All[(int)id];
    }

    [Serializable]
    internal class MissionCareer
    {
        [Serializable] internal class Grant
        {
            public Objective from;
            public string item;
            public int count;
            public bool claimed;
        }
        [Serializable] internal class Kill
        {
            public int raid,seconds;
            public string location,actor;
            public StrikeKind weapon;
            public bool head;
        }
        public CareerStatistics statistics=new();
        public int raids,escapes,deaths,arrests,abandons,kills,heads,safes,locks,bestHaul,bestStores,peak;
        public long jewelrySales;
        public long pickedUp,extracted,jewels,sales,spent;
        public List<Objective> completed=new(), displayed=new();
        public List<Grant> grants=new();
        public List<Kill> recent=new();
        internal static readonly Objective[] Chapter={Objective.Till,Objective.Shopping,Objective.Employees,
            Objective.Ledger,Objective.Inspect,Objective.Fingers,Objective.Grid,Objective.Business,Objective.Delivery,
            Objective.Office,Objective.Crown,Objective.Track,Objective.Tools,Objective.Diamond,Objective.Records,Objective.Reserve};
        internal bool ChapterComplete=>Array.TrueForAll(Chapter,Done);
        internal bool Done(Objective id)=>completed.Contains(id);
        internal bool Open(Objective id)=>!Done(id) && (!(Contract.Get(id).prerequisite is Objective pre)||Done(pre));
        internal int Waiting
        {
            get { int n=0; foreach(var line in grants) if(!line.claimed) n++; return n; }
        }
        internal static bool Trophy(Objective id)=>id is Objective.Ledger or Objective.Crown or Objective.Clean or Objective.Safes or Objective.Reserve;
        internal void Award(Objective id)
        {
            if (!Open(id)) return;
            completed.Add(id);
            statistics.Award(this,id);
            if (Trophy(id)) displayed.Add(id);
            if (id is Objective.Till or Objective.TwoStores)
                grants.Add(new Grant{from=id,item=ItemDefinition.Lockpick,count=3});
        }

        internal bool Claim(GarageInventory inventory,Grant line)
        {
            if (!grants.Contains(line)||line.claimed) return false;
            // Try the whole line on a detached grid. A partial merge must not leak on failure.
            var next=JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(inventory.stash));
            for(int i=0;i<line.count;i++)
                if (!next.Receive(ItemInstance.Create(line.item))) return false;
            inventory.stash=next;
            line.claimed=true;
            statistics.Record("claim."+line.item,line.count);
            return true;
        }

        internal bool Valid()
        {
            if (statistics?.Valid()!=true || jewelrySales<0 || jewelrySales>sales || completed==null||displayed==null||grants==null||recent==null||recent.Count>64||recent.Count>kills||
                raids<0||escapes<0||deaths<0||arrests<0||abandons<0||raids!=(long)escapes+deaths+arrests+abandons||
                kills<0||heads<0||heads>kills||safes<0||locks<0||bestHaul<0||bestStores<0||peak<0||
                pickedUp<0||extracted<0||jewels<0||sales<0||spent<0) return false;
            var seen=new HashSet<Objective>();
            foreach(var id in completed)
                if ((uint)id>=Contract.All.Length || !seen.Add(id) ||
                    Contract.Get(id).prerequisite is Objective pre && !seen.Contains(pre)) return false;
            seen.Clear();
            foreach(var id in displayed) if (!Done(id)||!Trophy(id)||!seen.Add(id)) return false;
            var keys=new HashSet<(Objective,string)>();
            foreach(var g in grants)
            {
                if (g==null||!Done(g.from)||!keys.Add((g.from,g.item))) return false;
                if (g.item==ItemDefinition.Lockpick && g.count==3 && g.from is Objective.Till or Objective.TwoStores) continue;
                if (g.from!=Objective.TwoStores||g.item!="duffle_standard"||g.count!=1) return false;
            }
            foreach(var k in recent)
                if(k==null||k.raid<1||k.raid>raids||k.seconds<0||k.location is not ("Corner Shop" or "8/12 Market" or "Royale" or "Royale Bank") &&
                    !System.Array.Exists(AlphaLevel.Maps,m=>m.title==k.location)||
                    k.actor is not ("Civilian" or "Guard" or "Officer")||
                    (uint)k.weapon>(uint)StrikeKind.Bash) return false;
            // Older format-4 careers can still claim their original Double Dip bag.
            return (!Done(Objective.Till)||keys.Contains((Objective.Till,ItemDefinition.Lockpick))) &&
                (!Done(Objective.TwoStores)||keys.Contains((Objective.TwoStores,ItemDefinition.Lockpick)));
        }

        internal static int Appraise(ItemInstance i)
        {
            if(i==null) return 0;
            int gear=Barter.For(i.definitionId) is SupplyRequest trade ? trade.UnitValue*i.Quantity : i.Bag?.price ?? (i.IsMedicine ? GarageInventory.MedicinePrice(i.IsShot)*i.Quantity :
                i.Goods!=null ? i.Goods.price*i.Quantity : 0);
            return i.Worth+gear+i.Rounds*GarageInventory.BulletPrice/ItemInstance.StackLimit;
        }
        internal static int Worth(GameSaveData data)
        {
            int value=Appraise(data.slot1)+Appraise(data.slot2)+Appraise(data.equippedMagazine);
            void Add(Backpack grid) { for(int i=0;i<grid.Count;i++) value+=Appraise(grid.ItemAt(i)); }
            Add(data.inventory.pack); Add(data.inventory.Pockets); Add(data.inventory.stash);
            foreach(var item in data.recoveredGear)value+=Appraise(item);
            foreach(var drop in data.garageDrops) value+=Appraise(drop.item);
            return value;
        }
        internal void AppraiseCareer(GameSaveData data)=>peak=Math.Max(peak,Worth(data));
    }
}
