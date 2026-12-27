using UnityEngine;

namespace RobAndRepeat
{
    internal interface IComplimentTarget
    {
        bool CanCompliment { get; }
        void Compliment();
    }

    public sealed partial class Store
    {
        internal enum WitnessActivity { None, Scripted, HandlingCash, Surrendered, Restrained, Sheltering, Fleeing, Gone }

        internal sealed partial class Witness : IComplimentTarget
        {
            internal Store home;
            internal readonly CashierReactions Actor;
            internal readonly Transform Pivot, Head;
            internal readonly Transform[] Limbs;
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
            internal readonly CivilianMind Mind;
            bool counterDuty => Mind.CanServe;
            int stop;
            // A repeat order always restores this person's full interval.
            readonly float surrenderSeconds;
            internal readonly ActorProfiles.Civilian Profile;
            static float Sample(Vector2 range) => Random.Range(range.x,range.y);
            float wait, blocked;
            Footsteps steps;

            internal Witness(CashierReactions actor,Transform pivot,BoxCollider body,Vector3[] path=null,
                System.Action<int> onFirstThreat=null,bool counterDuty=false,bool bankGuard=false)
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
                Limbs=CashierRagdoll.CivilianLimbs(actor.transform);
                face=Head.GetComponent<Renderer>();
                left=Head.Find("EyeL");
                right=Head.Find("EyeR");
                Parts=actor.GetComponentsInChildren<MeshRenderer>();
                actor.Voice.Listen(Vision);
                BankGuard=bankGuard;
                Call=bankGuard ? WitnessCall.SecurityRadio() : new WitnessCall(UnityEngine.Random.value,UnityEngine.Random.value);
                Health.Damaged+=StopCallIfDown;
                rightArm=new Arm(actor.transform,"R",pivot);
                leftArm=new Arm(actor.transform,"L",pivot);
                route=path;

                actor.PrepareNeutralWalk();
                wait=Sample(Profile.initialWait);
                // Independent rhythms without consuming extra loot or combat random draws.
                temperament=Mathf.InverseLerp(Profile.surrender.x,Profile.surrender.y,surrenderSeconds);
                var role=counterDuty ? CivilianRole.Cashier : actor.JewelryWorker ? CivilianRole.Associate : CivilianRole.Shopper;
                // Mix existing independent draws without perturbing the loot or combat RNG stream.
                float roll=Mathf.Repeat(Mathf.InverseLerp(Profile.initialWait.x,Profile.initialWait.y,wait)+temperament,1);
                Mind=new CivilianMind(role,roll,temperament);
                // With short stops, check a stocked shelf before the first social trip.
                attentionTime=Employee ? .4f+temperament*1.6f : 0;
            }

            // The cashier rig has separate animated meshes for each limb. Redirect
            // the baked segments after Animator evaluation, preserving their pivots.
            sealed class Arm
            {
                readonly Transform upper, lower, hand;
                readonly float side;
                readonly bool mirror;
                internal Arm(Transform actor,string suffix,Transform pivot)
                {
                    mirror=suffix=="L";
                    upper=actor.Find("Torso/Sleeve"+suffix);
                    lower=actor.Find("Torso/Forearm"+suffix);
                    hand=actor.Find("Torso/Hand"+suffix);
                    side=Mathf.Sign(Vector3.Dot(upper.position-pivot.position,pivot.right));
                }

                MeshFilter palm;
                Mesh open,closed;
                Vector3 restScale;
                MeshRenderer[] digits;
                internal void Relax()
                {
                    if (!palm || palm.sharedMesh==open) return;
                    palm.sharedMesh=open;
                    hand.localScale=restScale;
                    foreach(var part in digits) part.enabled=true;
                }
                internal void Grip(Quaternion basis)
                {
                    if (!palm)
                    {
                        palm=hand.GetComponent<MeshFilter>();
                        open=palm.sharedMesh;
                        restScale=hand.localScale;
                        closed=Resources.Load<GameObject>("ResistanceGrip").GetComponentInChildren<MeshFilter>().sharedMesh;
                        digits=hand.GetComponentsInChildren<MeshRenderer>();
                    }
                    if (palm.sharedMesh!=closed)
                    {
                        palm.sharedMesh=closed;
                        foreach(var part in digits) if (part.transform!=hand) part.enabled=false;
                    }
                    hand.rotation=basis*Quaternion.Euler(0,180,0);
                    var scale=hand.lossyScale;
                    hand.localScale=Vector3.Scale(hand.localScale,new Vector3((mirror?-1:1)/scale.x,1/scale.y,1/scale.z));
                }

