using UnityEngine;
using Status=RobAndRepeat.GarageInventory.PurchaseStatus;

namespace RobAndRepeat
{
    internal sealed class Barter
    {
        internal const string Ring="Solitaire";
        internal static readonly Barter Cutters=new(ItemDefinition.Cutters,Ring,0,"Reserve cutters");
        internal static readonly Barter Roll=new("jewel_roll","Ruby",900,"Jewelry roll");
        internal readonly string Product,Payment,Title;
        internal readonly int Cash;
        static Texture2D art;
        internal static Texture2D Art=>art ? art : art=Resources.Load<Texture2D>("JobUI/ReserveCutters");
        Barter(string product,string payment,int cash,string title)
        {
            Product=product;
            Payment=payment;
            Cash=cash;
            Title=title;
        }
        internal static string Use(string id)=>id==Cutters.Payment ? "Robme trade for reserve cutters" :
            id==Roll.Payment ? "Robme trade for a jewelry roll" : null;

        // Simulate the entire exchange, including space freed by either payment.
        internal Status Quote(GarageInventory inventory,out int count,out Backpack delivered)
        {
            delivered=null;
            var lot=FenceMarket.Collect(inventory.stash,Payment);
            count=lot.Count;
            if(count==0) return Status.MissingItem;
            if(inventory.stash.Value<Cash) return Status.InsufficientCash;
            var copy=JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(inventory.stash));
            FenceMarket.Remove(copy,lot,1);
            var trial=new GarageInventory{stash=copy,pack=inventory.pack};
            bool fits=BagCatalog.Get(Product) is BagSpec bag ? trial.BuyBag(bag,Cash) :
                Cash==0 && copy.Receive(ItemInstance.Create(Product));
            if(!fits) return Status.NoSpace;
            delivered=copy;
            return Status.Ready;
        }
        internal bool Buy(GarageInventory inventory)
        {
            if(Quote(inventory,out _,out var delivered)!=Status.Ready) return false;
            inventory.stash=delivered;
            return true;
        }
    }
}
