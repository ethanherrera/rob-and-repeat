#if UNITY_EDITOR || RR_ALPHA_LEVELS
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // The west end of the Print Gallery and the matched work above the
        // Chart Room drawers both sit a few centimetres off the wall plane.
        static readonly Vector3 MuseumPrint=new(-23.78f,1.91f,8);
        static readonly Vector3 MuseumChart=new(9.52f,2.09f,9.80f);

        static int MuseumSlot(Backpack grid,ItemInstance item)
        {
            for (int i=0;i<grid.Count;i++)
                if (grid.ItemAt(i).uuid==item.uuid) return i;
            return -1;
        }

        // A deliberate handoff precedes drawer access. Browsing the drawer or
        // closing its store grid cannot consume a parcel or duplicate a model.
        void DeliverMuseumParcel()
        {
            var m=museum;
            var source=bag;
            int index=MuseumSlot(source,m.ShopParcel);
            if (index<0) { source=pockets; index=MuseumSlot(source,m.ShopParcel); }
            if (index<0 || !m.Registrar.Inventory.Grid.Receive(source.ItemAt(index))) return;
            source.Discard(index);
            m.Delivered=true;
            SpatialSound.PlayAt(ItemSounds.Resolve(m.ShopParcel.definitionId,ItemAction.Move),
                m.Registrar.Pivot.position+Vector3.up);
            Notify("Check the Chart Room drawer");
        }

        void TickMuseumShift(float dt)
        {
            var m=museum;
            if (m.Serviced) return;
            m.ClockWindow=Mathf.Max(0,m.ClockWindow-dt);
            var maker=m.Clockmaker;
            float distance=(maker.Pivot.position-maker.Spec.route[0]).sqrMagnitude;
            if (!maker.OnDuty)
            {
                m.Winding=false;
                m.ClockWindow=0;
            }
            else if (distance<.36f)
            {
                m.Winding=true;
                m.ClockWindow=0;
            }
            else if (m.Winding && distance>1.44f)
            {
                m.Winding=false;
                m.ClockWindow=8;
                // Only the maintenance circuit rings the Eclipse bell.
                // Perception uses actual sight, independent of the audio mix.
                museumBell.Play();
            }
        }

        AudioSource museumBell;

        void StartMuseumBell()
        {
            var bell=new GameObject("Eclipse bell");
            bell.transform.SetParent(AlphaRoot,false);
            bell.transform.position=new Vector3(0,2.6f,0);
            museumBell=SpatialSound.Attach(bell,Cue.ImpactMetal);
            museumBell.pitch=.69f;
            museumBell.maxDistance=16;
        }

        static bool MuseumInAim(Ray ray,Vector3 point,float radius)
        {
            var offset=point-ray.origin;
            float along=Vector3.Dot(offset,ray.direction);
            return along>0 && offset.sqrMagnitude<=2.4f*2.4f &&
                (ray.GetPoint(along)-point).sqrMagnitude<radius*radius &&
                AlphaUnobstructed(ray.origin,point);
        }

        internal bool TryMuseumRoute(Ray ray,bool pressed)
        {
            var m=museum;
            if (m==null || !weapons.Unarmed || !weapons.HandsFree) return false;
            if (!m.Studied && (MuseumInAim(ray,MuseumPrint,.53f) || MuseumInAim(ray,MuseumChart,.53f)))
            {
                AlphaHint("Study the compass rose");
                if (pressed)
                {
                    m.Studied=true;
                    Notify("Bring the shop’s sealed parcel to the registrar");
                }
                return true;
            }

            // Front-facing requests are optional. Leave the rear F/G actions,
            // incapacitated bodies and all armed interactions with AlphaPockets.
            bool nearTour=!m.OnTour && (m.Tourist.Pivot.position-ray.origin).sqrMagnitude<12;
            bool nearDesk=!m.Delivered && (m.Registrar.Pivot.position-ray.origin).sqrMagnitude<12;
            if (!nearTour && !nearDesk) return false;
            var actor=AlphaTarget(ray,AlphaSearchReach);
            if (actor==null || !actor.OnDuty || AlphaRear(actor,ray.origin)) return false;
            if (nearTour && actor==m.Tourist && MuseumSlot(actor.Inventory.Grid,m.VisitorCard)>=0)
            {
                AlphaHint("Join the Belljaw tour");
                if (pressed)
                {
                    m.OnTour=true;
                    actor.Pause=0;
                    Notify("Follow the visiting parent");
                }
                return true;
            }
            if (!nearDesk || actor!=m.Registrar) return false;
            if (!m.Studied) AlphaHint("Find the compass rose",enabled:false);
            else if (!HoldingAlphaToken(m.ShopParcel))
                AlphaHint("Bring the sealed parcel from the shop",enabled:false);
            else
            {
                AlphaHint("Hand over the sealed parcel");
                if (pressed) DeliverMuseumParcel();
            }
            return true;
        }

        bool AllowMuseumShift(AlphaLevel.Mechanism action)
        {
            var m=museum;
            switch (action.parts[0].node)
            {
                case "Locker18P0":
                    if (!HoldingAlphaToken(m.VisitorCard))
                        return MuseumDeny("Get the staff keycard from the visiting parent");
                    AlphaHint("Unlock the cloakroom locker");
                    break;
                case "Archive16P0":
                    AlphaHint("Open the shop tray");
                    break;
                case "Tray20P0":
                    if (!m.Studied) return MuseumDeny("Find the compass rose");
                    if (!m.Delivered) return MuseumDeny("Deliver the sealed parcel to the registrar");
                    AlphaHint("Open the Chart Room drawer");
                    break;
                case "Glass9":
                    if (m.ClockWindow<=0) return MuseumDeny("Wait for the Eclipse chime");
                    AlphaHint("Open the clockmaker’s case");
                    break;
            }
            return true;
        }
    }
}
#endif