                internal Vector3 Reach(Transform pivot,Vector3 bend,Vector3 target,Vector3? support=null)
                {
                    Vector3 Offset(Vector3 v) => -pivot.right*side*v.x
                        +Vector3.up*v.y-pivot.forward*v.z;
                    // The exported left limb is mirrored. Positive R and negative L are inward.
                    if (mirror) { bend.x=-bend.x; target.x=-target.x; }
                    var elbow=upper.position+Offset(bend);
                    var wrist=support??(upper.position+Offset(target));
                    if (support.HasValue)
                    {
                        var axis=(wrist-upper.position).normalized;
                        var pole=Vector3.ProjectOnPlane(elbow-upper.position,axis).normalized;
                        float half=Vector3.Distance(upper.position,wrist)*.5f;
                        elbow=(upper.position+wrist)*.5f+pole*Mathf.Sqrt(Mathf.Max(0,.29f*.29f-half*half));
                    }
                    var from=hand.position-lower.position;
                    Aim(upper,lower.position-upper.position,elbow-upper.position);
                    Aim(lower,from,wrist-elbow);
                    lower.position=elbow;
                    hand.position=wrist;
                    hand.rotation=Quaternion.FromToRotation(from,wrist-elbow)*hand.rotation;
                    return wrist;
                }

                internal void Pose(Transform pivot,Renderer face,Transform phone,float lift,float swing,float inspect=0,bool sprint=false,float guard=0)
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
                    else if (sprint)
                    {
                        var drive=Quaternion.AngleAxis(swing,pivot.right);
                        elbow=shoulder+outward*.055f+drive*(Vector3.down*.26f-forward*.04f);
                        wrist=elbow+drive*(forward*.225f+Vector3.up*.06f)-outward*.04f;
                    }
                    else if (guard>0)
                    {
                        elbow=shoulder+outward*.075f+forward*.15f-Vector3.up*.22f;
                        wrist=elbow+forward*(.19f-.11f*guard)+Vector3.up*(.13f+.12f*guard)-outward*.04f;
                    }
                    else if (inspect>0)
                    {
                        // Raise a hand toward the shelf, keeping both joints within reach.
                        elbow=Vector3.Lerp(elbow,shoulder+outward*.025f-Vector3.up*.20f+forward*.17f,inspect);
                        wrist=Vector3.Lerp(wrist,shoulder-outward*.08f-Vector3.up*.07f+forward*.41f,inspect);
                    }
                    var oldUpper=lower.position-shoulder;
                    var oldLower=hand.position-lower.position;
                    Aim(upper,oldUpper,elbow-shoulder);
                    Aim(lower,oldLower,wrist-elbow);
                    lower.position=elbow;
                    hand.position=wrist;
                    if (sprint)
                        hand.rotation=Quaternion.AngleAxis(-side*78,wrist-elbow)*
                            Quaternion.FromToRotation(oldLower,wrist-elbow)*hand.rotation;
                    else if (guard>0)
                    {
                        elbow=shoulder+outward*.075f+forward*.15f-Vector3.up*.22f;
                        wrist=elbow+forward*(.19f-.11f*guard)+Vector3.up*(.13f+.12f*guard)-outward*.04f;
                    }
                    else if (inspect>0) hand.rotation=Quaternion.AngleAxis(88*inspect,pivot.right)*hand.rotation;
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
            void StopCallIfDown()
            {
                if (!Health.Incapacitated) return;
                Call.Interrupt();
                if (handset) handset.gameObject.SetActive(false);
                if (home) home.StopDialIfQuiet();
            }

            internal bool PosePhone()
            {
                bool phone=Dialing;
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
                    // The primitive's built-in shader is unavailable in the URP
                    // player. Reuse this rig's lit swatch and tint only the phone.
                    var surface=prop.GetComponent<Renderer>();
                    surface.sharedMaterial=face.sharedMaterial;
                    surface.SetPropertyBlock(tint);
                }
                if (handset) handset.gameObject.SetActive(phone);
                if (phone && Time.deltaTime>0) rightArm.Pose(Pivot,face,handset,Call.Reach,0);
                return phone;
            }

