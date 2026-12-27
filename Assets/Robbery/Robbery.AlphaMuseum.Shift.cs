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
            // Stubs and sealed parcels are single, non-stackable items.
            for (int i=0;i<grid.Count;i++)
                if (grid.ItemAt(i).uuid==item.uuid) return i;
            return -1;
        }

        bool LeaveMuseumToken(ItemInstance item,Vector3 at)
        {
            var source=bag;
            int index=MuseumSlot(source,item);
            if (index<0) { source=pockets; index=MuseumSlot(source,item); }
            if (index<0) return false;
            source.Discard(index);
            SpatialSound.PlayAt(Cue.PaperDocument,at);
            return true;
        }

        // This belongs to the visitor, not the player's discarded gear.
        // An unclaimed check must never trigger the lost gear prompt at exit.
        Transform PlaceMuseumStub(ItemInstance item,Vector3 floor)
        {
            var card=Instantiate(Resources.Load<GameObject>(item.AccessModel),AlphaRoot,false).transform;
            card.name=item.AccessName;
            alphaItemPaints.AddRange(Store.ApplyPaints(card));
            var meshes=card.GetComponentsInChildren<MeshRenderer>();
            var bounds=meshes[0].bounds;
            foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            card.position+=floor+Vector3.up*(bounds.extents.y+.003f)-bounds.center;
            return card;
        }

        void TickMuseumShift(float dt)
        {
            var m=museum;
            if (m.OnTour)
            {
                var guest=m.Tourist;
                int index=MuseumSlot(guest.Inventory.Grid,m.Stub);
                if (index<0 || !MuseumWorking(guest)) m.OnTour=false;
                else if ((guest.Pivot.position-m.TourStart).sqrMagnitude>1)
                {
                    // Leave the visitor's own claim check where they stood.
                    // A rear search can already have removed it from this grid.
                    m.OnTour=false;
                    if (Physics.Raycast(m.TourStart+Vector3.up*.25f,Vector3.down,out var floor,.6f,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {
                        m.Dropped=PlaceMuseumStub(m.Stub,floor.point);
                        guest.Inventory.Grid.Discard(index);
                        SpatialSound.PlayAt(Cue.PaperDocument,floor.point);
                        if ((player.transform.position-floor.point).sqrMagnitude<25) Notify("A cloakroom stub fell");
                    }
                }
            }

            if (m.Serviced) return;
            m.ClockWindow=Mathf.Max(0,m.ClockWindow-dt);
            var maker=m.Clockmaker;
            float distance=(maker.Pivot.position-maker.Spec.route[0]).sqrMagnitude;
            if (!MuseumWorking(maker))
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
            if (m.Dropped && m.Dropped.gameObject.activeSelf &&
                MuseumInAim(ray,m.Dropped.position+Vector3.up*.04f,.18f))
            {
                AlphaHint("Pick up the cloakroom stub");
                if (pressed)
                {
                    if (!bag.Receive(m.Stub)) Notify("No space in inventory");
                    else
                    {
                        PlayItem(ItemSounds.Resolve(m.Stub.definitionId,ItemAction.Collect),m.Dropped.position);
                        m.Dropped.gameObject.SetActive(false);
                        Destroy(m.Dropped.gameObject);
                        m.Dropped=null;
                        Notify("Claim the coat in the cloakroom");
                    }
                }
                return true;
            }

            if (!m.Studied && (MuseumInAim(ray,MuseumPrint,.53f) || MuseumInAim(ray,MuseumChart,.53f)))
            {
                AlphaHint("Study the compass print");
                if (pressed)
                {
                    m.Studied=true;
                    Notify("Ask the registrar for the original");
                }
                return true;
            }

            // Front-facing requests are optional. Leave the rear F/G actions,
            // incapacitated bodies and all armed interactions with AlphaPockets.
            bool nearTour=!m.OnTour && !m.Dropped && (m.Tourist.Pivot.position-ray.origin).sqrMagnitude<12;
            bool nearDesk=!m.Requested && (m.Registrar.Pivot.position-ray.origin).sqrMagnitude<12;
            if (!nearTour && !nearDesk) return false;
            var actor=AlphaTarget(ray,AlphaSearchReach);
            if (actor==null || !MuseumWorking(actor) || AlphaRear(actor,ray.origin)) return false;
            if (nearTour && actor==m.Tourist && MuseumSlot(actor.Inventory.Grid,m.Stub)>=0)
            {
                AlphaHint("Join the Belljaw tour");
                if (pressed)
                {
                    m.TourStart=actor.Pivot.position;
                    m.OnTour=true;
                    actor.Pause=0;
                    Notify("Follow the visitor");
                }
                return true;
            }
            if (!nearDesk || actor!=m.Registrar) return false;
            if (!m.Studied) AlphaHint("Find the compass print",enabled:false);
            else
            {
                AlphaHint("Request the original");
                if (pressed)
                {
                    m.Requested=true;
                    SpatialSound.PlayAt(Cue.PaperDocument,actor.Pivot.position+Vector3.up);
                    Notify("Original in the Chart Room");
                }
            }
            return true;
        }

        bool AllowMuseumShift(AlphaLevel.Mechanism action)
        {
            var m=museum;
            switch (action.parts[0].node)
            {
                case "Locker18P0":
                    if (!HoldingAlphaToken(m.Stub)) return MuseumDeny("Find the Belljaw visitor’s stub");
                    AlphaHint("Claim the coat");
                    break;
                case "Archive16P0":
                    AlphaHint("Open the shop print drawer");
                    break;
                case "Tray20P0":
                    if (!m.Studied) return MuseumDeny("Find the compass print");
                    if (!m.Requested) return MuseumDeny("Ask the registrar for the original");
                    if (!HoldingAlphaToken(m.ShopPrint)) return MuseumDeny("Get a copy from the shop");
                    AlphaHint("Swap in the shop copy");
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
