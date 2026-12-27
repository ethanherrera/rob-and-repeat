using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // The same rig, health, pocket grid, weapons and clips as the bank.
        // Only route progress and incident memory are specific to this visit.
        internal sealed class AlphaActor
        {
            internal readonly AlphaJob.Person Spec;
            internal readonly Store.Witness Rig;
            internal Transform Pivot => Rig.Pivot;
            internal Collider Body => Rig.Body;
            internal Vector3 Facing => -Pivot.forward;
            internal bool Down => Rig.Health.Incapacitated || Sheltering;
            internal bool Alert => Rig.Vision.Confirmed || Searching>0;
            internal Pockets Inventory
            {
                get => Rig.Inventory;
                set
                {
                    Rig.Inventory=value;
                    if (Spec.guard) Rig.AssignResistance(WeaponType.Pistol);
                }
            }

            internal float Pause,Searching,Fear;
            internal Vector3 Incident;
            internal bool Sheltering => Rig.Activity is Store.WitnessActivity.Sheltering or Store.WitnessActivity.Surrendered;
            internal int HoldFrame=-1;
            internal CopAim Aim;
            internal Rigidbody Anchor;
            internal AudioSource Reload;
            internal readonly float Nerve;
            readonly float[] distances;
            float along,stalled;
            bool reverse,walking;
            Footsteps steps;

            internal AlphaActor(AlphaJob.Person spec,Store.Witness rig,float roll)
            {
                Spec=spec;
                Rig=rig;
                Pause=Mathf.Lerp(rig.Profile.initialWait.x,rig.Profile.initialWait.y,roll);
                Nerve=Mathf.Lerp(.68f,.92f,roll);
                distances=new float[spec.route.Length];
                for (int i=1;i<distances.Length;i++)
                    distances[i]=distances[i-1]+Vector3.Distance(spec.route[i-1],spec.route[i]);
            }

            internal bool Sees(Vector3 point,Collider subject=null) =>
                !Down && ActorVision.CanSee(Rig.Head.position,Facing,point,Body,subject) &&
                AlphaUnobstructed(point,Rig.Head.position,subject);

            internal void Face(Vector3 point,float dt)
            {
                var delta=point-Pivot.position;
                delta.y=0;
                if (delta.sqrMagnitude>.0001f)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(-delta),280*dt);
            }

            internal void Walk(bool moving)
            {
                if (walking==moving) return;
                walking=moving;
                Rig.Actor.ShopWalk(moving);
                if (!moving) steps.ResetStride();
            }

            // Called after the Animator, including both sides of the idle blend.
            // Walk inherits Panic's raised hands. The shoes move 60 cm apart at
            // full stride, so their signed lead fades with the actual footwork.
            internal void PosePatrol()
            {
                if (Down || Fear>0 || Rig.Actor.Recovering || Rig.Actor.IsPanicked ||
                    Rig.Fighting || (Rig.HeldProp && Rig.HeldProp.gameObject.activeSelf)) return;

                var limbs=Rig.Limbs;
                var lead=Vector3.Dot(limbs[2].position-limbs[8].position,Facing);
                Rig.PoseCalmArms(Mathf.Clamp(lead/.60f,-1f,1f)*.083f);

                // Fingers run along local -Z. Let the wrist hang between the
                // forearm and vertical with the two palms facing the thighs.
                Hang(limbs[4],limbs[5],Pivot.right);
                Hang(limbs[10],limbs[11],-Pivot.right);
            }

            static void Hang(Transform elbow,Transform hand,Vector3 inward)
            {
                var up=Vector3.up+(elbow.position-hand.position).normalized;
                hand.rotation=Quaternion.LookRotation(up,inward);
            }

            // A lead can change which way a guard walks, never grant a shortcut
            // across walls, decks, a locked door or the bends in the route.
            float NearestPost(Vector3 point)
            {
                float best=float.PositiveInfinity,post=0;
                var route=Spec.route;
                for (int i=1;i<route.Length;i++)
                {
                    var edge=route[i]-route[i-1];
                    var t=Mathf.Clamp01(Vector3.Dot(point-route[i-1],edge)/Mathf.Max(.0001f,edge.sqrMagnitude));
                    var distance=(route[i-1]+edge*t-point).sqrMagnitude;
                    if (distance>=best) continue;
                    best=distance;
                    post=Mathf.Lerp(distances[i-1],distances[i],t);
                }
                return post;
            }

            internal void Patrol(float dt,float searchSpeed)
            {
                bool responding=Searching>0;
                var route=Spec.route;
                var end=distances[distances.Length-1];
                var goal=responding ? NearestPost(Incident) : reverse ? 0 : end;
                Pause=Mathf.Max(0,Pause-dt);
                if (!responding && (Time.frameCount<=HoldFrame || Pause>0 || route.Length==1))
                {
                    Walk(false);
                    if (route.Length==1)
                        Face(Pivot.position+Quaternion.Euler(0,Spec.yaw,0)*Vector3.forward,dt);
                    return;
                }
                if (Mathf.Abs(goal-along)<.005f)
                {
                    Walk(false);
                    if (responding) Face(Incident,dt);
                    else
                    {
                        reverse=!reverse;
                        Pause=Mathf.Lerp(Rig.Profile.browseWait.x,Rig.Profile.browseWait.y,Nerve);
                    }
                    return;
                }
                float step=(responding ? searchSpeed : Rig.Profile.walkSpeed)*Rig.Health.Mobility*dt;
                float next=Mathf.MoveTowards(along,goal,step);
                int i=1;
                while (i<route.Length-1 && distances[i]<next) i++;
                var point=Vector3.Lerp(route[i-1],route[i],Mathf.InverseLerp(distances[i-1],distances[i],next));
                var move=point-Pivot.position;
                Face(point,dt);
                if (Vector3.Dot(Facing,move.normalized)<.8f) { Walk(false); return; }
                // An opened drawer, a held door or the player can obstruct a
                // route that was clear when authored. Wait, then double back.
                if (Physics.CheckCapsule(point+Vector3.up*.31f,point+Vector3.up*1.5f,.28f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    Walk(false);
                    stalled+=dt;
                    if (!responding && stalled>1.15f) { reverse=!reverse; stalled=0; }
                    return;
                }
                stalled=0;
                along=next;
                Pivot.position=point;
                Walk(true);
                steps.Advance(Pivot,move,.6f);
            }
        }

        internal readonly List<AlphaActor> alphaPeople=new();
        Transform alphaRoster;
        Material[] alphaUniforms;
        ActorProfiles alphaProfiles;

        void StartAlphaPeople()
        {
            StopAlphaPeople();
            alphaProfiles=ActorProfiles.Load();
            alphaRoster=new GameObject("Local staff and visitors").transform;
            alphaRoster.SetParent(alphaWorld.transform,false);
            var random=new System.Random(alphaSeed^0x3741);
            var wardrobe=new Dictionary<Transform,string>();
            string[] guests={"CustomerWomanA","CashierActor","CustomerWomanB","CashierWoman","CustomerWomanC"};
            string[] shirts={"B94E33","3D638A","D19738","643652","417C77","B65B72"};
            int guards=0,staff=0,guest=0;
            foreach (var person in alphaJob.people)
            {
                string model=person.guard ? (guards++%2==0 ? "RoyaleAssociateB" : "RoyaleAssociateWomanB") :
                    person.staff ? (staff++%2==0 ? "RoyaleAssociateWomanA" : "RoyaleAssociateA") :
                    guests[guest++%guests.Length];
                var pivot=new GameObject(person.name).transform;
                pivot.SetParent(alphaRoster,false);
                pivot.position=person.route[0];
                var actor=Instantiate(Resources.Load<GameObject>(model),pivot,false).GetComponent<CashierReactions>();
                actor.transform.localPosition=Vector3.zero;
                var body=new GameObject("Body").AddComponent<BoxCollider>();
                body.transform.SetParent(pivot,false);
                body.transform.localPosition=Vector3.up*.97f;
                body.size=new Vector3(.65f,1.94f,.45f);
                // A standing witness must not seal a narrow coach aisle.
                body.isTrigger=true;
                pivot.rotation=Quaternion.Euler(0,person.yaw+180f,0);
                var rig=new Store.Witness(actor,pivot,body,bankGuard:person.guard);
                alphaPeople.Add(new AlphaActor(person,rig,(float)random.NextDouble()));
                wardrobe[pivot]=person.guard ? "253C55" : person.staff ? "176052" : shirts[guest%shirts.Length];
            }
            ReserveWitnessMarkers(alphaPeople.Count);
            if (store && store.Venue)
            {
                var residents=new Store.Witness[alphaPeople.Count];
                for(int i=0;i<residents.Length;i++) residents[i]=alphaPeople[i].Rig;
                store.BindResidents(residents);
            }
            string Uniform(MeshRenderer part,string swatch)
            {
                if (swatch is "Swatch_152438" or "Swatch_462436" or "Swatch_205451" or "Swatch_101C29" or "Swatch_4D2538")
                    for (var parent=part.transform;parent && parent!=alphaRoster;parent=parent.parent)
                        if (wardrobe.TryGetValue(parent,out var color)) return "Swatch_"+color;
                return swatch;
            }
            alphaUniforms=Store.ApplyPaints(alphaRoster,wardrobe:Uniform);
        }

        void StopAlphaPeople()
        {
            foreach (var person in alphaPeople) person.Rig.ReleasePaints();
            // MarkerTrack holds its last owner. Release the roster on exit.
            System.Array.Clear(markerTracks,0,markerTracks.Length);
            alphaPeople.Clear();
            if (alphaRoster)
            {
                alphaRoster.gameObject.SetActive(false);
                Destroy(alphaRoster.gameObject);
            }
            if (alphaUniforms!=null)
                foreach (var paint in alphaUniforms) if (paint) Destroy(paint);
            alphaRoster=null;
            alphaUniforms=null;
            alphaProfiles=null;
        }

        internal void AlphaHold(AlphaActor person) => person.HoldFrame=Time.frameCount+1;

        internal AlphaActor AlphaTarget(Ray aim,float range) => AlphaTarget(aim,range,out _);

        internal AlphaActor AlphaTarget(Ray aim,float range,out float distance)
        {
            AlphaActor target=null;
            if (Physics.SphereCast(aim,AlphaSightRadius,out var wall,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                range=wall.distance;
            foreach (var person in alphaPeople)
            {
                if (!person.Pivot) continue;
                if (person.Inventory?.Body)
                {
                    // Use the live ragdoll chest, never the pivot left at the fall.
                    var fallen=new Bounds(person.Inventory.Body.Center,new Vector3(.64f,.56f,.64f));
                    if (fallen.IntersectRay(aim,out var entry) && entry<range)
                    {
                        target=person;
                        range=entry;
                    }
                    if (Store.NearestPart(person.Rig.Parts,aim,ref range,out _)) target=person;
                }
                else if (person.Body.Raycast(aim,out var hit,range))
                {
                    range=hit.distance;
                    target=person;
                }
            }
            distance=range;
            return target;
        }
    }
}