            internal void Pose()
            {
                if (Fighting) { FightPose(); return; }
                if (PosePhone() || Health.Incapacitated || Time.deltaTime<=0) return;
                if (Call.Panicked) ExpressFear();
                if (InConversation && !Call.Panicked)
                {
                    float gesture=Gesturing ? .46f+.19f*Mathf.Sin(Time.time*9) : 0;
                    rightArm.Pose(Pivot,face,null,0,0,gesture);
                    leftArm.Pose(Pivot,face,null,0,0);
                }
                else if (route!=null && !Call.Panicked && (!counterDuty || wait<=0))
                {
                    float swing=wait<=0 && !watching ? Mathf.Sin(Time.time*7.54f)*.083f : .012f*Mathf.Sin(Time.time*2+temperament*5);
                    PoseCalmArms(swing,inspect);
                }
            }

            internal void PoseCalmArms(float swing,float inspection=0)
            {
                rightArm.Pose(Pivot,face,null,0,swing,inspection);
                leftArm.Pose(Pivot,face,null,0,-swing);
            }

            internal bool Sees(Vector3 point,Collider subject=null)
            {
                var eyes=(left.position+right.position)*.5f;
                return ActorVision.CanSee(eyes,Vector3.ProjectOnPlane(eyes-Head.position,Vector3.up),point,Body,subject);
            }

            internal void ObserveDanger(Transform player,float dt)
            {
                if (!Call.Panicked && Mind.Fear<=0) return;
                bool seen=Call.Panicked && Sees(player.position);
                bool watched=seen && Vector3.Dot(player.forward,(Head.position-player.position).normalized)>.68f;
                Mind.Sense(dt,seen,player.position,watched,Call.Panicked && Call.Known!=Crime.None);
            }

            bool replayingGasp;

            internal Vector3? ShotLocation;
            internal void Alarm(Crime crime=Crime.Robbery)
            {
#if UNITY_EDITOR || DEBUG
                if(DebugSettings.Current?.Silent==true) return;
#endif
                if (Health.Incapacitated || Gone) return;
                bool alreadyPanicked=Call.Panicked;
                if (!Call.Alarm(crime)) return;
                ShotLocation=null;
                source=null;
                runFromBody=false;
                hesitation=0;
                CancelInspection();
                StopRetreat();
                CancelHelp();
                planned=false;
                retryExit=0;
                Mind.Startle();
                recoveringIncident=watching=false;
                inspect=0;
                alarmAge=0;
                if (Activity==WitnessActivity.Sheltering) StandUp();
                // Never interrupt a register order, surrender or restraint with a standing clip.
                if (alreadyPanicked && (Activity!=WitnessActivity.None || Actor.Recovering)) return;
                replayingGasp=alreadyPanicked;
                Actor.Threaten(replay:alreadyPanicked);
                Vision.Confirm();
            }

            internal void Surrender(int taken)
            {
                Relinquish();
                EndFight();
                CancelHelp();
                runFromBody=false;
                hesitation=0;
                shuffling=false;
                refusedFor=complianceAge=0;
                pressure=1;
                returning=false;
                StopRetreat();
                planned=true;
                if (Fleeing) StopFlight();
                Alarm();
                replayingGasp=false;
                Call.Threaten(surrenderSeconds);
                Mind.Reset();
                if (handset) handset.gameObject.SetActive(false);
                // Refresh compliance without restarting an order or reopening the register.
                if (PerformingOrder) return;
                if (firstOrder==null) { TakeCover(); return; }
                if (Activity==WitnessActivity.Sheltering) StandUp();
                var start=firstOrder;
                firstOrder=null;
                Activity=WitnessActivity.Scripted;
                start(taken);
            }

            internal void SetHandlingCash(bool active)
            {
                Activity=active ? WitnessActivity.HandlingCash : WitnessActivity.Scripted;
            }

            AudioSource clothing;
            internal void TakeCover(bool voluntary=false)
            {
                EndFight();
                if (Activity is not (WitnessActivity.Surrendered or WitnessActivity.Sheltering))
                {
                    if (!clothing) clothing=SpatialSound.Attach(Body.gameObject,Cue.ClothRustle);
                    if (clothing.clip && !clothing.isPlaying) clothing.Play();
                }
                Activity=voluntary ? WitnessActivity.Sheltering : WitnessActivity.Surrendered;
                Actor.TakeCover();
                Body.size=new Vector3(.69f,1.05f,.69f);
                Body.center=Vector3.down*.445f;
            }

