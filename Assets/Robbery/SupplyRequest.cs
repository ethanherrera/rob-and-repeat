using UnityEngine;

namespace RobAndRepeat
{
    internal sealed class SupplyRequest
    {
        internal readonly string title,reward,product;
        internal readonly Objective? contract;
        readonly int cash,quantity;
        internal readonly (string id,int count)[] costs;
        SupplyRequest(string name,string reward,string product,int quantity,int cash,Objective? contract,
            params (string id,int count)[] costs)
        {
            title=name;this.reward=reward;this.product=product;this.quantity=quantity;
            this.cash=cash;this.contract=contract;this.costs=costs;
        }
        internal static readonly SupplyRequest[] Repeatable={
            new("Pocket tools","5 lockpicks",ItemDefinition.Lockpick,5,0,null,("cigarettes",2),("lighter",1)),
            new("Short circuit","Bypass device","bypass",1,0,null,("batteries",2),("board",1)),
            new("Signal kit","3 trackers","tracker",3,0,null,("batteries",1),("board",1)),
            new("Time is money","Pro duffle","duffle_pro",1,0,null,("Royale",2)),
            new("Night shift","$125",null,0,125,null,("energy",2),("chocolate",2)),
            new("Spare parts","$600",null,0,600,null,("board",1),("batteries",2))
        };
        static readonly SupplyRequest shopping=new("Shopping List","Standard duffle and $500","duffle_standard",1,500,Objective.Shopping,("energy",3),("cigarettes",2),("lighter",1));
        static readonly SupplyRequest tools=new("Tools of the Trade","3 trackers","tracker",3,0,Objective.Tools,("board",2),("module",1));
        static readonly SupplyRequest cutters=new("Blood Diamond","Reserve cutters",ItemDefinition.Cutters,1,0,Objective.Diamond,(Barter.Ring,1));
        static readonly SupplyRequest money=new("Blood Diamond","$135",null,0,135,Objective.Diamond,(Barter.Ring,1));
        internal static SupplyRequest HandIn(Objective id,bool alternate=false)=>id switch {
            Objective.Shopping=>shopping,Objective.Tools=>tools,Objective.Diamond=>alternate?money:cutters,_=>null};
        internal string Exchange(GameSaveData data)
        {
            if(contract is Objective id && !data.progress.Open(id))return "Contract unavailable";
            var trial=JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(data.inventory.stash));
            foreach(var cost in costs)
            {
                var lot=FenceMarket.Collect(trial,cost.id);
                if(lot.Count<cost.count)return "Missing items in stash";
                FenceMarket.Remove(trial,lot,cost.count);
            }
            if(cash>0&&!trial.ReceivePayout(cash))return "Make room in your stash";
            for(int i=0;i<quantity;i++)
                if(!trial.Receive(ItemInstance.Create(product)))return "Make room in your stash";
            data.inventory.stash=trial;
            if(contract.HasValue)data.progress.Award(contract.Value);
            data.progress.AppraiseCareer(data);
            return null;
        }
    }
}
