using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed class RoyaleLayout : EightTwelveLayout
    {
        internal static bool Contains(Vector3 p) => Inside(p+Vector3.right);
        public override bool InOffice(Vector3 p) => base.InOffice(p+Vector3.right);
        public override Vector3 DoorApproach(Vector3 from) => new(6.1f,0,InOffice(from)?7.95f:6.55f);
        public override bool Entering(Vector3 from,Vector3 target) => !Contains(from) && Contains(target);
        public override bool CoverExit(Vector3 known,bool holding) => Contains(known) && known.z>=(holding ? -3.35f : -2f);
        public override Vector3 PatrolPoint(int step,float side) => (step%7) switch
        {
            0 => new(side*3.7f,0,-3.4f),
            1 => new(side*3.7f,0,1.5f),
            2 => new(side<0?-1.32f:6.07f,0,4.3f),
            3 => new(side*1.25f,0,-1.7f),
            _ => base.PatrolPoint(step,side)
        };
        public override Vector3 SearchPoint(Vector3 origin,int step,float side,bool unlocked)
        {
            if (step==0) return origin;
            if (!Contains(origin)) return PatrolPoint(step==1 ? 4 : 5,side);
            if (origin.z>5 && step==1) return unlocked && !InOffice(origin) ? new(6.1f,0,8.4f) : new(3.8f,0,6.2f);
            return PatrolPoint(step==1?1:3,side);
        }
    }

    public sealed partial class Store
    {
        internal bool Royale { get; private set; }
        sealed class DoorLeaf
        {
            internal BoxCollider Box;
            internal LockPuzzle Puzzle;
            internal Vector3 Center;
            internal float Angle;
            internal bool Open,StaffOpened;
            internal AudioSource Sound;
        }
        readonly List<DoorLeaf> doors=new();
        LockPuzzle focusedDoorLock;

        BoxCollider Leaf(Transform room,string id,float x,float z,float width,float side=1)
        {
            var pivot=new GameObject(id+" hinge").transform;
            pivot.SetParent(root,false);
            pivot.position=new Vector3(x-side*width/2,0,z);
            room.Find(id).SetParent(pivot,true);
            var box=Block(id,x,1.12f,z,width-.018f,2.24f,.1f);
            box.transform.SetParent(pivot,true);
            return box;
        }

        void AddLeaf(Transform room,string id,float x,float z,float width,LockPuzzle puzzle,float side=1)
        {
            var box=Leaf(room,id,x,z,width,side);
            doors.Add(new DoorLeaf { Box=box, Center=new Vector3(x,0,z), Angle=-90*side, Puzzle=puzzle,
                Sound=SpatialSound.Attach(box.gameObject,Cue.OfficeDoorOpen) });
        }

        // Officers may reopen an unlocked passage. They cannot solve a lock for the player.
        Vector3 PassageRoute(Vector3 from,Vector3 target)
        {
            DoorLeaf nearest=null;
            float best=float.PositiveInfinity;
            foreach (var leaf in doors)
            {
                if (leaf.Puzzle!=null && !leaf.Puzzle.Solved) continue;
                var p=leaf.Center;
                if ((from.z-p.z)*(target.z-p.z)>=0) continue;
                if (leaf.Puzzle==null && Mathf.Abs((from.z>p.z ? from : target).x-p.x)>1.9f) continue;
                if (leaf.Open) return target;
                float distance=Vector3.Distance(from,p)+Vector3.Distance(p,target);
                if (distance>=best) continue;
                nearest=leaf;
                best=distance;
            }
            if (nearest==null) return target;
            var approach=nearest.Center+Vector3.forward*Mathf.Sign(from.z-nearest.Center.z)*.75f;
            if ((from-approach).sqrMagnitude<1 && map.Clear(from,approach))
                SetDoor(ref nearest.Open,true,nearest.Sound);
            return approach;
        }

        internal sealed class Tray
        {
            internal sealed class Piece
            {
                internal Transform model;
                internal ItemInstance item;
                internal Vector3 center;
            }
            internal readonly List<Piece> Pieces=new();
            internal AudioSource Loop;
            int selected;
            internal Piece Current => Pieces.Count==0 ? null : Pieces[selected];
            internal int Capacity;
            Pockets display;
            internal Pockets Open(Store site,RaidFacts facts)
            {
                if(display!=null)return display;
                display=new Pockets("ROYALE","DISPLAY CASE");
                display.Grid.DisplaySlots=Capacity;
                for(int i=0;i<Pieces.Count;i++)
                {
                    var item=Pieces[i].item;
                    display.Grid.Import(new RectInt(i%3,i/3,1,1),item);
                    facts?.Register(item,site,RaidFacts.Source.Case);
                }
                display.Grid.Removed=item=>{
                    int i=Pieces.FindIndex(p=>p.item==item);
                    if(i<0)return;
                    Pieces[i].model.gameObject.SetActive(false);
                    Pieces.RemoveAt(i);
                    selected=0;
                };
                return display;
            }
            internal int Amount => Current?.item.Worth??0;
            internal string Next => Current?.item.definitionId;
            internal void Aim(Ray ray)
            {
                float best=float.PositiveInfinity;
                for (int i=0;i<Pieces.Count;i++)
                {
                    Vector3 delta=Pieces[i].model.TransformPoint(Pieces[i].center)-ray.origin;
                    float distance=Vector3.Cross(delta,ray.direction).sqrMagnitude;
                    if (distance>=best) continue;
                    best=distance;
                    selected=i;
                }
            }

            internal bool Take(Backpack bag)
            {
                var piece=Current;
                if (piece==null || !bag.Receive(piece.item)) return false;
                piece.model.gameObject.SetActive(false);
                Pieces.RemoveAt(selected);
                selected=0;
                return true;
            }
        }

        // The exported Loot meshes have a common case pivot. Their bounds locate
        // the velvet pads even when the case has been turned in the district.
        static Tray.Piece PlaceJewel(Transform anchor,Jewelry.Definition definition,bool featured,bool raised)
        {
            var pad=anchor.GetComponent<Renderer>().bounds;
            anchor.gameObject.SetActive(false);
            var model=Instantiate(definition.Model,anchor.parent,false).transform;
            model.name="Display "+definition.id;
            var mesh=model.GetComponentInChildren<Renderer>();
            var bounds=mesh.bounds;
            float width=featured ? .30f : raised ? .18f : .16f;
            float scale=Mathf.Min(featured ? 2f : raised ? 1.4f : .88f,
                width/Mathf.Max(bounds.size.x,bounds.size.z));
            model.localScale*=scale;
            bounds=mesh.bounds;
            model.position+=new Vector3(pad.center.x-bounds.center.x,pad.min.y-bounds.min.y,pad.center.z-bounds.center.z);
            return new Tray.Piece { item=ItemInstance.Create(definition.id),model=model,
                center=model.InverseTransformPoint(mesh.bounds.center) };
        }
        internal int JewelrySeed { get; private set; }
        readonly Dictionary<Collider,Tray> trays=new();
        readonly Dictionary<Collider,(Renderer surface,System.Action<Vector3,bool> opened)> panes=new();

        internal IEnumerable<Collider> DisplayPanes => panes.Keys;
        internal const string SmashPrompt="Smash glass";
        internal void RegisterDisplay(BoxCollider glass,Renderer surface,System.Action<Vector3,bool> opened=null)
        {
            panes.Add(glass,(surface,opened));
            GlassPane.Attach(this,glass,surface,true);
        }
        internal Tray TargetTray { get; private set; }

        void BuildShowroom(Transform showroom)
        {
            var pair=LockPuzzle.Roll();
            AddLeaf(showroom,"PRIVATELeaf",-1.82f,5.2f,1,pair);
            AddLeaf(showroom,"PRIVATELeafB",-.82f,5.2f,1,pair,-1);
            AddLeaf(showroom,"STAFFLeaf",6.07f,5.2f,1.08f,LockPuzzle.Roll());
            JewelrySeed=System.Guid.NewGuid().GetHashCode();
            var random=new System.Random(JewelrySeed);
            var guaranteed=Budget.RingSlot(random);
            var ids=new HashSet<string>();
            if (Budget.cases.Length!=sales.fixtures.Length) throw new System.InvalidOperationException("Missing case budget");
            foreach (var fixture in sales.fixtures)
            {
                var pos=salesOrigin+new Vector3(fixture.x,fixture.y,fixture.z);
                var display=Instantiate(Resources.Load<GameObject>("Case"+fixture.asset),pos,
                    Quaternion.Euler(0,fixture.yaw,0),root).transform;
                display.name=fixture.stackId;
                if (!ids.Add(fixture.stackId)) throw new System.InvalidOperationException("Duplicate fixture");
                var slots=Budget.Case(fixture.stackId).slots;
                var anchors=new Transform[slots.Length];
                var tray=new Tray { Loop=SpatialSound.Attach(display.gameObject,Cue.JewelryLoot) };
                foreach (Transform part in display)
                {
                    if (part.name.StartsWith("Glass"))
                    {
                        var glass=part.gameObject.AddComponent<BoxCollider>();
                        // Cover the brass seams too. An intact case must have no usable sightline.
                        glass.size*=1.06f;
                        RegisterDisplay(glass,part.GetComponent<Renderer>());
                    }
                    if (!part.name.StartsWith("Loot")) continue;
                    int index=part.name[4]-'0';
                    if (index<0 || index>=slots.Length || anchors[index]) throw new System.InvalidOperationException(part.name);
                    anchors[index]=part;
                }
                for (int i=0;i<slots.Length;i++)
                {
                    if (!anchors[i]) throw new System.InvalidOperationException("Missing pad "+fixture.stackId);
                    var definition=guaranteed==(fixture.stackId,i) ? Jewelry.Get(Barter.Ring) : Jewelry.Pool(slots[i]).Roll(random);
                    var piece=PlaceJewel(anchors[i],definition,fixture.asset=="Pedestal",i==4);
                    tray.Capacity=slots.Length;
                    tray.Pieces.Add(piece);
                    Budget.jewelryTotal+=piece.item.Worth;
                }
                var normal=fixture.asset=="Island" ? (fixture.x<0 ? Vector3.right : Vector3.left) : Vector3.back;
                MountSensor(display,normal);
                var (w,d,y,h)=fixture.asset switch {
                    "Island" => (.56f,1.68f,.957f,.205f),
                    "Counter" => (1.08f,.46f,.967f,.205f),
                    _ => (.36f,.36f,1.14f,.22f)
                };
                var target=Block(fixture.stackId+" jewelry",pos.x,pos.y+y,pos.z,w,h,d);
                target.isTrigger=true;
                trays.Add(target,tray);
            }
        }

        OfficeTarget ShowroomTarget(Collider hit,bool pressed,Backpack pack,Ray ray,bool fromLockpick)
        {
            if (trays.TryGetValue(hit,out var tray))
            {
                tray.Aim(ray);
                TargetTray=tray;
                return OfficeTarget.Jewelry;
            }
            foreach (var leaf in doors)
            {
                if (hit!=leaf.Box) continue;
                StaffPassage=leaf.Puzzle!=null;
                if (NeedsDoorKey(leaf.Box,leaf.Open,leaf.Puzzle,ray,pressed,pack))
                {
                    focusedDoorLock=leaf.Puzzle;
                    return OfficeTarget.PickDoor;
                }
                if (pressed)
                {
                    if (!fromLockpick) EmitSound(SoundEvent.Door,hit.bounds.center);
                    SetDoor(ref leaf.Open,!leaf.Open,leaf.Sound);
                    if (leaf.Open && leaf.Puzzle!=null) WitnessEvent(hit.bounds.center);
                }
                return leaf.Open ? OfficeTarget.CloseDoor : OfficeTarget.OpenDoor;
            }
            return OfficeTarget.None;
        }

        Mesh shard;
        internal bool BreakGlass(RaycastHit hit,Vector3 direction)
        {
            if (!panes.Remove(hit.collider,out var pane)) return false;
            // The first live contact reports the circuit. Each broken pane
            // still makes noise and exposes its own contents.
            bool contact=!glassDisabled && !glassReported;
            if (contact) glassReported=true;
            if (pane.opened!=null) pane.opened(hit.point,contact);
            else if (contact) SoundAlarm(hit.point);
            hit.collider.enabled=false;
            pane.surface.gameObject.SetActive(false);
            ScatterGlass(pane.surface,hit.point,direction);
            return true;
        }

        void ScatterGlass(Renderer surface,Vector3 point,Vector3 direction)
        {
            var bounds=surface.bounds;
            var material=surface.sharedMaterial;
            surface.enabled=false;
            SpatialSound.PlayAt(Cue.ImpactGlass,point);
            EmitSound(SoundEvent.Glass,point);
            WitnessEvent(point);
            if (!shard)
            {
                shard=new Mesh { name="Glass fragment", vertices=new Vector3[] {
                    new(-.5f,0,0), new(.5f,0,0), new(.18f,1,0), new(0,.4f,.09f) },
                    triangles=new[]{0,2,1,0,1,3,1,2,3,2,0,3} };
                shard.RecalculateNormals();
            }
            for (int i=0;i<12;i++)
            {
                var piece=new GameObject("Glass fragment") { layer=2 };
                piece.transform.SetParent(root,false);
                piece.transform.position=bounds.center+Vector3.Scale(bounds.extents,Random.insideUnitSphere);
                piece.transform.rotation=Random.rotation;
                piece.transform.localScale=new Vector3(Random.Range(.04f,.12f),Random.Range(.05f,.16f),.09f);
                piece.AddComponent<MeshFilter>().sharedMesh=shard;
                piece.AddComponent<MeshRenderer>().sharedMaterial=material;
                var shape=piece.AddComponent<MeshCollider>();
                shape.convex=true;
                var body=piece.AddComponent<Rigidbody>();
                body.mass=.015f;
                body.linearVelocity=direction.normalized+Random.insideUnitSphere*2;
                body.angularVelocity=Random.insideUnitSphere*7;
                Destroy(piece,5);
            }

        }
    }
}