            internal bool Restrained => Activity==WitnessActivity.Restrained;
            internal bool BeingTied { get; private set; }
            bool CanRestrain => !Health.Incapacitated && Activity==WitnessActivity.Surrendered && Call.Compliance>0;

            internal bool BeginRestraint() => BeingTied=CanRestrain;
            internal void CancelRestraint() => BeingTied=false;

            internal bool Restrain(Backpack pack)
            {
                CancelRestraint();
                if (!CanRestrain || !pack.UseZipTie()) return false;
                Located=false;
                Activity=WitnessActivity.Restrained;
                home.RegisterBody(this);
                return true;
            }

            internal bool AdvanceCall(Store shop,float dt)
            {
                if (Health.Incapacitated || BeingTied || Restrained || Fleeing || Gone) return false;
                if (source!=null && !source.Reportable) Call.Acknowledge(source.Severity);
                if (hesitation>0 && Activity==WitnessActivity.None)
                {
                    hesitation-=dt;
                    if (hesitation<=0 && runFromBody && Call.Pending) BeginFlight();
                    return false;
                }
                if (replayingGasp && Actor.InPanic) replayingGasp=false;
                // Free witnesses reach immediately, even during the initial gasp.
                bool busy=PerformingOrder || Actor.Recovering || Activity==WitnessActivity.Sheltering ||
                    Refusing || helping!=null || scavenging;
                bool complete=Call.Tick(dt,busy,ComplianceRate(shop));
                if (Activity==WitnessActivity.Surrendered && Call.Compliance<=0)
                {
                    returning=true;
                    planned=false;
                    alarmAge=.5f;
                    StandUp();
                }
                RefreshBodyHeight();
                return complete;
            }

            internal void RefreshBodyHeight()
            {
                if (Activity is not (WitnessActivity.Surrendered or WitnessActivity.Sheltering) && Body.size!=standingSize)
                {
                    float height=Actor.Recovering ?
                        Mathf.Clamp(Head.position.y-Pivot.position.y+.35f,1.05f,standingSize.y) : standingSize.y;
                    Body.size=new Vector3(standingSize.x,height,standingSize.z);
                    Body.center=Vector3.up*((height-standingSize.y)*.5f);
                }
            }

            // Each route stays in a separate clear aisle. Stops store x, facing yaw, z.
            public bool CanCompliment => Activity==WitnessActivity.None && !Health.Incapacitated &&
                !Fighting && !Call.Panicked && !InConversation && Vision.Suspicion==0 && Actor.CanCompliment;
            bool resumeWalk;
            public void Compliment()
            {
                if(!CanCompliment)return;
                resumeWalk=route!=null && wait<=0;
                Actor.Talk();
            }

            internal void Browse(Store shop,float dt,Vector3 player)
            {
                if (route==null || Call.Panicked || this==shop.visitor || this==shop.host) return;
                if (resumeWalk)
                {
                    if (!Actor.CanCompliment && Vision.Suspicion==0) return;
                    resumeWalk=false;
                    if(Vision.Suspicion==0) Actor.ShopWalk(true);
                }
                if (watching!=(Vision.Suspicion>0))
                {
                    watching=!watching;
                    if (wait<=0) Actor.ShopWalk(!watching);
                }
                if (watching) return;
                if (wait>0)
                {
                    // Finish a compliment and stay facing anything suspicious.
                    if (counterDuty && !Actor.CanCompliment) return;
                    wait-=dt;
                    if (wait>0) return;
                    stop=(stop+1)%route.Length;
                    Actor.ShopWalk(true);
                }
                // Skip inaccessible stops without changing the authored patrol after a theft.
                for(int i=0;i<route.Length && !AllowedInRoom(shop,route[stop]);i++)
                    stop=(stop+1)%route.Length;
                if(!AllowedInRoom(shop,route[stop]))return;
                var target=route[stop];
                if (!Bank && (Returning || Actor.JewelryWorker))
                {
                    if (!Travel(shop,Floor(target),dt,Actor.JewelryWorker)) return;
                    if (!Actor.JewelryWorker)
                    {
                        var rest=Quaternion.Euler(0,target.y,0);
                        Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,rest,260*dt);
                        if (Quaternion.Angle(Pivot.rotation,rest)>5) return;
                    }
                    Returning=false;
                    Actor.ShopWalk(false);
                    wait=Sample(Profile.browseWait);
                    if (!Employee) { glance=0; attentionTime=0; }
                    return;
                }
                var position=Pivot.position;
                var delta=new Vector3(target.x,0,target.z)-position;
                bool arrived=delta.sqrMagnitude<.0001f;
                var facing=arrived ? Quaternion.Euler(0,target.y,0) : Quaternion.LookRotation(-delta);
                Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,facing,260*dt);
                if (Quaternion.Angle(Pivot.rotation,facing)>5) return;
                if (!arrived)
                {
                    var move=Vector3.ClampMagnitude(delta,shop.TravelDistance(Profile.walkSpeed,dt,Health));
                    var gap=Vector3.ProjectOnPlane(player-position,Vector3.up);
                    if (gap.sqrMagnitude>.75f*.75f || Vector3.Dot(gap,move)<=0)
                    {
                        blocked=0;
                        if(!AllowedInRoom(shop,position+move))return;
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
                if (!Employee) { glance=0; attentionTime=0; }
            }
        }

