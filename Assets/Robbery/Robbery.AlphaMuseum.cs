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
            internal ItemInstance TicketCard,CaseKey,CafeKey,Stub,ShopPrint;
            internal bool Scanned,Loading;
            internal float Changeover;
            internal bool OnTour,Studied,Requested,Winding,Serviced;
            internal Vector3 TourStart;
            internal Transform Dropped;
            internal float ClockWindow;
        }

        MuseumShift museum;

        void StartMuseumRoutes()
        {
            AlphaActor Person(string name) => alphaPeople.Find(a=>a.Spec.name==name);
            var tourist=Person("Visiting parent");
            var shop=System.Array.Find(alpha.actions,a=>a.parts[0].node=="Archive16P0");
            museum=new MuseumShift
            {
                Porter=Person("Freight porter"), Guard=Person("Shop guard"),
                Tourist=tourist, Registrar=Person("Registrar"), Clockmaker=Person("Clockmaker"),
                TicketCard=AlphaToken(Person("Ticket clerk"),ItemDefinition.StaffCard),
                CafeKey=AlphaToken(Person("Café attendant"),ItemDefinition.StaffKey),
                CaseKey=AddAlphaToken(Person("Conservator"),ItemDefinition.StaffKey,"Conservator key"),
                Stub=AddAlphaToken(tourist,ItemDefinition.StaffCard,"Cloakroom stub"),
                ShopPrint=AlphaContents(shop).Item
            };
            StartMuseumBell();
        }

        void StopMuseumRoutes()
        {
            // Any unclaimed stub is a child of the outgoing level.
            if (museumBell) museumBell.Stop();
            museumBell=null;
            museum=null;
        }

        static bool MuseumWorking(AlphaActor actor) =>
            !actor.Down && !actor.Alert && actor.Fear<=0 && !actor.Rig.Actor.Recovering;

        internal void TickMuseumRoutes(float dt)
        {
            if (museum==null || dt<=0) return;
            var m=museum;
            // The loading end of the porter's walk starts each handoff.
            // Staying put or obstructing the porter cannot refresh it.
            m.Changeover=Mathf.Max(0,m.Changeover-dt);
            float dock=(m.Porter.Pivot.position-m.Porter.Spec.route[0]).sqrMagnitude;
            if (dock>4) m.Loading=false;
            if (!MuseumWorking(m.Porter)) m.Changeover=0;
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
                    // Collections also accepts the clerk's card. The ordinary
                    // café key still works here and at the west staff door.
                    if (HoldingAlphaToken(m.TicketCard)) need=ItemDefinition.StaffCard;
                    else if (!AlphaHas(need)) return MuseumDeny("Get the ticket card or café key");
                    break;
                case "TravelDoor":
                    if (!m.Scanned && !HoldingAlphaToken(m.TicketCard))
                        return MuseumDeny("Get the ticket clerk’s card");
                    if (!HoldingAlphaToken(m.CaseKey))
                        return MuseumDeny("Get the conservator’s key");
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
                    AlphaHint("Cut the Moth crate seal");
                    break;
                case "Tray15P0":
                    if (!HoldingAlphaToken(m.CafeKey)) return MuseumDeny("Get the café attendant’s key");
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
                    LeaveMuseumToken(m.Stub,action.at);
                    break;
                case "Tray20P0":
                    if (LeaveMuseumToken(m.ShopPrint,action.at)) Notify("Shop copy left in the drawer");
                    break;
                case "Glass9":
                    m.Serviced=true;
                    break;
            }
        }

        void MuseumTook(AlphaLevel.Mechanism action,ItemInstance item)
        {
            switch (action.parts[0].node)
            {
                case "Crate39": Notify("Moth emerald"); break;
                case "Locker18P0": Notify("Bangle from the coat"); break;
                case "Archive16P0": Notify("Compass copy for the Chart Room"); break;
                case "Tray20P0":
                    // Leave the actual shop parcel on the moving tray after the
                    // original changes hands. It has no second pickup path.
                    var stock=AlphaContents(action);
                    if (museum.Requested && !stock.Packing)
                    {
                        var copy=new AlphaStock(stock.Gate,museum.ShopPrint);
                        ShowAlphaItem(action,copy);
                        stock.Packing=copy.Model;
                    }
                    Notify("Original compass print");
                    break;
                case "Glass9": Notify("Gold movement"); break;
            }
        }
    }
}
#endif
