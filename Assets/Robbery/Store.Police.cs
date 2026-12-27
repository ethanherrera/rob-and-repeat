using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal PoliceDispatch Dispatch=new PoliceDispatch();
        const int PatrolSize=2;
        internal ArrestMeter Arrest=new(PatrolSize);
        PursuitMap map;
        Vector3 lastSeen;
        internal Officer[] patrol=new Officer[PatrolSize];
        internal string DispatchNotice { get; private set; }
        internal float NoticeRemaining { get; private set; }
        AudioSource radio, heatSiren, heatCleared;
        AudioClip chirp;

        void SetUpPolice()
        {
            if (CityShop)
            {
                Dispatch=city.Dispatch;
                Arrest=city.Arrest;
                Status=city.Status;
                patrol=city.Roster;
                teamGuns=new CopPistol[patrol.Length];
            }
            else if (Royale) Arrest=new ArrestMeter(SecuritySlot+1);
            SetupTaser();
            if (!Venue) tactics=new CopTactics(layout);
            for(int i=0;i<patrol.Length;i++)
                patrol[i]??=new Officer(root,RollFemale(),i,Arrest);
            heatSiren=SpatialSound.Attach(gameObject, Cue.HeatSiren);
            heatCleared=SpatialSound.Attach(gameObject, Cue.HeatCleared);
            radio=SpatialSound.Attach(gameObject, AudioRoute.Hud);
            var samples=new float[9600];
            for(int i=0;i<samples.Length;i++)
            {
                float t=(i%4800)/4800f;
                samples[i]=.13f*Mathf.Sin(Mathf.PI*t)*Mathf.Sin(2*Mathf.PI*t*(i<4800?79:105));
            }
            chirp=AudioClip.Create("Dispatch",samples.Length,1,48000,false);
            chirp.SetData(samples,0);
            radio.clip=chirp;
            radio.pitch=.82f;
        }

        void Announce(string message,AudioSource sound,float duration=1.8f)
        {
            DispatchNotice=message;
            NoticeRemaining=duration;
            if (sound.clip) sound.Play();
        }

        internal bool ExitBlocked => (CityShop ? Dispatch.Heat!=Crime.None : Dispatch.Pursued) || Arrest.Progress>0;

        void ReportCrime(Crime crime)
        {
            if (CityShop)
            {
                CityReport(crime,city.Address(this));
                return;
            }
            bool first=Dispatch.Heat==Crime.None;
            bool armed=Lethal;
            if (!Dispatch.Report(crime,LocalPatrol)) return;
            if (!armed && Lethal) ArmPatrol();
            Announce(first?"HEAT "+(int)crime:"HEAT INCREASED",heatSiren);
            foreach(var w in Witnesses) w.Call.Acknowledge(crime);
        }

        void ObserveCrime(Vector3 point,Crime crime,Collider subject,Evidence evidence)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Silent==true) return;
#endif
            if (crime<=Dispatch.Heat && evidence==null) return;
            foreach(var officer in patrol)
                if (!officer.Health.Incapacitated && officer.Pivot.gameObject.activeInHierarchy &&
                    ActorVision.CanSee(officer.Head.position+Vector3.up*.18f,officer.Head.forward,point,officer.Body,subject))
                {
                    if (evidence!=null) ReportBody(evidence,point);
                    else if (CityShop) CityReport(crime,city.CityPoint(point));
                    else ReportCrime(crime);
                    return;
                }
        }

        void RefreshNavigation()
        {
            map??=new PursuitMap(layout.Grid,root,staffDoor,safeDoor,Witnesses,Responders,doors.ConvertAll(d=>d.Box).ToArray());
            map.RefreshDoors();
        }

        float soundPause;
        bool LocalPatrol
        {
            get { foreach(var cop in patrol) if (cop.Ready) return true; return false; }
        }

        void ObservePatrolOffense(WeaponType weapon,Vector3 point,bool tampering,float dt)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Silent==true) return;