        internal Witness[] Witnesses;
        CashierReactions[] shoppers;

        void SetUpWitnesses()
        {
            dial=SpatialSound.Attach(gameObject, Cue.PhoneDial);
            // Short trips to either side of the till, always returning to serve.
            var counterRoute=new[]{CounterStart,WorkPoint,CheckoutOffset+new Vector3(1.08f,-18,1.87f),WorkPoint};
            Witnesses[0]=Royale ? new Witness(Cashier,mover,cashierBody,new[]{CounterStart,CounterStart+Vector3.left*1.7f,CounterStart,new Vector3(6.07f,0,6.2f),new Vector3(6.1f,0,8.65f),new Vector3(6.1f,0,6.15f)}) :
                new Witness(Cashier,mover,cashierBody,counterRoute,StartRegisterOrder,counterDuty:true);
            for (int i=0;i<sales.routes.Length;i++)
            {
                var stops=sales.routes[i].stops;
                var path=new Vector3[stops.Length];
                for (int j=0;j<path.Length;j++)
                    path[j]=salesOrigin+new Vector3(stops[j].x,stops[j].yaw,stops[j].z);
                if (Royale && i==0)
                    path=new[]{path[0],path[1],new Vector3(-1.82f,0,6.2f),new Vector3(1.8f,0,6.1f),new Vector3(-1.82f,0,6.2f),path[1]};
                AddCustomer(i+1,path);
            }
            CastCivilians();
            StockPockets();
            foreach(var witness in Witnesses) witness.home=this;
        }

        void AddCustomer(int index,Vector3[] path)
        {
            var actor=shoppers[index-1];
            Witnesses[index]=SpawnCustomer(actor,actor.JewelryWorker ? "Royale associate" : "Customer "+index,path,true);
        }

        Witness SpawnCustomer(CashierReactions actor,string role,Vector3[] path,bool walking,bool bankGuard=false)
        {
            var first=path[0];
            var pivot=new GameObject(role).transform;
            pivot.SetParent(root,false);
            pivot.position=new Vector3(first.x,0,first.z);
            actor.transform.position=pivot.position;
            actor.transform.SetParent(pivot,true);
            var body=Block("Customer body",first.x,.97f,first.z,.65f,1.94f,.45f);
            body.transform.SetParent(pivot,true);
            pivot.rotation=Quaternion.Euler(0,first.y,0);
            return new Witness(actor,pivot,body,walking?path:null,bankGuard:bankGuard);
        }

        Witness BodyOwner(Collider body)
        {
            foreach (var w in Witnesses)
                if (w.Body==body) return w;
            return null;
        }

        // Fixed world distance, rounded up from the original shop diagonal.
        internal const float InteractionRange=14f, KnifeThreatRange=2.5f;

        // Target already caps aimed orders at 14 m. Only the knife needs a shorter
        // reach. Use floor distance so kneeling does not change that reach.
        internal bool CanIntimidate(Witness target,WeaponType weapon) =>
            CanThreatenAt(target.Pivot.position,weapon);

