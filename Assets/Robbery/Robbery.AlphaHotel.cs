#if UNITY_EDITOR || RR_ALPHA_LEVELS
using UnityEngine;
using Mechanism=RobAndRepeat.AlphaLevel.Mechanism;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Indices are the hotel Job.json fixture IDs. Keep all transient state on
        // this visit, including references to the actual inventory objects.
        const int HotelPalm=2, HotelHibiscus=3, HotelPenthouse=8, HotelSalon=10,
            HotelDressing=11, HotelSafe=19, HotelTrunk=22, HotelNightstand=29,
            HotelDesk=36, HotelCase=37, HotelTill=38, HotelVanity=45;

        sealed partial class HotelRoutes
        {
            internal AlphaActor Attendant;
            internal ItemInstance PorterCard,ReceptionKey;
            internal bool StaffDoor,StaffSafe,Inspected;
            internal float SafeTime;
        }

        HotelRoutes hotel;
        void StartHotelRoutes()
        {
            if (alphaJob?.id!="hotel") return;
            hotel=new HotelRoutes {
                PorterCard=AlphaToken(RouteActor("Porter"),ItemDefinition.StaffCard),
                ReceptionKey=AlphaToken(RouteActor("Receptionist"),ItemDefinition.StaffKey),
                Attendant=RouteActor("Suite attendant"),
                Guard=RouteActor("Lobby guard"),
                Swimmer=RouteActor("Swimmer"),
                GuestCard=AddAlphaToken(RouteActor("Arriving guest"),ItemDefinition.StaffCard),
                HouseKey=AddAlphaToken(RouteActor("Housekeeper"),ItemDefinition.StaffKey)
            };
            StartHotelSecondShift();
            hotel.SwimmerCard=AddAlphaToken(hotel.Swimmer,ItemDefinition.StaffCard);
        }

        void StopHotelRoutes() => hotel=null;

        void TickHotelRoutes(float dt)
        {
            if (hotel==null || dt<=0) return;
            TickHotelSuite(dt);
            TickHotelBackstage(dt);
            TickHotelSecondShift(dt);
        }

        // The normal actor patrol goes pantry > safe > desk and back. It retains
        // its own collision, rear search, fear, walking speed and turnarounds.
        // Staff operation never sets Released. The player still needs a real
        // key and trips the alarm if they open the safe themselves.
        void TickHotelSuite(float dt)
        {
            var actor=hotel.Attendant;
            var door=alpha.actions[HotelDressing];
            var safe=alpha.actions[HotelSafe];
            var contents=AlphaContents(safe);
            var p=actor.Pivot.position;
            bool working=actor.OnDuty;
            bool atDoor=Mathf.Abs(p.x-5.99f)<1.28f && Mathf.Abs(p.z-4.27f)<.45f;
            bool inPantry=p.x>6.8f && p.z>4.85f;
            bool atSafe=(p-new Vector3(1.76f,7.23f,2.38f)).sqrMagnitude<.18f;

            if (atDoor && working && !door.Open && !door.Moving && door.Toggle(player))
            {
                hotel.StaffDoor=true;
                actor.Pause=.55f;
            }
            if (inPantry)
            {
                hotel.Inspected=false;
                if (hotel.StaffDoor && !door.Moving && (!door.Open || door.Toggle(player)))
                    hotel.StaffDoor=false;
            }

            if (hotel.StaffSafe)
            {
                hotel.SafeTime+=dt;
                // The attendant normally closes on returning from the desk.
                // End the window even if the patrol was interrupted or turned back.
                bool done=!working || hotel.SafeTime>=14f || atSafe && hotel.SafeTime>3f || inPantry;
                if (!safe.Open || contents.Released)
                    hotel.StaffSafe=false;
                else if (done && !safe.Moving && safe.Toggle(player))
                {
                    hotel.StaffSafe=false;
                    if (contents.Item!=null) alphaClosing.Add(safe);
                }
            }
            if (!working || !atSafe || hotel.Inspected || contents.Released ||
                contents.Item==null || safe.Open || safe.Moving || !safe.Toggle(player)) return;
            hotel.Inspected=hotel.StaffSafe=true;
            hotel.SafeTime=0;
            actor.Pause=.85f;
            actor.Face(safe.at,1);
            ShowAlphaItem(safe,contents);
        }

        bool AllowHotelAction(Mechanism action,AlphaStock stock,bool pressed,ref string need)
        {
            if (hotel==null) return true;
            var a=alpha.actions;
            if (action==a[HotelDressing] && player.transform.position.x<5.87f)
            {
                // A visitor who followed the attendant must be able to get out.
                need=null;
                return true;
            }
            if (action==a[HotelVanity] || action==a[HotelNightstand] ||
                action==a[HotelHibiscus] && HoldingAlphaToken(hotel.SwimmerCard))
                return HotelRoomAccess(action,pressed,ref need);
            if (action==a[HotelCase] && HotelLegalTake(action)) AlphaHint("Open suitcase");
            if (need==ItemDefinition.StaffCard && !HoldingAlphaToken(hotel.PorterCard))
            {
                AlphaHint(action==a[HotelDressing] ? "Wait for the attendant" : "Needs staff keycard",enabled:false);
                if (pressed) Notify("The porter has the staff keycard");
                return false;
            }
            if (need==ItemDefinition.StaffKey && !HoldingAlphaToken(hotel.ReceptionKey))
            {
                AlphaHint(action==a[HotelSafe] ? "Staff key or wait for staff" : "Needs staff key",enabled:false);
                if (pressed) Notify("The receptionist has the staff key");
                return false;
            }
            return true;
        }

        bool TryHotelRoute(Ray ray,bool pressed)
        {
            if (hotel==null) return false;
            var p=player.transform.position;
            if (p.z>12.8f && Mathf.Abs(p.x+4.5f)<2.95f &&
                alpha.Focus(p,transform) is { Travel:true, label:"Lift to Penthouse" } link)
            {
                if (!HoldingAlphaToken(hotel.PorterCard))
                {
                    AlphaHint("Needs staff keycard",enabled:false);
                    if (pressed) Notify("Find the porter or use the stairs");
                    return true;
                }
                AlphaHint("Swipe for penthouse");
                if (pressed)
                {
                    SpatialSound.PlayAt(ItemSounds.Resolve(ItemDefinition.StaffCard,ItemAction.Use),link.at);
                    PlaceVisitor(link.to,link.yaw);
                }
                return true;
            }
            if (!hasFocus || !weapons.HandsFree || weapons.Bashing) return false;
            if (p.y<2 && (p-hotel.Guard.Pivot.position).sqrMagnitude<6 && ShowHotelKeycard(ray,pressed))
                return true;
            return HotelLounger(ray,pressed) || HotelSecondShift(ray,pressed);
        }

        void HotelOpened(Mechanism action,AlphaStock stock)
        {
            if (hotel==null) return;
            var a=alpha.actions;
            if (action==a[HotelPenthouse]) Notify("Check the writing desk");
            if (action==a[HotelPalm]) Notify("Check the trunk");
            if (action==a[HotelDressing]) hotel.StaffDoor=false;
            if (action==a[HotelVanity] || action==a[HotelNightstand] ||
                action==a[HotelHibiscus] && HoldingAlphaToken(hotel.SwimmerCard))
                SpatialSound.PlayAt(action==a[HotelVanity] ? Cue.LockpickSuccess : Cue.KeycardAccess,action.at);
        }

        void HotelTook(Mechanism action,ItemInstance item)
        {
            if (hotel==null) return;
            if (action==alpha.actions[HotelCase]) hotel.ClearanceTime=0;
            if (action==alpha.actions[HotelSafe] && hotel.StaffSafe) Notify(item.UnitName+" taken");
        }
    }
}
#endif
