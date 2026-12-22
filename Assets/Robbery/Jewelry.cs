using UnityEngine;

namespace RobAndRepeat
{
    // The pickup, case child suffix and thumbnail all use the same stable asset ID.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class Jewelry
    {
        internal static int Price(string id) => id switch
        {
            "Solitaire"=>800, "Emerald"=>650, "Royale"=>1200,
            "Ruby"=>450, "Bangle"=>350, "Pearls"=>950, _=>0
        };

        internal static string Name(string id) => id switch
        {
            "Solitaire"=>"Diamond ring", "Emerald"=>"Emerald pendant", "Royale"=>"Royale watch",
            "Ruby"=>"Ruby earrings", "Bangle"=>"Gold bangle", "Pearls"=>"Sapphire pearls", _=>null
        };

        static readonly System.Collections.Generic.Dictionary<string,Texture2D> icons=new();
        internal static Texture2D Icon(string id)
        {
            if (!icons.TryGetValue(id,out var icon) || !icon)
                icons[id]=icon=Resources.Load<Texture2D>("JobUI/"+id);
            return icon;
        }
    }
}