        internal bool CanThreatenAt(Vector3 position,WeaponType weapon) =>
            ThreatInReach(weapon,position-transform.position);

        internal static bool ThreatInReach(WeaponType weapon,Vector3 offset) =>
            weapon==WeaponType.Pistol || weapon==WeaponType.Knife &&
                Floor(offset).sqrMagnitude<=KnifeThreatRange*KnifeThreatRange;

        internal Witness Target(Ray ray) => AimAtActor(ray,out _);

        internal Witness AimAtActor(Ray ray,out bool guard) => AimAtActor(ray,out guard,out _);
        internal Witness AimAtActor(Ray ray,out bool guard,out IComplimentTarget friendly)
        {
            friendly=null;
            guard=false;
            if (!Physics.Raycast(ray,out var hit,InteractionRange,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                return null;
            guard=Security!=null && Security.Ready && !GuardHostile && hit.collider==Security.Body;
            var target=BodyOwner(hit.collider);
            if (target!=null) friendly=target;
            else if (guard || Dispatch.Heat==Crime.None) friendly=OfficerAt(hit.collider);
            return target!=null && !target.Health.Incapacitated ? target : null;
        }

        void WitnessEvent(Vector3 point,Crime crime=Crime.Robbery, Collider subject=null,Evidence evidence=null)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Silent==true) return;
#endif
            foreach (var w in Witnesses)
                if (!w.Gone && !w.Health.Incapacitated && w.Sees(point,subject))
                {
                    if (w.Sees(transform.position)) w.Identify();
                    if (evidence!=null) { w.Recognize(this,evidence,point); continue; }
                    WitnessOffense(w,crime,point);
                }
            if (GuardSees(point,subject)) AlertSecurity(point,crime,evidence);
            ObserveCrime(point,crime,subject,evidence);
        }

        // Recognition starts a call. Only completion or a wired contact can
        // notify dispatch in the absence of police at the scene.
        internal void WitnessOffense(Witness w,Crime crime,Vector3 point)
        {
#if UNITY_EDITOR || DEBUG
            if (DebugSettings.Current?.Silent==true) return;
#endif
            w.Call.NewOffense(crime,Dispatch.Heat);
            if (w.Call.Known>=crime) return;
            w.Alarm(crime);
            if (Venue)
            {
                w.Call.Acknowledge(LocalReports);
                w.reportPoint=city.CityPoint(point);
                if (w.BankGuard && w.Call.Pending) QueueGuardReport(point,crime,sender:w);
            }
            else w.NoticeDisturbance(point);
        }

        public void ReactToAttack(bool gunshot, Vector3 weaponPosition)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Silent==true) return;
#endif
            if (gunshot)
            {
                if (!CityShop) Dispatch.BreakSilence();
                recentShot=1.8f;
                EmitSound(SoundEvent.Gunshot,weaponPosition);
                return;
            }
            // Melee is visible to witnesses, but the swing gives no hearing clue.
            if (GuardSees(weaponPosition)) AlertSecurity(weaponPosition,Crime.Robbery);
            foreach (var w in Witnesses)
                if (!w.Gone && !w.Health.Incapacitated && w.Sees(weaponPosition))
                {
                    w.Identify();
                    w.Alarm();
                    w.NoticeDisturbance(weaponPosition);
                }
        }

        AudioSource dial;

        internal void StopDial()
        {
            if (dial) dial.Stop();
        }

        internal void ObserveWeapon(WeaponType equipped,Vector3 weaponPosition,float dt,bool tampering=false)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Silent==true)
            {
                Status.Advance(dt);
                foreach(var w in Witnesses)
                    if(!w.Gone && !w.Health.Incapacitated && !w.Down) w.Browse(this,dt,transform.position);
                return;
            }
