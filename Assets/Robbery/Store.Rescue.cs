using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal sealed partial class Witness
        {
            internal bool Located;
            internal bool Fleeing => Activity==WitnessActivity.Fleeing;
            internal bool Gone => Activity==WitnessActivity.Gone;
            bool running,peaceful;
            float refresh,exitSide,stride;
            Vector3 next;

            // A short shuffle or an order before the first full stride is silent.
            void Brake()
            {
                if (stride>=Mathf.PI && flightStall<.15f)
                    SpatialSound.PlayAt(Cue.ShoeSqueak,Pivot.position);
                stride=0;
                steps.ResetStride();
            }

            void StopFlight()
            {
                Brake();
                ReturnLoot();
                Actor.SetFleeing(false);
                Activity=WitnessActivity.None;
                escaping=false;
            }

            internal void Release()
            {
                if (!Restrained || Health.Incapacitated) return;
                escaping=false;
                BeginFlight();
            }

            internal void RenewFlight()
            {
                peaceful=false;
                if (running) Actor.SetFleeing(true);
            }

            void BeginFlight(bool evacuating=false)
            {
                if (CarriesCredential)
                {
                    escaping=false;
                    if (Restrained) StandUp();
                    return;
                }
                if (BankGuard)
                {
                    if (Restrained) Activity=WitnessActivity.None;
                    return;
                }
                if (Fighting) EndFight();
                if (handset) handset.gameObject.SetActive(false);
                Activity=WitnessActivity.Fleeing;
                Located=running=false;
                peaceful=evacuating;
                exitSide=Pivot.position.x<0 ? -1 : 1;
                steps.ResetStride();
                flightStall=stride=refresh=0;
                Actor.Recover();
            }

            internal void Flee(Store shop,float dt)
            {
                if (Actor.Recovering) return;
                poseTime+=dt;
                if (escaping)
                {
                    ObserveDanger(shop.transform,dt);
                    if (Call.Known>Crime.Robbery || !ExitSafe() || flightStall>.65f)
                    {
                        StopFlight();
                        Actor.EndRetreat();
                        planned=false;
                        retryExit=2.5f+temperament;
                        Mind.Reset();
                        alarmAge=.5f;
                        return;
                    }
                }
                if (!running)
                {
                    Body.size=standingSize;
                    Body.center=Vector3.zero;
                    Actor.Walk();
                    Actor.SetFleeing(!peaceful);
                    running=true;
                }
                var pos=Pivot.position;
                if (LeaveAtDoor(shop)) return;
                var goal=Bank ? MissionBend.BankEntrance+Vector3.forward*2 : new Vector3(exitSide*.24f,0,-5.8f);
                refresh-=dt;
                if (refresh<=0 || (next-pos).sqrMagnitude<.001f)
                {
                    next=Waypoint(shop,pos,Bank?goal:shop.DoorRoute(pos,goal));
                    refresh=.15f;
                }
                var delta=next-pos;
                if (delta.sqrMagnitude<.00001f)
                {
                    Brake();
                    flightStall+=dt;
                    RunArms(0);
                    return;
                }
                Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(-delta),620*dt);
                var move=AvoidPlayer(pos,Vector3.ClampMagnitude(delta,shop.TravelDistance(peaceful ? Profile.walkSpeed : 2.7f,dt,Health)),Floor(shop.transform.position));
                // Queue at the doorway. Yield to the person already ahead.
                foreach (var other in shop.Witnesses)
                {
                    if (other==this || other.Gone || other.Health.Incapacitated) continue;
                    var gap=other.Pivot.position-pos;
                    if (gap.sqrMagnitude>.75f*.75f || Vector3.Dot(gap,move)<=0) continue;
                    if (other.Fleeing && Vector3.Dot(gap,delta.normalized)>.42f)
                        move=Vector3.ClampMagnitude(move,Mathf.Max(0,gap.magnitude-.67f));
                }
                if (move.sqrMagnitude<.0000001f) Brake();
                flightStall=move.sqrMagnitude<.0000001f ? flightStall+dt : 0;
                Pivot.position+=move;
                if (LeaveAtDoor(shop)) return;
                steps.Advance(Pivot,move,.66f,!peaceful);
                if (peaceful) return;
                stride+=move.magnitude*Mathf.PI/.66f;
                ExpressFear();
                RunArms(move.sqrMagnitude>.000001f ? 38*Mathf.Sin(stride) : 0);
            }

            bool LeaveAtDoor(Store shop)
            {
                if (Bank ? Pivot.position.z<MissionBend.BankEntrance.z+.5f : shop.Inside(Pivot.position)) return false;
                if (stolen)
                {
                    Object.Destroy(stolen.gameObject);
                    stolen=null;
                }
                Activity=WitnessActivity.Gone;
                Pivot.gameObject.SetActive(false);
                if (!peaceful && source!=null && Call.Pending) shop.CompleteReport(this);
                else if (!Employee && !peaceful && source==null && shop.Dispatch.Heat==Crime.None)
                    shop.ReportCrime(Crime.Robbery);
                return true;
            }

            void RunArms(float swing)
            {
                rightArm.Pose(Pivot,face,null,0,swing,sprint:true);
                leftArm.Pose(Pivot,face,null,0,-swing,sprint:true);
            }
        }
    }
}
