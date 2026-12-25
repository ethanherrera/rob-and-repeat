using UnityEngine;

namespace RobAndRepeat
{
    // Shop and Requests share the same recipes and checkout path.
    internal static class Barter
    {
        internal const string Ring="Solitaire";
        static Texture2D art;
        internal static Texture2D Art=>art ? art : art=Resources.Load<Texture2D>("JobUI/ReserveCutters");
        internal static readonly SupplyRequest Cutters=new("Reserve cutters","Reserve cutters",ItemDefinition.Cutters,1,0,null,(Ring,1));
        internal static readonly SupplyRequest Picks=new("Pocket tools","5 lockpicks",ItemDefinition.Lockpick,5,0,null,("cigarettes",2),("lighter",1));
        internal static readonly SupplyRequest Pro=new("Time is money","Pro duffle","duffle_pro",1,0,null,("Royale",2),(Ring,3));
        internal static readonly SupplyRequest[] Gear={
            Picks,
            new("Zip ties","2 zip ties",ItemDefinition.ZipTie,2,0,null,("Bangle",2),("Ruby",1)),
            new("Pistol magazine","Empty magazine",ItemDefinition.Magazine,1,0,null,("batteries",1),("energy",1)),
            new("Jewelry pouch","Jewelry pouch","jewel_pouch",1,0,null,("cigarettes",3),("batteries",2),("alcohol",2)),
            new("Standard duffle","Standard duffle","duffle_standard",1,0,null,("Emerald",3),(Ring,2)),
            new("Jewelry roll","Jewelry roll","jewel_roll",1,0,null,("Ruby",3),("Emerald",2)),
            Pro,
            new("Jewelry case","Jewelry case","jewel_case",1,0,null,("Royale",2),("Pearls",3),(Ring,2)),
            Cutters
        };
        internal static SupplyRequest For(string id)
        {
            foreach(var recipe in Gear) if(recipe.product==id) return recipe;
            return null;
        }

        static readonly System.Collections.Generic.Dictionary<string,string> hints=new();
        internal static string Use(string id)
        {
            if(hints.TryGetValue(id,out var hint)) return hint;
            foreach(var recipe in Gear)
                foreach(var cost in recipe.costs)
                    if(cost.id==id)
                        hint=hint==null ? "Trade for "+recipe.title.ToLowerInvariant() : "Used in multiple Robme trades";
            return hints[id]=hint;
        }
    }
}
