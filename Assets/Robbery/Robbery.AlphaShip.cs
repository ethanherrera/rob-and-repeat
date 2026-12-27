#if UNITY_EDITOR || RR_ALPHA_LEVELS
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // The pier, bow and bridge are independent. Only the radio call expires.
        const float ShipCallPeriod=24, ShipCallLength=9, ShipHandoffWindow=60;

        sealed class ShipWatch
        {
            internal AlphaActor Clerk,Bow;
            internal ItemInstance ClerkCard,BondedKey,GangwayCard;
            internal bool FoundClerkCard,OpenedD9,ClearedBridge,OpenedH2;
            internal float Phase,Remaining;
            internal int LastSecond=-1;
            internal string Countdown;
        }
        ShipWatch shipWatch;

        void StartShipRoutes()
        {
            var clerk=RouteActor("Tally clerk");
            shipWatch=new ShipWatch
            {
                Clerk=clerk, Bow=RouteActor("Bow deckhand"),
                ClerkCard=AddAlphaToken(clerk,ItemDefinition.StaffCard),
                BondedKey=AddAlphaToken(RouteActor("Bonded watch"),ItemDefinition.StaffKey),
                GangwayCard=AddAlphaToken(RouteActor("Gangway watch"),ItemDefinition.StaffCard)
            };
        }

        void StopShipRoutes() => shipWatch=null;

        void ShipNotice(string icon,string title,string detail) =>
            ShowToast(Resources.Load<Texture2D>("JobUI/"+icon),title,detail,duration:3f);

        void ShipCredentialNotice(ItemInstance item) =>
            ShipNotice(item.AccessModel,item.AccessName.ToUpperInvariant(),item.AlphaOwner);

        internal void TickShipRoutes(float dt)
        {
            var watch=shipWatch;
            if (watch==null || dt<=0) return;
            if (!watch.FoundClerkCard && HoldingAlphaToken(watch.ClerkCard))
            {
                watch.FoundClerkCard=true;
                if (!HoldingAlphaToken(watch.BondedKey)) ShipCredentialNotice(watch.BondedKey);
            }
            if (watch.OpenedH2) return;
            watch.Phase=Mathf.Repeat(watch.Phase+dt,ShipCallPeriod);
            if (watch.Remaining<=0) return;
            float prior=watch.Remaining;
            watch.Remaining=Mathf.Max(0,prior-dt);
            if (watch.Remaining==0)
                ShipNotice("CallReceiver","H2 CALL ENDED","Retry at the bow");
            else if (prior>10 && watch.Remaining<=10)
                ShipNotice("ReserveCutters","H2 RADIO CHECK","10 seconds left");
        }

        internal bool TryShipRoute(Ray ray,bool pressed)
        {
            var watch=shipWatch;
            if (watch==null || !weapons.Unarmed || !weapons.HandsFree) return false;
            var clerk=watch.Clerk;
            var bow=watch.Bow;
            bool byClerk=!watch.FoundClerkCard && (ray.origin-clerk.Body.bounds.center).sqrMagnitude<9;
            bool byBow=!watch.OpenedH2 && (ray.origin-bow.Body.bounds.center).sqrMagnitude<9;
            if (!byClerk && !byBow) return false;
            var actor=AlphaTarget(ray,AlphaSearchReach);
            // Ordinary rear searches, knockouts, threats and body searches take priority.
            if (actor==null || !actor.OnDuty ||
                AlphaRear(actor,ray.origin)) return false;
            if (byClerk && actor==clerk)
            {
                AlphaHint("Ask about D9");
                if (pressed) ShipCredentialNotice(watch.ClerkCard);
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
                watch.Remaining=ShipHandoffWindow;
                AlphaHold(bow);
                SpatialSound.PlayAt(Cue.TrackerActivation,bow.Pivot.position+Vector3.up*1.4f);
                ShipNotice("CallReceiver","H2 RADIO CHECK","Open H2 within 60s");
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
                    if (!HoldingAlphaToken(watch.ClerkCard)) return Deny("Get the tally clerk’s staff keycard");
                    if (!HoldingAlphaToken(watch.BondedKey)) return Deny("Get the bonded watch’s staff key");
                    need=null;
                    AlphaHint("Unlock D9");
                    break;
                case "H2Left":
                    if (watch.Remaining<=0) return Deny("Catch the bow crew’s radio call");
                    AlphaHint("Use reserve cutters on H2");
                    break;
                case "BridgeLeft":
                    if (!HoldingAlphaToken(watch.GangwayCard)) return Deny("Get the gangway watch’s staff keycard");
                    if (!weapons.Unarmed) return Deny("Put your weapon away");
                    if (AlphaAlerted) return Deny("Wait for the alert to clear");
                    need=null;
                    AlphaHint("Show staff keycard");
                    break;
                case "U3Left":
                    // Only the ordinary public credentials release the transit cases.
                    if (AlphaHas(ItemDefinition.StaffCard)) need=ItemDefinition.StaffCard;
                    else if (!AlphaHas(ItemDefinition.StaffKey)) return Deny("Needs a staff key or staff keycard");
                    break;
            }
            return true;
        }

        void ShipOpened(AlphaLevel.Mechanism action,AlphaStock stock)
        {
            // Commit access only when the door has cleared its physical sweep.
            // Released doors keep working from either side without the original item.
            var watch=shipWatch;
            switch (action.parts[0].node)
            {
                case "D9Left" when !watch.OpenedD9:
                    watch.OpenedD9=true;
                    SpatialSound.PlayAt(ItemSounds.Resolve(watch.BondedKey.definitionId,ItemAction.Use),action.at);
                    ShipNotice("ReserveCutters","D9 LOCKBOX","Use reserve cutters");
                    break;
                case "H2Left" when !watch.OpenedH2:
                    watch.OpenedH2=true;
                    watch.Remaining=0;
                    ShipNotice("Goods/parcel","SEALED PARCEL","In the produce crate");
                    break;
                case "BridgeLeft" when !watch.ClearedBridge:
                    watch.ClearedBridge=true;
                    SpatialSound.PlayAt(ItemSounds.Resolve(watch.GangwayCard.definitionId,ItemAction.Use),action.at);
                    ShipNotice("Royale","ROYALE WATCH","Upper helm drawer");
                    break;
            }
        }

        void ShipTook(AlphaLevel.Mechanism action,ItemInstance item)
        {
            if (action.parts[0].node=="ProduceBin" && item.definitionId=="parcel")
                ShipNotice("Goods/parcel","SEALED PARCEL","Take to either exit");
        }
    }
}
#endif
