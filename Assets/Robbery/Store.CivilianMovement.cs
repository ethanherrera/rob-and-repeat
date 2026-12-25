using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal sealed partial class Witness
        {
            Vector3 refuge;
            bool relocating,planned,escaping,backing;
            float retryExit;
            float poseTime;
            // The clip owns the feet and body. Layer short head and arm cues after evaluation.
            void ExpressFear()
            {
                if (PerformingOrder || Restrained || replayingGasp || Refusing) return;
                if (Activity==WitnessActivity.Surrendered)
                {
                    float check=Mathf.Clamp01((complianceAge-1.5f)*.6f)*(1-pressure);
                    Head.rotation=Quaternion.AngleAxis(check*32*Mathf.Sin(poseTime*2),Vector3.up)*
                        Quaternion.AngleAxis(-12*check,Pivot.right)*Head.rotation;
                    return;
                }
                float pulse=poseTime*2.6f+temperament*6;
                float peek=Mathf.SmoothStep(0,1,Mathf.Max(0,Mathf.Sin(pulse*.75f)));
                float flinch=Mathf.Sin(Mathf.Clamp01(Mind.Flinch/.34f)*Mathf.PI);
                float side=temperament<.5f ? -1 : 1;
                float yaw=0, pitch=flinch*16;
                if (helping!=null || scavenging)
                {
                    yaw=0;
                    pitch=28;
                    rightArm.Pose(Pivot,face,null,0,0,.9f);
                    leftArm.Pose(Pivot,face,null,0,0,.75f);
                }
                else if (Activity==WitnessActivity.Sheltering || Actor.Recovering)
                {
                    yaw=side*peek*27;
                    if (shuffling)
                    {
                        float reach=Mathf.Sin(poseTime*9)*.18f;
                        rightArm.Pose(Pivot,face,null,0,0,.38f+reach);
                        leftArm.Pose(Pivot,face,null,0,0,.38f-reach);
                    }
                    pitch+=8-12*peek;
                }
                else if (Fleeing)
                {
                    yaw=side*peek*39;
                    pitch+=7;
                }
                else if (relocating || Actor.InPanic)
                {
                    bool frozen=Mind.Choice==Intent.Freeze;
                    yaw=frozen ? 0 : side*peek*(backing ? 12 : 28);
                    pitch+=frozen ? -5 : 4+3*Mathf.Sin(pulse);
                    float lift=frozen ? .92f : Mathf.Clamp(.2f+.45f*Mind.Fear+.35f*flinch+.09f*Mathf.Sin(pulse),.1f,1);
                    rightArm.Pose(Pivot,face,null,0,0,guard:lift);
                    leftArm.Pose(Pivot,face,null,0,0,guard:lift*.86f);
                }
                Head.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*Quaternion.AngleAxis(pitch,Pivot.right)*Head.rotation;
            }
            float stalled,flightStall;
            internal bool MovingToSafety => relocating;

            void StopRetreat()
            {
                if (!relocating) return;
                relocating=false;
                Actor.EndRetreat();
            }

            bool Occupied(Store shop,Vector3 point)
            {
                foreach(var other in shop.Witnesses)
                {
                    if (other==this || other.Gone || other.Health.Incapacitated) continue;
                    if ((other.Pivot.position-point).sqrMagnitude<.8f ||
                        ((other.relocating || other.shuffling) && (other.refuge-point).sqrMagnitude<.8f)) return true;
                }
                return false;
            }

            // Only consider short, directly walkable routes. Never detour into a back room to hide.
            bool FindRefuge(Store shop)
            {
                var from=Pivot.position;
                var danger=Floor(Mind.LastDanger);
                float best=float.NegativeInfinity;
                Vector3 goal=from;
                void Consider(Vector3 point)
                {
                    point.y=0;
                    float length=Vector3.Distance(point,from);
                    if (length<.55f || length>3.65f || !Walkable(shop,from,point) || Occupied(shop,point)) return;
                    var away=point-danger;
                    float gain=away.magnitude-(from-danger).magnitude;
                    if (Mind.Remembers && (gain<-.4f || away.sqrMagnitude<1.6f)) return;
                    bool shield=Mind.Remembers && Physics.Linecast(point+Vector3.up*.65f,
                        Mind.LastDanger,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        && hit.collider.TryGetComponent<CoverSurface>(out _);
                    float score=(shield ? 5 : 0)+(Mind.Remembers ? gain : 0)-length*.35f;
                    if (score>best) { best=score; goal=point; }
                }

                if (Employee)
                {
                    // Stay on the service route so an order can always interrupt.
                    if (route!=null) foreach(var stopPoint in route) Consider(stopPoint);
                }
                else
                {
                    var covers=CoverSurface.Active;
                    for(int i=0;i<covers.Count;i++)
                    {
                        if (!covers[i].TryApproach(Pivot.gameObject.scene,from,out var face)) continue;
                        var bounds=covers[i].GetComponent<BoxCollider>().bounds;
                        var axis=bounds.size.z>bounds.size.x ? Vector3.forward : Vector3.right;
                        float span=Mathf.Max(0,Vector3.Dot(axis,bounds.extents)-.28f);
                        if (span>.1f)
                        {
                            var mid=face-axis*Vector3.Dot(face-bounds.center,axis);
                            Consider(mid+axis*span);
                            Consider(mid-axis*span);
                        }
                        Consider(face);
                    }
                    if (float.IsNegativeInfinity(best) && Mind.Remembers)
                        Consider(from+(from-danger).normalized*1.1f);
                }
                refuge=goal;
                return !float.IsNegativeInfinity(best);
            }

            bool ExitSafe()
            {
                if (CarriesCredential || retryExit>0 || Mind.Watched || pressure>.66f) return false;
                if (!Mind.Remembers) return true;
                var start=Pivot.position;
                var routeToExit=new Vector3(0,0,-4.95f)-start;
                var threat=Floor(Mind.LastDanger)-start;
                float fraction=Mathf.Clamp01(Vector3.Dot(routeToExit,threat)/Mathf.Max(.01f,routeToExit.sqrMagnitude));
                return (threat-routeToExit*fraction).sqrMagnitude>2.25f;
            }

            void TryRelocate(Store shop,float dt)
            {
                if (shuffling)
                {
                    var pos=Pivot.position;
                    var delta=refuge-pos;
                    var move=Vector3.ClampMagnitude(delta,shop.TravelDistance(.72f,dt,Health));
                    move=AvoidPlayer(pos,move,Floor(shop.transform.position));
                    if (pressure>.8f || delta.sqrMagnitude<.02f || !Walkable(shop,pos,pos+move) ||
                        Occupied(shop,pos+move) || move.sqrMagnitude<.0000001f)
                    {
                        shuffling=false;
                        return;
                    }
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(-delta),230*dt);
                    Pivot.position+=move;
                    return;
                }
                secondThoughts-=dt;
                if (secondThoughts>0 || !Mind.ThreatVisible || pressure>.8f || Employee) return;
                secondThoughts=3+temperament*2;
                if ((Floor(Mind.LastDanger)-Pivot.position).sqrMagnitude>8 || !FindRefuge(shop)) return;
                shuffling=true;
                if (clothing && !clothing.isPlaying) clothing.Play();
            }

            void ChooseResponse(Store shop,float dt)
            {
                alarmAge+=dt;
                if (Call.Calling)
                {
                    StopRetreat();
                    return;
                }
                bool opening=shop.nextEscape<=0 && Call.Known!=Crime.None &&
                    (!Call.Pending || Call.Known==Crime.Robbery) && ExitSafe();
                var choice=Mind.Decide(alarmAge,Call.Pending,opening,Mind.Watched,Mind.Fear);
                if (Activity==WitnessActivity.Sheltering)
                {
                    if (shop.recentShot>0 && alarmAge<1.3f) return;
                    if (choice==Intent.Escape || (Call.Pending &&
                        (alarmAge>=3.5f || Call.Known>Crime.Robbery))) StandUp();
                    else TryRelocate(shop,dt);
                    return;
                }
                // On getting back up, check for a nearby friend before reaching for the phone.
                if ((returning || helping!=null || scavenging || choice is not (Intent.Watch or Intent.Freeze)) &&
                    TryAssist(shop,dt)) return;
                if (choice is Intent.Watch or Intent.Freeze) return;
                if (!relocating && !Actor.InPanic) return;
                if (choice==Intent.Escape)
                {
                    StopRetreat();
                    shop.nextEscape=shop.crowd.escapeSpacing;
                    escaping=true;
                    flightStall=0;
                    BeginFlight();
                    return;
                }
                if (!planned)
                {
                    planned=true;
                    if (FindRefuge(shop))
                    {
                        backing=Mind.Remembers && Vector3.Dot((refuge-Pivot.position).normalized,
                            (Pivot.position-Floor(Mind.LastDanger)).normalized)>.67f;
                        relocating=true;
                        stalled=0;
                        Actor.Walk();
                    }
                }
                if (relocating)
                {
                    var from=Pivot.position;
                    var delta=refuge-from;
                    if (delta.sqrMagnitude>.012f && stalled<.45f && alarmAge<4.4f)
                    {
                        var turn=Quaternion.LookRotation(backing ? delta : -delta);
                        Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,turn,480*dt);
                        if (Quaternion.Angle(Pivot.rotation,turn)>22) return;
                        float speed=Profile.walkSpeed*(Mind.Type==Persona.Runner ? 1.16f : Mind.Type==Persona.Composed ? .88f : 1);
                        var move=AvoidPlayer(from,Vector3.ClampMagnitude(delta,shop.TravelDistance(speed,dt,Health)),Floor(shop.transform.position));
                        if (!Walkable(shop,from,from+move)) move=Vector3.zero;
                        foreach(var other in shop.Witnesses)
                        {
                            if (other==this || other.Gone || other.Health.Incapacitated) continue;
                            var gap=other.Pivot.position-from;
                            if (gap.sqrMagnitude<.53f && Vector3.Dot(gap,move)>0) move=Vector3.zero;
                        }
                        if (move.sqrMagnitude<.0000001f) stalled+=dt;
                        else
                        {
                            stalled=0;
                            Pivot.position+=move;
                            steps.Advance(Pivot,move,.6f);
                        }
                        return;
                    }
                    StopRetreat();
                }
                if (!Call.Pending || (choice==Intent.Hide && Call.Known==Crime.Robbery && alarmAge<2.3f))
                    TakeCover(true);
            }
        }
    }
}
