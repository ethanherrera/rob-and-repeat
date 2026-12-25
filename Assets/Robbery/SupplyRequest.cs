using UnityEngine;

namespace RobAndRepeat
{
    internal sealed class SupplyRequest
    {
        internal readonly string title,reward,product;
        internal readonly Objective? contract;
        readonly int cash,quantity;
        internal readonly (string id,int count)[] costs;
        internal SupplyRequest(string name,string reward,string product,int quantity,int cash,Objective? contract,
            params (string id,int count)[] costs)
        {
            title=name;this.reward=reward;this.product=product;this.quantity=quantity;
            this.cash=cash;this.contract=contract;this.costs=costs;
        }
        internal static SupplyRequest[] Repeatable=>Requests.All;
        static class Requests
        {
            internal static readonly SupplyRequest[] All={
                Barter.Picks,
                new("Short circuit","Bypass device","bypass",1,0,null,("batteries",2),("board",1)),
                new("Signal kit","3 trackers","tracker",3,0,null,("batteries",1),("board",1)),
                Barter.Pro,
                new("Night shift","$125",null,0,125,null,("energy",2),("chocolate",2)),
                new("Spare parts","$600",null,0,600,null,("board",1),("batteries",2))
            };
        }
        static readonly SupplyRequest shopping=new("Shopping List","$500",null,0,500,Objective.Shopping,("energy",3),("cigarettes",2),("lighter",1));
        static readonly SupplyRequest tools=new("Tools of the Trade","3 trackers","tracker",3,0,Objective.Tools,("board",2),("module",1));
        static readonly SupplyRequest cutters=new("Blood Diamond","Reserve cutters",ItemDefinition.Cutters,1,0,Objective.Diamond,(Barter.Ring,1));
        static readonly SupplyRequest money=new("Blood Diamond","$135",null,0,135,Objective.Diamond,(Barter.Ring,1));
        internal static SupplyRequest HandIn(Objective id,bool alternate=false)=>id switch {
            Objective.Shopping=>shopping,Objective.Tools=>tools,Objective.Diamond=>alternate?money:cutters,_=>null};
        internal bool Locked(GameSaveData data)=>this==Barter.Pro && !data.progress.Done(Objective.Office);

        internal int UnitValue
        {
            get
            {
                int total=0;
                foreach(var cost in costs) total+=cost.count*(Merchandise.Find(cost.id)?.price??Jewelry.Price(cost.id));
                return total/quantity;
            }
        }

        internal string Quote(GameSaveData data,int[] owned,out Backpack delivery)
        {
            delivery=null;
            if(contract is Objective id && !data.progress.Open(id)) return "Contract unavailable";
            var stash=data.inventory.stash;
            bool missing=false;
            for(int i=0;i<costs.Length;i++)
            {
                int count=FenceMarket.Collect(stash,costs[i].id).Count;
                if(owned!=null) owned[i]=count;
                missing|=count<costs[i].count;
            }
            if(Locked(data)) return "Complete Inside Job to unlock this bag";
            if(missing) return "Missing items in stash";
            // Recollect after each payment because removing a stack shifts later indices.
            var trial=JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(stash));
            foreach(var cost in costs)
                FenceMarket.Remove(trial,FenceMarket.Collect(trial,cost.id),cost.count);
            if(cash>0&&!trial.ReceivePayout(cash))return "Make room in your stash";
            for(int i=0;i<quantity;i++)
                if(!trial.Receive(ItemInstance.Create(product)))return "Make room in your stash";
            delivery=trial;
            return null;
        }

        internal string Exchange(GameSaveData data)
        {
            var error=Quote(data,null,out var delivery);
            if(error!=null) return error;
            data.inventory.stash=delivery;
            data.progress.statistics.Record("trade."+(contract?.ToString()??product??costs[0].id),cash);
            if(contract.HasValue)data.progress.Award(contract.Value);
            data.progress.AppraiseCareer(data);
            return null;
        }
    }
}
