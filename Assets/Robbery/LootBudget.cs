using System;
using UnityEngine;

namespace RobAndRepeat
{
    [Serializable]
    internal sealed class LootBudget
    {
        [Serializable]
        internal struct Source
        {
            public string id;
            public int count,dollars,minimum,maximum;
            internal void Roll(System.Random random)
            {
                if(maximum==0)return;
                if(minimum<count || maximum<minimum || maximum>count*ItemInstance.CashLimit)
                    throw new InvalidOperationException("Invalid cash roll");
                dollars=random.Next(minimum/50,maximum/50+1)*50;
            }

            internal int ValueAt(int index)
            {
                if (index<0 || index>=count) throw new ArgumentOutOfRangeException(nameof(index));
                return dollars/count+(index<dollars%count ? 1 : 0);
            }

            internal void Validate(int limit)
            {
                if (count<1 || count>limit || dollars<count || dollars>1000000)
                    throw new InvalidOperationException("Invalid pickup count or value for "+id);
            }
        }
        public Source register,safe;
        [Serializable] internal sealed class Display
        {
            public string id;
            public string[] slots;
        }
        public Display[] cases;
        [NonSerialized] internal int jewelryTotal;
        internal int Total => register.dollars+safe.dollars+jewelryTotal;

        internal (string,int) RingSlot(System.Random random)
        {
            (string,int) chosen=default;
            int count=0;
            foreach(var display in cases)
                for(int i=0;i<display.slots.Length;i++)
                    if(display.slots[i]=="Premium" && random.Next(++count)==0) chosen=(display.id,i);
            if(count==0) throw new InvalidOperationException("Royale needs a premium display");
            return chosen;
        }

        internal Display Case(string id) => Array.Find(cases,c=>c.id==id)
            ?? throw new InvalidOperationException("Missing display "+id);
        internal static LootBudget Load(GameSession.Job job)
        {
            var data=JsonUtility.FromJson<LootBudget>(Resources.Load<TextAsset>("Loot/"+job).text);
            data.register.Validate(8);
            data.safe.Validate(8);
            if (data.cases==null || (job!=GameSession.Job.Royale && data.cases.Length!=0))
                throw new InvalidOperationException("Unexpected case budget");
            return data;
        }
    }

    [Serializable]
    internal sealed class BagSpec
    {
        public string id,title,model,icon;
        public int width,height,capacity,price;
        public bool jewelry;
        public Vector3 size;
        internal Vector2Int Cells => new(width,height);
        internal Texture2D Art => art ? art : art=Resources.Load<Texture2D>("JobUI/"+icon);
        [NonSerialized] Texture2D art;
    }

    [Serializable, Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class BagCatalog
    {
        public BagSpec[] bags;
        static BagCatalog catalog;
        internal static BagSpec[] All => (catalog??=JsonUtility.FromJson<BagCatalog>(
            Resources.Load<TextAsset>("Loot/Bags").text)).bags;
        internal static BagSpec Get(string id)
        {
            foreach (var spec in All) if (spec.id==id) return spec;
            return null;
        }
    }
}