#endif
            if (dt<=0) return;
            if (CityShop || Dispatch.Requested==0 || Dispatch.Remaining>Officer.ApproachSeconds)
                foreach (var person in Witnesses)
                    if (!person.Gone && !person.Health.Incapacitated && person.Call.Panicked)
                    {
                        RefreshNavigation();
                        break;
                    }
            nextEscape=Mathf.Max(0,nextEscape-dt);
            recentShot=Mathf.Max(0,recentShot-dt);
            ObservePatrolOffense(equipped,weaponPosition,tampering,dt);
            ObserveSecurity(equipped,weaponPosition,tampering,dt);
            CheckResponders();
            AdvancePolice(dt);
            AdvanceAlarm(dt);
            SocialStep(dt);
            bool trespassing=Restricted(transform.position);
            Crime report=CityShop ? Crime.None : Dispatch.Heat;
            foreach (var w in Witnesses)
            {
                if (w.Health.Incapacitated || w.Gone || w.BeingTied) continue;
                if (w.Fleeing)
                {
                    w.Call.Acknowledge(LocalReports);
                    w.Flee(this,dt);
                    continue;
                }
                w.ObserveDanger(transform,dt);
                bool armed=CanIntimidate(w,equipped);
                w.ObservePressure(this,armed,dt);
                w.Attend(this,dt,transform.position);
                var vision=w.Vision;
                // One shared meter. Seeing multiple violations never adds time twice.
                bool weapon=armed && !vision.Confirmed && w.Sees(weaponPosition);
                bool suspicious=weapon || (!vision.Confirmed && (tampering || trespassing) && w.Sees(transform.position));
                float notice=w.Profile.noticeSeconds*(weapon || tampering ? 1f : 1.6f);
                if (suspicious) w.CancelInspection();
                bool inspecting=!suspicious && w.InspectBody(this,dt);
                if (!inspecting) w.Browse(this,dt,transform.position);
                if (!inspecting && vision.Advance(suspicious,dt,notice))
                {
                    w.Identify();
                    w.Alarm();
                    w.Mind.Hear(weapon ? weaponPosition : transform.position);
                }
                foreach (var other in Witnesses)
                {
                    if (other==w || other.Gone) continue;
                    if (w.Call.Panicked && !other.Health.Incapacitated &&
                        (other.Fleeing || other.Refusing || other.Activity==WitnessActivity.Surrendered) &&
                        w.Sees(other.Head.position,other.Body)) w.SeePeer(other);
                    if (!w.Call.Panicked && other.SpreadsAlarm && w.Sees(other.Head.position,other.Body))
                    {
                        if (other.source!=null) w.Recognize(this,other.source,CityShop ? city.WorldPoint(other.reportPoint) : other.reportPoint);
                        else w.Alarm();
                        w.NoticeDisturbance(other.Head.position);
                    }
                }
                w.Call.Acknowledge(LocalReports);
                if (w.BankGuard)
                {
                    CoordinateGuard(w,dt,equipped);
                    continue;
                }
                if (w.Fight(this,dt,equipped)) continue;
                if (!w.AdvanceCall(this,dt)) continue;
                if (CityShop || w.source!=null && w.source.Severity==w.Call.Known) CompleteReport(w);
                else if (w.Call.Known>report)
                {
                    report=w.Call.Known;
                    Investigate(w.Pivot.position,false);
                }
            }
            if (report!=Crime.None) ReportCrime(report);
            bool anyCalling=GuardCalling;
            foreach (var w in Witnesses)
            {
                if (w.Gone || w.Fleeing || w.BeingTied) continue;
                w.Call.Acknowledge(LocalReports);
                if (!w.Health.Incapacitated && !w.Fighting && !w.BankGuard) w.Respond(this,dt);
                anyCalling |= w.Dialing;
                w.Pose();
            }
            UpdateDial(anyCalling);
        }

        // An impact can happen between encounter ticks, just before the game pauses.
        void StopDialIfQuiet()
        {
            if (!dial || !dial.isPlaying || GuardCalling) return;
            foreach (var w in Reporters)
                if (w.Dialing) return;
            dial.Stop();
        }

        // One non-spatial effect for the entire site.
        void UpdateDial(bool audible)
        {
            if (audible && !dial.isPlaying) dial.Play();
            else if (!audible && dial.isPlaying) dial.Stop();
        }

        internal void Threaten(Witness target,int taken,WeaponType weapon=WeaponType.Pistol)
        {
            if (target==null || target.BeingTied || target.Restrained || target.Health.Incapacitated || target.Gone || !CanIntimidate(target,weapon)) return;
            if (!target.Defend(weapon) && (target.Resistance!=null || !target.Resist(this,weapon)))
            {
                target.Surrender(taken);
                if (target.Mind.CanServe) ResumeTransfer();
            }
            WitnessEvent(target.Head.position);
        }
    }
}
