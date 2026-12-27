using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        CareerStatistics Tracking=>facts?.statistics??career?.progress.statistics;
        float inactive;
        void TrackTime(Keyboard key,Mouse mouse)
        {
            if(titleScreen || career==null || mode is ScreenMode.Pause or ScreenMode.Results or ScreenMode.SaveGame or ScreenMode.ConfirmExit) return;
            float dt=Time.unscaledDeltaTime;
            if(dt<=0||dt>2) return;
            if(Pad.Busy || key.anyKey.isPressed || mouse.delta.ReadValue()!=Vector2.zero || mouse.scroll.ReadValue()!=Vector2.zero ||
                mouse.leftButton.isPressed || mouse.rightButton.isPressed) inactive=0;
            else inactive+=dt;
            if(inactive>120) return;
            var stats=Tracking;
            if(!garage && (stats.current==null||!store)) return;
            Vector3 p=garage ? default : district ? district.CityPoint(player.transform.position) : player.transform.position;
            int site=garage || AlphaLive ? -1 : district ? district.Interior(p) : !store.Inside(p) ? -1 : store.Royale ? 2 : store.Market ? 1 : 0;
            stats.Tick(dt,garage,site,p,!garage && store.Dispatch.Heat!=Crime.None);
            if(mode is ScreenMode.Backpack or ScreenMode.Stash) stats.inventorySeconds+=dt;
            if(mode==ScreenMode.Robme) stats.shoppingSeconds+=dt;
            if(mode is ScreenMode.Brief or ScreenMode.Map) stats.planningSeconds+=dt;
        }
    }
}
