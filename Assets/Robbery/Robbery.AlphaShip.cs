#if UNITY_EDITOR || RR_ALPHA_LEVELS
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // The pier, bow and bridge are independent. Only the radio call expires.
        // Actor slots and FBX part names refer to Sundog's frozen Job and Layout.
        const int ShipGangway=0, ShipBonded=1, ShipClerk=3, ShipBow=4;
        const float ShipCallPeriod=24, ShipCallLength=9, ShipSealWindow=60;

        sealed class ShipWatch
        {
            internal ItemInstance Manifest,NumberedKey,Pass;
            internal bool ReadManifest,MatchedKey,ClearedBridge,CutSeal;
            internal float Phase,Remaining;
            internal int LastSecond=-1;
            internal string Countdown;
        }
        ShipWatch shipWatch;

        void StartShipRoutes()
        {
            shipWatch=new ShipWatch
            {
                Manifest=AddAlphaToken(alphaPeople[ShipClerk],"records"),
                NumberedKey=AddAlphaToken(alphaPeople[ShipBonded],ItemDefinition.StaffKey,"No. 09 key"),
                Pass=AddAlphaToken(alphaPeople[ShipGangway],ItemDefinition.StaffCard,"Bridge pass")
            };
        }

        void StopShipRoutes() => shipWatch=null;

        void ShipNotice(string icon,string title,string detail) =>
            ShowToast(Resources.Load<Texture2D>("JobUI/"+icon),title,detail,duration:3f);

        internal void TickShipRoutes(float dt)
        {
            var watch=shipWatch;
            if (watch==null || dt<=0) return;
            if (!watch.ReadManifest && HoldingAlphaToken(watch.Manifest))
            {
                watch.ReadManifest=true;
                ShipNotice("Goods/records","D9 MANIFEST","Key 09 on cargo guard");
            }
            if (watch.CutSeal) return;
            watch.Phase=Mathf.Repeat(watch.Phase+dt,ShipCallPeriod);
            if (watch.Remaining<=0) return;
            float prior=watch.Remaining;
            watch.Remaining=Mathf.Max(0,prior-dt);
            if (watch.Remaining==0)
                ShipNotice("CallReceiver","H2 CALL ENDED","Retry at the bow");
            else if (prior>10 && watch.Remaining<=10)
                ShipNotice("ReserveCutters","H2 SEAL","10 seconds left");
        }

        internal bool TryShipRoute(Ray ray,bool pressed)
        {
            var watch=shipWatch;
            if (watch==null || !weapons.Unarmed || !weapons.HandsFree) return false;
            var clerk=alphaPeople[ShipClerk];
            var bow=alphaPeople[ShipBow];
            bool byClerk=!watch.ReadManifest && (ray.origin-clerk.Body.bounds.center).sqrMagnitude<9;
            bool byBow=!watch.CutSeal && (ray.origin-bow.Body.bounds.center).sqrMagnitude<9;
            if (!byClerk && !byBow) return false;
            var actor=AlphaTarget(ray,AlphaSearchReach);
            // Ordinary rear searches, knockouts, threats and body searches take priority.
            if (actor==null || actor.Down || actor.Alert || actor.Fear>0 || actor.Rig.Actor.Recovering ||
                AlphaRear(actor,ray.origin)) return false;
            if (byClerk && actor==clerk)
            {
                AlphaHint("Ask about D9");
                if (pressed) ShipNotice("Goods/records","TALLY CLERK","I keep the manifest");
                return true;
            }
            if (!byBow || actor!=bow) return false;

            if (watch.Remaining>0 || watch.Phase>=ShipCallLength)
            {
                bool active=watch.Remaining>0;
                int seconds=Mathf.CeilToInt(active ? watch.Remaining : ShipCallPeriod-watch.Phase);
                // A signed second distinguishes the two countdowns without per-frame strings.
                int key=active ? seconds : -seconds;
                if (watch.LastSecond!=key || watch.Countdown==null)
                {
                    watch.LastSecond=key;
                    watch.Countdown=active ? "H2 check ends in "+seconds+"s" : "Next radio call in "+seconds+"s";
                }
                AlphaHint(watch.Countdown,enabled:false);
                return true;
            }
            AlphaHint("Catch the H2 handoff");
            if (pressed)
            {
                watch.Remaining=ShipSealWindow;
                AlphaHold(bow);
                SpatialSound.PlayAt(Cue.TrackerActivation,bow.Pivot.position+Vector3.up*1.4f);
                ShipNotice("CallReceiver","H2 RADIO CHECK","Cut seal within 60s");
            }
            return true;
        }

        bool AllowShipAction(AlphaLevel.Mechanism action,AlphaStock stock,bool pressed,ref string need)
        {
            var watch=shipWatch;
            bool Deny(string hint) { AlphaHint(hint,enabled:false); return false; }
            switch (action.parts[0].node)
            {
                case "D9Left":
                    if (!HoldingAlphaToken(watch.Manifest)) return Deny("Get the tally clerk’s records");
                    if (!HoldingAlphaToken(watch.NumberedKey)) return Deny("Get key 09 from the cargo guard");
                    need=null;
                    AlphaHint("Unlock D9 with key 09");
                    break;
                case "H2Left":
                    if (watch.Remaining<=0) return Deny("Catch the bow crew’s radio call");
                    AlphaHint("Cut the H2 reefer seal");
                    break;
                case "BridgeLeft":
                    if (!HoldingAlphaToken(watch.Pass)) return Deny("Get the gangway guard’s pass");
                    if (!weapons.Unarmed) return Deny("Put your weapon away");
                    if (AlphaAlerted) return Deny("Wait for the alert to clear");
                    need=null;
                    AlphaHint("Show the bridge pass");
                    break;
                case "U3Left":
                    // Only the ordinary public credentials release the transit cases.
                    if (AlphaHas(ItemDefinition.StaffCard)) need=ItemDefinition.StaffCard;
                    else if (!AlphaHas(ItemDefinition.StaffKey)) return Deny("Needs a staff key or card");
                    break;
            }
            return true;
        }

        void ShipOpened(AlphaLevel.Mechanism action,AlphaStock stock)
        {
            // Only a successful physical opening checks a pass or cuts a seal.
            // Released doors keep working from either side without the original item.
            var watch=shipWatch;
            switch (action.parts[0].node)
            {
                case "D9Left" when !watch.MatchedKey:
                    watch.MatchedKey=true;
                    SpatialSound.PlayAt(ItemSounds.Resolve(watch.NumberedKey.definitionId,ItemAction.Use),action.at);
                    ShipNotice("ReserveCutters","D9 BULLION","Cut the lockbox seal");
                    break;
                case "H2Left" when !watch.CutSeal:
                    watch.CutSeal=true;
                    watch.Remaining=0;
                    ShipNotice("Goods/parcel","CHILLED PARCEL","Check the produce bin");
                    break;
                case "BridgeLeft" when !watch.ClearedBridge:
                    watch.ClearedBridge=true;
                    SpatialSound.PlayAt(ItemSounds.Resolve(watch.Pass.definitionId,ItemAction.Use),action.at);
                    ShipNotice("StaffKeycard","PASS ACCEPTED","Upper helm drawer");
                    break;
            }
        }

        void ShipTook(AlphaLevel.Mechanism action,ItemInstance item)
        {
            if (action.parts[0].node=="ProduceBin" && item.definitionId=="parcel")
                ShipNotice("Goods/parcel","CHILLED PARCEL","Take to either exit");
        }
    }
}
#endif
