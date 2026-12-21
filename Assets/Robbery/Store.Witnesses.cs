using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal enum WitnessActivity { None, Scripted, HandlingCash, Surrendered, Restrained, Fleeing, Gone }

        internal sealed partial class Witness
        {
            internal readonly CashierReactions Actor;
            internal readonly Transform Pivot, Head;
            internal readonly BoxCollider Body;
            internal readonly ActorHealth Health = new();
            internal readonly ActorVision Vision = new();
            internal readonly WitnessCall Call;
            internal readonly MeshRenderer[] Parts;
            internal float Flash;
            readonly Vector3 standingSize;
            System.Action<int> firstOrder;
            internal WitnessActivity Activity { get; private set; }
            bool PerformingOrder => Activity is WitnessActivity.Scripted or WitnessActivity.HandlingCash;
            readonly Transform left, right;
            readonly Renderer face;
            readonly Vector3[] route;
            readonly bool counterDuty;
            int stop;
            // A repeat order always restores this person's full interval.
            readonly float surrenderSeconds;
            internal readonly ActorProfiles.Civilian Profile;
            static float Sample(Vector2 range) => Random.Range(range.x,range.y);
            float wait, blocked;
            Footsteps steps;

            internal Witness(CashierReactions actor,Transform pivot,BoxCollider body,Vector3[] path=null,
                System.Action<int> onFirstThreat=null,bool counterDuty=false)
            {
                var profiles=ActorProfiles.Load();
                Profile=counterDuty ? profiles.cashier : profiles.customer;
                surrenderSeconds=Sample(Profile.surrender);
                firstOrder=onFirstThreat;
                Actor=actor;
                Pivot=pivot;
                Body=body;
                standingSize=body.size;
                Head=actor.transform.Find("Torso/Head");
                face=Head.GetComponent<Renderer>();
                left=Head.Find("EyeL");
                right=Head.Find("EyeR");
                Parts=actor.GetComponentsInChildren<MeshRenderer>();
                Vision.Alerted+=SpatialSound.PlayAlert;
                Call=new WitnessCall(Sample(Profile.callDelay));
                rightArm=new Arm(actor.transform,"R",pivot);
                leftArm=new Arm(actor.transform,"L",pivot);
                route=path;
                this.counterDuty=counterDuty;
                actor.PrepareNeutralWalk();
                wait=Sample(Profile.initialWait);
            }

            // The cashier rig has separate animated meshes for each limb. Redirect
            // the baked segments after Animator evaluation, preserving their pivots.
            sealed class Arm
            {
                readonly Transform upper, lower, hand;
                readonly float side;
                internal Arm(Transform actor,string suffix,Transform pivot)
                {
                    upper=actor.Find("Torso/Sleeve"+suffix);
                    lower=actor.Find("Torso/Forearm"+suffix);
                    hand=actor.Find("Torso/Hand"+suffix);
                    side=Mathf.Sign(Vector3.Dot(upper.position-pivot.position,pivot.right));
                }

                internal void Pose(Transform pivot,Renderer face,Transform phone,float lift,float swing)
                {
                    var shoulder=upper.position;
                    var outward=pivot.right*side;
                    var forward=-pivot.forward;
                    var elbow=shoulder+outward*.045f-Vector3.up*.287f+forward*swing;
                    var wrist=elbow-Vector3.up*.205f+forward*(.095f+swing);
                    if (phone)
                    {
                        // Draw from the hip, then bring the handset alongside the ear.
                        var ear=face.bounds.center+outward*.185f;
                        var reach=Mathf.SmoothStep(0,1,lift);
                        elbow=Vector3.Lerp(elbow,shoulder+outward*.115f+forward*.13f-Vector3.up*.155f,reach);
                        wrist=Vector3.Lerp(wrist,ear+outward*.042f-Vector3.up*.045f,reach);
                        phone.SetPositionAndRotation(wrist-outward*.049f+Vector3.up*.04f,
                            pivot.rotation*Quaternion.Euler(-12,0,0));
                    }
                    var oldUpper=lower.position-shoulder;
                    var oldLower=hand.position-lower.position;
                    Aim(upper,oldUpper,elbow-shoulder);
                    Aim(lower,oldLower,wrist-elbow);
                    lower.position=elbow;
                    hand.position=wrist;
                }

                static void Aim(Transform part,Vector3 from,Vector3 to)
                {
                    if (from.sqrMagnitude<.0001f) return;
                    part.rotation=Quaternion.FromToRotation(from,to)*part.rotation;
                    var scale=part.localScale;
                    scale.z*=to.magnitude/from.magnitude;
                    part.localScale=scale;
                }
            }

            readonly Arm rightArm, leftArm;
            Transform handset;
            internal void Pose()
            {
                bool phone=Call.Calling && !Health.Dead && !Fleeing;
                if (phone && !handset)
                {
                    var prop=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    prop.name="Witness phone";
                    prop.GetComponent<Collider>().enabled=false;
                    handset=prop.transform;
                    handset.SetParent(Pivot,false);
                    handset.localScale=new Vector3(.018f,.164f,.086f);
                    var tint=new MaterialPropertyBlock();
                    tint.SetColor("_BaseColor",new Color(.012f,.02f,.028f));
                    prop.GetComponent<Renderer>().SetPropertyBlock(tint);
                }
                if (handset) handset.gameObject.SetActive(phone);
                if (Health.Dead || Time.deltaTime<=0) return;
                if (phone) rightArm.Pose(Pivot,face,handset,Call.Reach,0);
                else if (route!=null && !Call.Panicked && (!counterDuty || wait<=0))
                {
                    float swing=wait<=0 ? Mathf.Sin(Time.time*7.54f)*.083f : .012f*Mathf.Sin(Time.time*2);
                    rightArm.Pose(Pivot,face,null,0,swing);
                    leftArm.Pose(Pivot,face,null,0,-swing);
                }
            }

            internal bool Sees(Vector3 point,Collider subject=null)
            {
                var eyes=(left.position+right.position)*.5f;
                return ActorVision.CanSee(eyes,Vector3.ProjectOnPlane(eyes-Head.position,Vector3.up),point,Body,subject);
            }

            bool replayingGasp;

            internal void Alarm(Crime crime=Crime.Robbery)
            {
                if (Health.Dead || Gone) return;
                bool alreadyPanicked=Call.Panicked;
                if (!Call.Alarm(crime)) return;
                // Never interrupt a register order, surrender or restraint with a standing clip.
                if (alreadyPanicked && (Activity!=WitnessActivity.None || Actor.Recovering)) return;
                replayingGasp=alreadyPanicked;
                Actor.Threaten(replay:alreadyPanicked);
                Vision.Confirm();
            }

            internal void Surrender(int taken)
            {
                if (Fleeing) Actor.SetFleeing(false);
                Alarm();
                replayingGasp=false;
                Call.Threaten(surrenderSeconds);
                if (handset) handset.gameObject.SetActive(false);
                // Refresh compliance without restarting an order or reopening the register.
                if (PerformingOrder) return;
                if (firstOrder==null) { TakeCover(); return; }
                var start=firstOrder;
                firstOrder=null;
                Activity=WitnessActivity.Scripted;
                start(taken);
            }

            internal void SetHandlingCash(bool active)
            {
                Activity=active ? WitnessActivity.HandlingCash : WitnessActivity.Scripted;
            }

            internal void TakeCover()
            {
                Activity=WitnessActivity.Surrendered;
                Actor.TakeCover();
                Body.size=new Vector3(.69f,1.05f,.69f);
                Body.center=Vector3.down*.445f;
            }

            internal bool Restrained => Activity==WitnessActivity.Restrained;
            internal bool Restrain(Backpack pack)
            {
                if (Health.Dead || Activity!=WitnessActivity.Surrendered || Call.Compliance<=0 || !pack.UseZipTie()) return false;
                Located=false;
                Activity=WitnessActivity.Restrained;
                return true;
            }

            internal bool AdvanceCall(float dt)
            {
                if (Restrained || Fleeing || Gone) return false;
                if (replayingGasp && Actor.InPanic) replayingGasp=false;
                bool complete=Call.Tick(dt,replayingGasp || PerformingOrder || Actor.Recovering);
                if (Activity==WitnessActivity.Surrendered && Call.Compliance<=0)
                {
                    Activity=WitnessActivity.None;
                    Actor.Recover();
                }
                if (Activity!=WitnessActivity.Surrendered && Body.size!=standingSize)
                {
                    float height=Actor.Recovering ?
                        Mathf.Clamp(Head.position.y-Pivot.position.y+.35f,1.05f,standingSize.y) : standingSize.y;
                    Body.size=new Vector3(standingSize.x,height,standingSize.z);
                    Body.center=Vector3.up*((height-standingSize.y)*.5f);
                }
                return complete;
            }

            // Each route stays in a separate clear aisle. Stops store x, facing yaw, z.
            internal void Browse(float dt,Vector3 player)
            {
                if (route==null || Call.Panicked) return;
                if (wait>0)
                {
                    // Finish a compliment and stay facing anything suspicious.
                    if (counterDuty && (!Actor.CanCompliment || Vision.Suspicion>0)) return;
                    wait-=dt;
                    if (wait>0) return;
                    stop=(stop+1)%route.Length;
                    Actor.ShopWalk(true);
                }
                var target=route[stop];
                var position=Pivot.position;
                var delta=new Vector3(target.x,0,target.z)-position;
                bool arrived=delta.sqrMagnitude<.0001f;
                var facing=arrived ? Quaternion.Euler(0,target.y,0) : Quaternion.LookRotation(-delta);
                Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,facing,260*dt);
                if (Quaternion.Angle(Pivot.rotation,facing)>5) return;
                if (!arrived)
                {
                    var move=Vector3.ClampMagnitude(delta,Profile.walkSpeed*dt);
                    var gap=Vector3.ProjectOnPlane(player-position,Vector3.up);
                    if (gap.sqrMagnitude>.75f*.75f || Vector3.Dot(gap,move)<=0)
                    {
                        blocked=0;
                        Pivot.position+=move;
                        steps.Advance(Pivot,move,.6f);
                        return;
                    }
                    blocked+=dt;
                    if (blocked<.45f) return;
                    blocked=0;
                    stop=(stop+route.Length-1)%route.Length;
                }
                Actor.ShopWalk(false);
                wait=Sample(Profile.browseWait);
            }
        }

        internal readonly Witness[] Witnesses=new Witness[3];
        readonly CashierReactions[] shoppers=new CashierReactions[2];

        void SetUpWitnesses()
        {
            dial=SpatialSound.Attach(gameObject,"Audio/PhoneDial");
            dial.spatialBlend=0;
            dial.loop=true;
            // Short trips to either side of the till, always returning to serve.
            var counterRoute=new[]{CounterStart,WorkPoint,new Vector3(1.08f,-18,1.87f),WorkPoint};
            Witnesses[0]=new Witness(Cashier,mover,cashierBody,counterRoute,StartRegisterOrder,counterDuty:true);
            AddCustomer(1,new[]{new Vector3(-2.5f,90,-.88f),new(-2.5f,-90,1.42f),
                new(-2.5f,180,2.91f),new(-2.5f,90,.32f)});
            AddCustomer(2,new[]{new Vector3(1.68f,180,-1.28f),new(3.82f,180,-1.25f),
                new(3.82f,0,-3.27f),new(.71f,0,-3.27f)});
        }

        void AddCustomer(int index,Vector3[] path)
        {
            var actor=shoppers[index-1];
            var first=path[0];
            var pivot=new GameObject("Customer "+index).transform;
            pivot.SetParent(root,false);
            pivot.position=new Vector3(first.x,0,first.z);
            actor.transform.position=pivot.position;
            actor.transform.SetParent(pivot,true);
            var body=Block("Customer body",first.x,.97f,first.z,.65f,1.94f,.45f);
            body.transform.SetParent(pivot,true);
            pivot.rotation=Quaternion.Euler(0,first.y,0);
            Witnesses[index]=new Witness(actor,pivot,body,path);
        }

        Witness BodyOwner(Collider body)
        {
            foreach (var w in Witnesses)
                if (w.Body==body) return w;
            return null;
        }

        // Fixed world distance, rounded up from the original shop diagonal.
        internal const float InteractionRange=14f;
        internal Witness Target(Ray ray)
        {
            if (!Physics.Raycast(ray,out var hit,InteractionRange,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                return null;
            var target=BodyOwner(hit.collider);
            return target!=null && !target.Health.Dead ? target : null;
        }

        void WitnessEvent(Vector3 point,Crime crime=Crime.Robbery, Collider subject=null)
        {
            foreach (var w in Witnesses)
                if (!w.Gone && !w.Health.Dead && w.Call.Known<crime && w.Sees(point,subject)) w.Alarm(crime);
            ObserveCrime(point,crime,subject);
        }

        public void ReactToAttack(bool gunshot, Vector3 weaponPosition)
        {
            Noise(weaponPosition,gunshot?26:4);
            foreach (var w in Witnesses)
                if (!w.Gone && !w.Health.Dead && (gunshot || w.Sees(weaponPosition))) w.Alarm();
        }

        AudioSource dial;

        internal void StopDial()
        {
            if (dial) dial.Stop();
        }

        internal void ObserveWeapon(bool gunVisible,Vector3 gunPosition,float dt)
        {
            if (dt<=0) return;
            AdvancePolice(dt);
            Crime report=Dispatch.Heat;
            foreach (var w in Witnesses)
            {
                if (w.Health.Dead || w.Gone) continue;
                if (w.Fleeing) { w.Flee(this,dt); continue; }
                w.Browse(dt,transform.position);
                var vision=w.Vision;
                bool calm=vision.Suspicion==0;
                if (vision.Advance(gunVisible && !vision.Confirmed && w.Sees(gunPosition),dt,w.Profile.noticeSeconds)) w.Alarm();
                else if (calm && vision.Suspicion>0) w.Actor.PlaySuspicion();
                foreach (var other in Witnesses)
                {
                    if (other==w || other.Gone) continue;
                    if (other.Health.Dead && w.Call.Known<Crime.Killing && w.Sees(other.Head.position))
                        w.Alarm(Crime.Killing);
                    else if (!w.Call.Panicked && other.Call.Panicked && w.Sees(other.Head.position,other.Body))
                        w.Alarm();
                }
                w.Call.Acknowledge(Dispatch.Heat);
                if (w.AdvanceCall(dt) && w.Call.Known>report)
                {
                    report=w.Call.Known;
                    Investigate(w.Pivot.position,false);
                }
            }
            ReportCrime(report);
            bool anyCalling=false;
            foreach (var w in Witnesses)
            {
                if (w.Gone || w.Fleeing) continue;
                w.Call.Acknowledge(Dispatch.Heat);
                anyCalling |= !w.Health.Dead && w.Call.Calling;
                w.Pose();
            }
            // One non-spatial effect for the entire shop. Changing callers never restarts it.
            bool audible=anyCalling;
            if (audible && !dial.isPlaying) dial.Play();
            else if (!audible && dial.isPlaying) dial.Stop();
        }

        internal void Threaten(Witness target,int taken)
        {
            if (target==null || target.Restrained || target.Health.Dead) return;
            target.Surrender(taken);
            WitnessEvent(target.Head.position);
        }
    }
}
