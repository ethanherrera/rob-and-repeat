#if UNITY_EDITOR || RR_ALPHA_LEVELS
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // One visit, one set of real locks. A stamp records a card already
        // presented at the staff entrance, never a second copy of the card.
        sealed class MuseumShift
        {
            internal AlphaActor Porter,Guard,Tourist,Registrar,Clockmaker;
            internal ItemInstance TicketCard,CaseKey,CafeKey,VisitorCard,ShopParcel;
            internal bool Scanned,Loading;
            internal float Changeover;
            internal bool OnTour,Studied,Delivered,Winding,Serviced;
            internal float ClockWindow;
        }

        MuseumShift museum;

        void StartMuseumRoutes()
        {
            var tourist=RouteActor("Visiting parent");
            var shop=System.Array.Find(alpha.actions,a=>a.parts[0].node=="Archive16P0");
            museum=new MuseumShift
            {
                Porter=RouteActor("Freight porter"), Guard=RouteActor("Shop guard"),
                Tourist=tourist, Registrar=RouteActor("Registrar"), Clockmaker=RouteActor("Clockmaker"),
                TicketCard=AlphaToken(RouteActor("Ticket clerk"),ItemDefinition.StaffCard),
                CafeKey=AlphaToken(RouteActor("Café attendant"),ItemDefinition.StaffKey),
                CaseKey=AddAlphaToken(RouteActor("Conservator"),ItemDefinition.StaffKey),
                VisitorCard=AddAlphaToken(tourist,ItemDefinition.StaffCard),
                ShopParcel=AlphaContents(shop).Item
            };
            StartMuseumBell();
        }

        void StopMuseumRoutes()
        {
            if (museumBell) museumBell.Stop();
            museumBell=null;
            museum=null;
        }

        internal void TickMuseumRoutes(float dt)
        {
            if (museum==null || dt<=0) return;
            var m=museum;
            // The loading end of the porter's walk starts each handoff.
            // Staying put or obstructing the porter cannot refresh it.
            m.Changeover=Mathf.Max(0,m.Changeover-dt);
            float dock=(m.Porter.Pivot.position-m.Porter.Spec.route[0]).sqrMagnitude;
            if (dock>4) m.Loading=false;
            if (!m.Porter.OnDuty) m.Changeover=0;
            else if (!m.Loading && dock<.49f)
            {
                m.Loading=true;
                m.Changeover=9;
            }
            TickMuseumShift(dt);
        }

        bool MuseumDeny(string text)
        {
            AlphaHint(text,enabled:false);
            return false;
        }

        bool AllowMuseumAction(AlphaLevel.Mechanism action,AlphaStock stock,bool pressed,ref string need)
        {
            var m=museum;
            switch (action.parts[0].node)
            {
                case "Portal15L":
                    // This entrance accepts both public credentials.
                    if (HoldingAlphaToken(m.TicketCard)) need=ItemDefinition.StaffCard;
                    else if (!AlphaHas(need)) return MuseumDeny("Needs a staff keycard or staff key");
                    break;
                case "TravelDoor":
                    if (!m.Scanned && !HoldingAlphaToken(m.TicketCard))
                        return MuseumDeny("Get the staff keycard from the ticket clerk");
                    if (!HoldingAlphaToken(m.CaseKey))
                        return MuseumDeny("Get the staff key from the conservator");
                    need=null;
                    AlphaHint("Unlock the travel case");
                    break;
                case "Portal20L":
                    if (m.Changeover>0)
                    {
                        need=null;
                        AlphaHint("Enter during changeover");
                    }
                    else if (!AlphaHas(need)) return MuseumDeny("Wait for the freight porter");
                    break;
                case "Crate39":
                    if (m.Changeover<=0) return MuseumDeny("Wait for the porter at loading");
                    AlphaHint("Cut the crate seal");
                    break;
                case "Tray15P0":
                    if (!HoldingAlphaToken(m.CafeKey)) return MuseumDeny("Get the staff key from the café attendant");
                    // Watch the working side above the counter. Its opaque
                    // drawer front should not conceal a hand reaching over it.
                    if (m.Guard.Sees(action.at+Vector3.up*.52f,player))
                        return MuseumDeny("Wait for the shop guard to turn");
                    AlphaHint("Unlock the shop till");
                    break;
                default:
                    return AllowMuseumShift(action);
            }
            return true;
        }

        void MuseumOpened(AlphaLevel.Mechanism action,AlphaStock stock)
        {
            // Called only after the moving parts cleared the player's body.
            var m=museum;
            switch (action.parts[0].node)
            {
                case "Portal11L": case "Portal12L": case "Portal13L": case "Portal15L":
                    m.Scanned|=HoldingAlphaToken(m.TicketCard);
                    break;
                case "TravelDoor":
                    SpatialSound.PlayAt(ItemSounds.Resolve(ItemDefinition.StaffKey,ItemAction.Use),action.at);
                    break;
                case "Locker18P0":
                    SpatialSound.PlayAt(ItemSounds.Resolve(ItemDefinition.StaffCard,ItemAction.Use),action.at);
                    break;
                case "Glass9":
                    m.Serviced=true;
                    break;
            }
        }

        void MuseumTook(AlphaLevel.Mechanism action,ItemInstance item)
        {
            if (item==museum.ShopParcel && !museum.Delivered && HoldingAlphaToken(item))
                Notify(museum.Studied ? "Bring the sealed parcel to the registrar" : "Find the compass in the Print Gallery");
        }
    }
}
#endif