#endif
            if (Dispatch.Heat!=Crime.None || !LocalPatrol) return;
            bool restricted=tampering || Restricted(transform.position);
            foreach(var cop in patrol)
            {
                if (!cop.Ready) continue;
                bool armed=CanThreatenAt(cop.Pivot.position,weapon);
                bool detected=armed && ActorVision.CanSee(cop.Eyes,cop.Head.forward,point,cop.Body) ||
                    restricted && ActorVision.CanSee(cop.Eyes,cop.Head.forward,transform.position,cop.Body);
                if (!cop.Vision.Advance(detected,dt,cop.Profile.noticeSeconds,cop.Profile.alertSeconds)) continue;
                ReportCrime(Crime.Robbery);
                return;
            }
        }

        // Sample the playable street, not an arbitrary point in a building.
        // Keep variation independent of loot and combat random draws.
        readonly System.Random arrivals=new();
        Camera arrivalView;
        bool InView(Vector3 point)
        {
            if (!arrivalView) arrivalView=GetComponent<Camera>();
            var eye=point+Vector3.up*1.45f;
            var screen=arrivalView.WorldToViewportPoint(eye);
            return screen.z>0 && screen.x>-.06f && screen.x<1.06f && screen.y>-.15f && screen.y<1.15f &&
                !Physics.Linecast(transform.position,eye,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        void PlaceArrival(Officer cop,int index,bool backup)
        {
            float edge=Market ? 11 : 8.2f;
            float rear=Market ? 13.3f : 12.1f;
            int start=arrivals.Next(32);
            for(int n=0;n<32;n++)
            {
                int k=(start+n*13)%32;
                float t=(k%8+.5f)/8;
                var pos=(k/8) switch
                {
                    0 => new Vector3(Mathf.Lerp(-edge,edge,t),0,-10.7f),
                    1 => new Vector3(edge,0,Mathf.Lerp(-10,rear,t)),
                    2 => new Vector3(Mathf.Lerp(-edge,edge,t),0,rear),
                    _ => new Vector3(-edge,0,Mathf.Lerp(-10,rear,t))
                };
                if (Inside(pos) || (pos-Floor(transform.position)).sqrMagnitude<25 ||
                    !map.Clear(pos,pos+Vector3.right*.02f) || InView(pos)) continue;
                bool taken=false;
                for(int j=0;j<index;j++)
                    if ((patrol[j].Pivot.position-pos).sqrMagnitude<4) taken=true;
                if (taken) continue;
                cop.Spawn(pos,backup);
                return;
            }
            // Try again on the next frame if every safe route is temporarily blocked.
        }

        void AdvancePolice(float dt)
        {
            System.Span<bool> contact=stackalloc bool[SecuritySlot+1];
            contact.Clear();
            AdvanceGuardReport(dt);
            if (Security!=null && Security.Ready)
            {
                RefreshNavigation();
                AdvanceSecurity(dt);
                contact[SecuritySlot]=GuardEngaging && Security.InArrestRadius(transform.parent.position);
            }

#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.NoCops==true)
            {
                AdvanceTaser(false,dt);
                Arrest.Advance(contact,dt);
                return;
            }
#endif
            if (CityShop)
            {
                AdvanceCity(dt,contact);
                return;
            }
            if (!AdvanceSquad(dt,contact) && Royale)
            {
                AdvanceTaser(false,dt);
                Arrest.Advance(contact,dt);
            }
        }

        // Standalone sites have no district route graph. Stage outside until the
        // suspect exits or officers have actually spent time at the entrance.
        internal const float StandoffSeconds=12;
        float onSite;
        internal bool HoldingEntrance { get; private set; }
        void UpdateEntrance(float dt,bool visible)
        {
            if (!Dispatch.OnScene) { HoldingEntrance=false; return; }
            if (visible && !Inside(transform.position)) { HoldingEntrance=false; onSite=0; return; }
            if (!HoldingEntrance && !Inside(transform.position)) return;
            bool arrived=false;
            foreach (var officer in patrol)
            {
                if (!officer.Ready || !officer.Pivot.gameObject.activeInHierarchy) continue;
                // An officer who was already inside can still take cover and respond.
                if (Inside(officer.Pivot.position)) { onSite=StandoffSeconds; break; }
                arrived|=(Floor(officer.Pivot.position)-layout.GuardPost).sqrMagnitude<100;
            }
            if (arrived) onSite+=dt;
            HoldingEntrance=onSite<StandoffSeconds;
        }

        bool AdvanceSquad(float dt,System.Span<bool> contact)
        {
            NoticeRemaining=Mathf.Max(0,NoticeRemaining-dt);
            if (Dispatch.Heat==Crime.None)
            {
                if (!LocalPatrol) return false;
                RefreshNavigation();
                for(int i=0;i<patrol.Length;i++)
                {
                    var cop=patrol[i];
                    if (!cop.Ready) continue;
                    cop.Patrol(layout,dt);
                    cop.WalkPatrol(this,Partner(i),dt);
                }
                return false;
            }

            bool wiped=true;
            foreach(var cop in patrol) if (!cop.Health.Incapacitated) { wiped=false; break; }
            if (wiped && !Dispatch.Replacement)
            {
                Dispatch.SquadCleared();
                ResetTactics();
            }
            bool arrived=Dispatch.OnScene;
            bool backup=Dispatch.Replacement;
            float previous=Dispatch.Remaining;
            // A pending wave has no actors to hit or leave behind if Heat expires.
            if (Dispatch.Replacement)
            {
                CoolDown(false,false,false,Mathf.Min(dt,previous));
                if (Dispatch.Heat==Crime.None) return false;
                Dispatch.Advance(dt);
                if (Dispatch.Replacement) return false;
                ReplaceWave(Dispatch.Requested);
            }
            else Dispatch.Advance(dt);
            if (!arrived && Dispatch.OnScene && radio.clip) radio.Play();
            if (Dispatch.Remaining>Officer.ApproachSeconds) return false;
            float step=dt-(backup ? previous : Mathf.Max(0,previous-Officer.ApproachSeconds));
            RefreshNavigation();

            bool confirmed=Dispatch.Pursued,visible=false,nearby=false,suspicious=false;
            var player=transform.parent.position;
            for(int i=0;i<patrol.Length;i++)
            {
                var officer=patrol[i];
                if (officer.Health.Incapacitated) continue;
                if (!officer.Pivot.gameObject.activeSelf) PlaceArrival(officer,i,backup);
                if (!officer.Pivot.gameObject.activeSelf) continue;
                officer.Observe(this,step,transform.position,Lethal && Dispatch.Pursued);
                confirmed|=officer.Vision.Confirmed;
                visible|=officer.SeesPlayer;
                suspicious|=officer.Vision.Suspicion>0;
                contact[i]=officer.InArrestRadius(player);
                nearby|=contact[i];
            }
            confirmed|=nearby;
            if (!Royale) contact=contact.Slice(0,patrol.Length);
            UpdateEntrance(step,visible);
            if (HoldingEntrance)
            {
                for (int i=0;i<patrol.Length;i++)
                {
                    if (!patrol[i].Ready) continue;
                    float side=(i%2==0 ? 1 : -1)*(1.75f+i/2);
                    patrol[i].Order(Duty.Contain,new Vector3(side,0,layout.GuardPost.z-.7f));
                }
            }
            else Coordinate(confirmed,visible || nearby,dt,contact);
            if (Lethal) AdvancePistols(step,confirmed);
            if (!Lethal || Royale) AdvanceTaser(confirmed,Royale ? dt : step);
            for(int i=0;i<patrol.Length;i++)
            {
                var officer=patrol[i];
                if (officer.Health.Incapacitated || !officer.Pivot.gameObject.activeSelf) continue;
                officer.Advance(step,this,Partner(i),confirmed);
                contact[i]=!HoldingEntrance && !Lethal && officer.InArrestRadius(player);
            }
            Arrest.Advance(contact,Royale ? dt : step);
            CoolDown(confirmed,visible || nearby,suspicious,dt-Mathf.Min(previous,dt));
            return true;
        }

        void CoolDown(bool confirmed,bool visible,bool suspicious,float dt)
        {
            var before=Dispatch.Heat;
            var incident=Dispatch.Peak;
            if (CityShop && city.AtReportedShop(city.CityPoint(transform.position))) suspicious=true;
            bool cleared=Dispatch.UpdatePursuit(confirmed,visible,Arrest.PoliceContact,CityShop ? dt*CityPursuit.CoolingRate(before) : dt,suspicious || HoldingEntrance || soundPause>0);
            soundPause=Mathf.Max(0,soundPause-dt);
            if (before==Dispatch.Heat) return;
            if (!cleared)
            {
                if (PoliceDispatch.UsesFirearms(before) && !Lethal)
                {
                    fireControl.Reset();
                    foreach(var cop in patrol) if (!cop.Health.Incapacitated) cop.EquipPistol(false);
                }
                if (radio.clip) radio.Play();
                return;
            }
            if (CityShop) city.EndIncident(incident);
            else if (System.Array.TrueForAll(patrol,cop=>cop.Health.Incapacitated)) ReplaceWave(PatrolSize);
            Announce("HEAT CLEARED",heatCleared,4f);
            if (!CityShop)
            {
                foreach (var witness in Witnesses) witness.EndIncident(incident);
                ResetTactics();
            }
            foreach(var cop in patrol)
                if (!cop.Health.Incapacitated && cop.Pivot.gameObject.activeSelf)
                {
                    cop.StandDown();
                    cop.Withdrawing=CityShop;
                }
        }

        void ResetTactics()
        {
            HoldingEntrance=false;
            onSite=0;
            if (Taser.Owner!=SecuritySlot) StopTaser();
            if (!GuardHostile) Status.Advance(float.MaxValue);
            tactics?.Reset();
            fireControl.Reset();
            observedLastStep=false;
            sourcePriority=soundPause=0;
            observedMotion=default;
            lastSeen=lead=default;
            playerLead=false;
            reportCooldown=leadTime=0;
            for(int i=0;i<patrol.Length;i++) Arrest.Interrupt(i);
        }

        Officer Partner(int i)
        {
            int other=(i+1)%patrol.Length;
            for(int j=1;j<patrol.Length;j++)
            {
                int k=(i+j)%patrol.Length;
                if (!patrol[k].Health.Incapacitated) return patrol[k];
            }
            return patrol[other];
        }

        readonly System.Collections.Generic.Queue<Officer> fallen=new();
        internal System.Collections.Generic.Queue<Officer>.Enumerator FallenOfficers() => fallen.GetEnumerator();
        void ReplaceWave(int count)
        {
            var old=patrol;
            foreach(var cop in old)
            {
                foreach(var part in cop.Parts) part.SetPropertyBlock(null);
                fallen.Enqueue(cop);
            }
            while(fallen.Count>8) Destroy(fallen.Dequeue().Pivot.gameObject);
            patrol=new Officer[count];
            teamGuns=new CopPistol[count];
            if (!Royale) Arrest=new ArrestMeter(count);
            fireControl.Reset();
            for(int i=0;i<count;i++)
            {
                var template=old[i%old.Length];
                var fresh=new Officer(root,template.Female,i,Arrest);
                for(int j=0;j<fresh.Parts.Length;j++) fresh.Parts[j].sharedMaterials=template.Parts[j].sharedMaterials;
                fresh.EquipPistol(Lethal);
                fresh.Pivot.gameObject.SetActive(false);
                patrol[i]=fresh;
            }
            RefreshResponders();
        }

        // The controller blocks player motion, so do not let scripted motion push back through it.
        static Vector3 AvoidPlayer(Vector3 pos,Vector3 delta,Vector3 player)
        {
            var gap=player-pos;
            float distance=gap.magnitude;
            if (distance<.001f) return delta;
            var normal=gap/distance;
            float excess=Vector3.Dot(delta,normal)-Mathf.Max(0,distance-.68f);
            return excess>0 ? delta-normal*excess : delta;
        }

        internal sealed partial class Officer
        {
            internal const float ApproachSeconds=3;
            internal readonly Transform Pivot,Head;
            internal readonly BoxCollider Body;
            readonly Transform hips;
            readonly Transform[] thighs=new Transform[2],shins=new Transform[2],arms=new Transform[2];
            readonly float side;
            internal readonly ActorVision Vision=new();
            internal readonly ActorSounds Voice;
            internal ActorHealth Health { get; }=new();
            internal readonly Transform Torso;
            internal readonly Transform[] Limbs=new Transform[8];
            internal readonly MeshRenderer[] Parts;
            internal float Flash;
            internal readonly ActorProfiles.Patrol Profile=ActorProfiles.Load().patrol;
            internal readonly PursuitChoice Choice=new();
            float elapsed,repath;
            int routeVersion;
            Vector3 waypoint;
            internal bool SeesPlayer { get; private set; }
            Footsteps steps;

            internal readonly bool Female;

            readonly bool guardRole;
            public Officer(Transform parent,bool female,int index,ArrestMeter arrest)
            {
                guardRole=index==SecuritySlot;
                Female=female;
                var prefab=Resources.Load<GameObject>(female ? "PatrolOfficerWoman" : "PatrolOfficer");
                Health.Damaged+=()=>arrest.Interrupt(index);
                side=index%2==0?-1:1;
                Pivot=new GameObject("Patrol officer").transform;
                Pivot.SetParent(parent,true);
                hips=new GameObject("Hips").transform;
                hips.SetParent(Pivot,false);
                var model=Object.Instantiate(prefab,hips,false).transform;
                if (model.Find("StunGun").position.z<model.Find("Uniform").position.z)
                    model.localRotation=Quaternion.Euler(0,180,0);

                Transform Joint(string name,Transform anchor)
                {
                    var mesh=model.Find(name);
                    var joint=new GameObject(name+" joint").transform;
                    joint.position=mesh.position;
                    joint.SetParent(anchor,true);
                    mesh.SetParent(joint,true);
                    return joint;
                }

                Torso=model.Find("Uniform");
                Weapon=model.Find("StunGun");
                Weapon.SetParent(Torso,true);
                weaponScale=Weapon.localScale;
                holster=Weapon.localPosition;
                holsterRotation=Weapon.localRotation;
                string variant=index%2==0?"A":"B",unused=index%2==0?"B":"A";
                foreach(string part in new[]{"Head","ForearmL","ForearmR"})
                    model.Find(part+unused).GetComponent<Renderer>().enabled=false;
                Head=Joint("Head"+variant,hips);
                Voice=new ActorSounds(Head.GetChild(0).gameObject,female);
                Voice.Listen(Vision);
                for(int i=0;i<2;i++)
                {
                    string k=i==0?"L":"R";
                    thighs[i]=Joint("Thigh"+k,hips);
                    shins[i]=Joint("Shin"+k,thighs[i]);
                    arms[i]=Joint("Sleeve"+k,hips);
                    var forearm=forearms[i]=Joint("Forearm"+k+variant,arms[i]);
                    forearm.localRotation=Quaternion.Euler(-32,0,0);
                    Limbs[i*4]=thighs[i].GetChild(0);
                    Limbs[i*4+1]=shins[i].GetChild(0);
                    Limbs[i*4+2]=arms[i].GetChild(0);
                    Limbs[i*4+3]=forearm.GetChild(0);
                }
                BuildPistol();
                Parts=Pivot.GetComponentsInChildren<MeshRenderer>();
                Body=Pivot.gameObject.AddComponent<BoxCollider>();
                Body.isTrigger=false;
                Body.center=Vector3.up*.93f;
                Body.size=new Vector3(.58f,1.86f,.39f);
            }

            internal void StandDown()
            {
                citySight=default;
                Vision.ResetSight();
                SeesPlayer=FacingTarget=false;
                EquipPistol(false);
                Recharge=raised=assisting=repath=scan=stalled=0;
                AimWeapon(false,default,0);
                Order(Duty.Patrol,Pivot.position);
                elapsed=Mathf.Max(elapsed,ApproachSeconds+.01f);
            }

            internal void WalkPatrol(Store shop,Officer partner,float dt)
            {
                elapsed+=dt;
                Pose(Execute(shop,partner,dt));
                if (Vision.Suspicion>0) Greeting=0;
                if (Greeting>0)
                {
                    Head.localRotation=Quaternion.Euler(18*Mathf.Abs(Mathf.Sin(Greeting*5.7f)),0,0);
                    Greeting=Mathf.Max(0,Greeting-dt);
                }
                AimWeapon(false,default,0);
            }

            internal void EndPursuit()
            {
                Order(Duty.Hold,Pivot.position);
                citySight=default;
                Vision.ResetSight();
                SeesPlayer=false;
                Health.Restore();
                foreach (var limb in Limbs) limb.GetComponent<MeshRenderer>().enabled=true;
                EquipPistol(false);
                Recharge=raised=0;
                AimWeapon(false,default,0);
                elapsed=repath=scan=assisting=Flash=0;
                searchStep=searchId=patrolStep=0;
                scan=stalled=0;
                Greeting=0;
                Inventory=null;
                foreach (var part in Parts) part.SetPropertyBlock(null);
                Pivot.gameObject.SetActive(false);
            }

            internal void Spawn(Vector3 position,bool ready=false)
            {
                Greeting=0;
                if (Inventory==null)
                {
                    Inventory=new Pockets(guardRole ? "SECURITY GUARD" : "COP");
                    if (guardRole) Inventory.Give(ItemDefinition.Change);
                    else Inventory.Grid.Receive(ItemInstance.BulletStack());
                }
                if (ready) elapsed=ApproachSeconds;
                Pivot.position=position;
                Pivot.rotation=Quaternion.LookRotation(-position);
                Pivot.gameObject.SetActive(true);
            }

            CitySight citySight;
            internal bool InView { get; private set; }
            internal void Observe(Store shop,float dt,Vector3 target,bool tracking=false)
            {
                float travel=Mathf.Clamp(ApproachSeconds-elapsed,0,dt);
                elapsed+=dt;
                if (travel>0)
                {
                    var goal=shop.layout.GuardPost+Vector3.right*(side*1.35f-1);
                    Follow(shop,goal,null,travel,.35f,4.25f);
                }
                if (elapsed<ApproachSeconds) return;
                SeesPlayer=ActorVision.CanSee(Head.position+Vector3.up*.18f,Head.forward,target,Body,null,shop.CityShop ? citySight.Range : tracking ? Mathf.Infinity : ActorVision.Range);
                InView=SeesPlayer;
                if (shop.CityShop) SeesPlayer=citySight.Track(SeesPlayer,tracking,Vector3.Distance(Eyes,target),dt);
                Vision.Advance(SeesPlayer,dt,Profile.noticeSeconds,Profile.alertSeconds);
            }

            float ApproachBlend => Mathf.Clamp01((ApproachSeconds-elapsed)*3);

            internal void Advance(float dt,Store shop,Officer other,bool alerted)
            {
                bool aiming=shop.Taser.Owner>=0 && shop.TaserActor(shop.Taser.Owner)==this;
                float run=ApproachBlend;
                if (Ready)
                {
                    if (alerted) Vision.Confirm(Profile.alertSeconds);
                    if (shop.CityShop) run=CityMove(shop,dt);
                    else if (Assignment==Duty.Contain || !shop.Lethal || !MoveToCover(shop,other,dt,out run))
                        run=Execute(shop,other,dt);
                }
                Pose(run);
                if (shop.Lethal && !shop.CityShop) CoverPose(dt);
                Moving=run>0;
                if (shop.Lethal && FacingTarget) Head.localRotation=Quaternion.identity;
                if (shop.Lethal && !Health.Disarmed) PistolPose(dt);
                else AimWeapon(aiming,shop.Taser.Target,dt);
                if (assisting>0)
                {
                    float angle=Mathf.Min(1,assisting*5);
                    hips.localPosition+=Vector3.down*(.12f*angle);
                    for(int i=0;i<2;i++) arms[i].localRotation=Quaternion.Euler(-48*angle,0,0);
                }
                if (!Pivot.gameObject.activeSelf) Pivot.gameObject.SetActive(true);
            }

            // Use feet for distance so crouching and the stun camera cannot change the radius.
            internal bool InArrestRadius(Vector3 player)
            {
                if (!Ready || (Pivot.position-player).sqrMagnitude>ArrestMeter.Range*ArrestMeter.Range) return false;
                var height=Vector3.up*.95f;
                return !Physics.Linecast(player+height,Pivot.position+height,out var hit,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.collider==Body;
            }

            void Pose(float run)
            {
                float stride=elapsed*12;
                hips.localPosition=Vector3.up*(run*(.055f*Mathf.Abs(Mathf.Sin(stride))-.04f)+.005f*Mathf.Sin(elapsed*3));
                Head.localRotation=Quaternion.Euler(0,(1-run)*13*Mathf.Sin(elapsed*1.3f),0);
                for(int i=0;i<2;i++)
                {
                    float phase=stride+i*Mathf.PI;
                    float swing=Mathf.Sin(phase)*run;
                    thighs[i].localRotation=Quaternion.Euler(36*swing-12*run,0,0);
                    shins[i].localRotation=Quaternion.Euler(53*run*Mathf.Max(0,-Mathf.Cos(phase)),0,0);
                    arms[i].localRotation=Quaternion.Euler(10-34*swing,0,0);
                }
            }

            float Follow(Store shop,Vector3 target,Officer other,float dt,float stop,float speed)
            {
                var map=shop.map;
                var pos=Pivot.position;
                target.y=0;
                repath-=dt;
                if (repath<=0 || routeVersion!=map.Version || (pos!=waypoint && (pos-waypoint).sqrMagnitude<.0025f))
                {
                    routeVersion=map.Version;
                    waypoint=map.Next(pos,target);
                    repath=.1f;
                }
                var direction=waypoint-pos;
                if (direction.sqrMagnitude<.00001f) return 0;
                if (!shop.Lethal || !FacingTarget)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(direction),650*dt);
                float travel=shop.TravelDistance(speed,dt,Health);
                if (map.Clear(pos,target)) travel=Mathf.Min(travel,Mathf.Max(0,Vector3.Distance(pos,target)-stop));
                var delta=Vector3.ClampMagnitude(direction,travel);
                foreach(var peer in shop.Responders)
                {
                    if (peer==this || peer.Health.Incapacitated || !peer.Pivot.gameObject.activeSelf) continue;
                    var gap=peer.Pivot.position-pos;
                    // Let partners run shoulder to shoulder. Yield only the component
                    // that would close the gap, and never slide into a wall.
                    if ((gap-delta).sqrMagnitude<.62f*.62f && Vector3.Dot(delta,gap)>0)
                    {
                        var tangent=Vector3.ProjectOnPlane(delta,gap);
                        if (tangent.sqrMagnitude<.01f*delta.sqrMagnitude || !map.Clear(pos,pos+tangent)) return 0;
                        delta=tangent;
                    }
                }
                delta=AvoidPlayer(pos,delta,Floor(shop.transform.position));
                if (delta.sqrMagnitude<.000001f || !map.Clear(pos,pos+delta)) return 0;
                // Test the actual step after avoidance, including a stale path or a search.
                if (guardRole && !shop.Inside(pos+delta) || Assignment==Duty.Contain && !shop.Inside(pos) && shop.Inside(pos+delta)) { repath=0; return 0; }
                Pivot.position+=delta;
                steps.Advance(Pivot,delta,.97f,true);
                return delta.sqrMagnitude>.00001f?1:0;
            }
        }
    }
}
