#if UNITY_EDITOR || RR_ALPHA_LEVELS
using UnityEngine;
using Mechanism=RobAndRepeat.AlphaLevel.Mechanism;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        sealed partial class HotelRoutes
        {
            internal AlphaActor Guard,Swimmer;
            internal ItemInstance GuestCard,HouseKey,SwimmerCard;
            internal DroppedItem PoolDisplay;
            internal float ClearanceTime;
            internal int LastCount;
            internal bool ToldGuest,ToldHouse,ToldCard,ToldKey;
        }

        // The card rests on the teal stripe of the lounger alongside the
        // swimmer's normal walk. Its authored collision also includes the back.
        static Vector3 HotelLoungerPoint => new(4.14f,11.271f,5.83f);

        void TickHotelBackstage(float dt)
        {
            if (hotel.ClearanceTime>0)
            {
                hotel.ClearanceTime-=dt;
                if (!hotel.Guard.OnDuty || !HoldingAlphaToken(hotel.GuestCard)) hotel.ClearanceTime=0;
            }

            // A count change is only a hint trigger. The locks always test the UUID.
            int count=bag.Count+pockets.Count;
            if (hotel.LastCount!=count)
            {
                hotel.LastCount=count;
                if (!hotel.ToldGuest && HoldingAlphaToken(hotel.GuestCard))
                {
                    hotel.ToldGuest=true;
                    if (AlphaContents(alpha.actions[HotelCase]).Item!=null)
                        Notify("Show the lobby guard the staff keycard");
                }
                if (!hotel.ToldCard && HoldingAlphaToken(hotel.PorterCard))
                {
                    hotel.ToldCard=true;
                    Notify("Penthouse lift access");
                }
                if (!hotel.ToldKey && HoldingAlphaToken(hotel.ReceptionKey))
                {
                    hotel.ToldKey=true;
                    Notify("Try the staff key in Room 101");
                }
                if (!hotel.ToldHouse && HoldingAlphaToken(hotel.HouseKey))
                {
                    hotel.ToldHouse=true;
                    Notify("Check the vanity in Room 103");
                }
            }

            var swimmer=hotel.Swimmer;
            if (!swimmer.OnDuty || Mathf.Abs(swimmer.Pivot.position.x-3.2f)>.4f ||
                Mathf.Abs(swimmer.Pivot.position.z-HotelLoungerPoint.z)>.35f) return;
            var grid=swimmer.Inventory.Grid;
            if (swimmer.Facing.z<-.5f && !hotel.PoolDisplay)
            {
                // Move the staff keycard out of the swimmer’s searchable pockets.
                for (int i=0;i<grid.Count;i++)
                    if (grid.ItemAt(i)==hotel.SwimmerCard)
                    {
                        grid.Discard(i);
                        hotel.PoolDisplay=HotelDisplay(hotel.SwimmerCard,HotelLoungerPoint);
                        break;
                    }
            }
            else if (swimmer.Facing.z>.5f && hotel.PoolDisplay && grid.Receive(hotel.SwimmerCard))
                HideHotelDisplay(ref hotel.PoolDisplay);
        }

        bool ShowHotelKeycard(Ray ray,bool pressed)
        {
            var guard=hotel.Guard;
            if (!guard.OnDuty || !HoldingAlphaToken(hotel.GuestCard) || hotel.ClearanceTime>0 ||
                AlphaContents(alpha.actions[HotelCase]).Item==null ||
                AlphaTarget(ray,AlphaSearchReach)!=guard || AlphaRear(guard,ray.origin) ||
                weapons.ThreatWeapon!=WeaponType.Fists) return false;
            AlphaHint("Show staff keycard");
            if (pressed)
            {
                AlphaHold(guard);
                guard.Face(ray.origin,1);
                guard.Pause=1.5f;
                hotel.ClearanceTime=24;
                SpatialSound.PlayAt(ItemSounds.Resolve(hotel.GuestCard.definitionId,ItemAction.Use),guard.Pivot.position+Vector3.up);
                Notify("Red suitcase cleared for pickup");
            }
            return true;
        }

        // The starter case stays available even if its owner or the guard is
        // down. Only the guard’s clearance covers the guest’s suitcase.
        bool HotelLegalTake(Mechanism action) => hotel!=null && action==alpha.actions[HotelCase] &&
            hotel.ClearanceTime>0 && HoldingAlphaToken(hotel.GuestCard) && hotel.Guard.OnDuty;

        bool HotelRoomAccess(Mechanism action,bool pressed,ref string need)
        {
            bool vanity=action==alpha.actions[HotelVanity];
            if (!HoldingAlphaToken(vanity ? hotel.HouseKey : hotel.SwimmerCard))
            {
                AlphaHint(vanity ? "Needs staff key" : "Needs staff keycard",enabled:false);
                if (pressed) Notify(vanity ? "Find the housekeeper" : "Check the swimmer’s lounger");
                return false;
            }
            need=null;
            AlphaHint(vanity ? "Unlock vanity" : action==alpha.actions[HotelHibiscus] ?
                "Swipe for Room 102" : "Unlock nightstand");
            return true;
        }

        // Use the shipped item mesh and its existing material lifetime. The
        // furniture collider owns aim so generic pickup cannot skip a handoff.
        DroppedItem HotelDisplay(ItemInstance item,Vector3 point)
        {
            var display=DroppedItem.PlaceMissionItem(player,item,AlphaRoot,point);
            // The swimmer still owns this card. Only a player drop belongs in the exit warning.
            display.ShelfStock=true;
            display.GetComponent<BoxCollider>().enabled=false;
            return display;
        }

        void HideHotelDisplay(ref DroppedItem display)
        {
            if (!display) return;
            display.gameObject.SetActive(false);
            Destroy(display.gameObject);
            display=null;
        }

        bool HotelAim(Ray ray,Vector3 point,string furniture,float radius=.3f)
        {
            var delta=point-ray.origin;
            float d=Vector3.Dot(ray.direction,delta);
            if (d<=0 || delta.sqrMagnitude>2.3f*2.3f || (delta-ray.direction*d).sqrMagnitude>radius*radius)
                return false;
            if (Physics.Raycast(ray.origin,delta,out var hit,delta.magnitude-.015f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider.name!=furniture)
                return false;
            return AlphaTarget(ray,Mathf.Min(d,AlphaSearchReach))==null;
        }

        bool HotelLounger(Ray ray,bool pressed)
        {
            if (!hotel.PoolDisplay || !HotelAim(ray,HotelLoungerPoint,"R Lagoon chaise.001",.38f)) return false;
            AlphaHint("Take staff keycard",danger:true);
            if (pressed)
            {
                if (!bag.Receive(hotel.SwimmerCard)) { Notify("No space in inventory"); return true; }
                HideHotelDisplay(ref hotel.PoolDisplay);
                SpatialSound.PlayAt(ItemSounds.Resolve(hotel.SwimmerCard.definitionId,ItemAction.Collect),HotelLoungerPoint);
                AlphaReport(player.transform.position,"Theft");
                Notify("Check the nightstand in 102");
            }
            return true;
        }
    }
}
#endif
