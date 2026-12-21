using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal readonly PoliceDispatch Dispatch=new PoliceDispatch();
        internal readonly ArrestMeter Arrest=new();
        PursuitMap map;
        Vector3 lastSeen;
        internal readonly Officer[] patrol=new Officer[2];
        internal string DispatchNotice { get; private set; }
        internal float NoticeRemaining { get; private set; }
        AudioSource radio, heatSiren, heatCleared;
        AudioClip chirp;

        void SetUpPolice()
        {
            tactics=new CopTactics(layout);
            var prefab=Resources.Load<GameObject>("PatrolOfficer");
            for(int i=0;i<patrol.Length;i++) patrol[i]=new Officer(root,prefab,i);
            heatSiren=SpatialSound.Attach(gameObject,"Audio/HeatSiren");
            heatSiren.spatialBlend=0;
            heatCleared=SpatialSound.Attach(gameObject,"Audio/HeatCleared");
            heatCleared.spatialBlend=0;
            radio=SpatialSound.Attach(gameObject);
            radio.spatialBlend=0;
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

        internal bool ExitBlocked => Dispatch.Pursued || Arrest.Progress>0;

        void ReportCrime(Crime crime)
        {
            bool first=Dispatch.Heat==Crime.None;
            if (!Dispatch.Report(crime)) return;
            Announce(first?"COPS DISPATCHED":"HEAT INCREASED",heatSiren);
            foreach(var w in Witnesses) w.Call.Acknowledge(crime);
        }

        void ObserveCrime(Vector3 point,Crime crime,Collider subject)
        {
            if (crime<=Dispatch.Heat) return;
            foreach(var officer in patrol)
                if (!officer.Health.Dead && officer.Pivot.gameObject.activeInHierarchy &&
                    ActorVision.CanSee(officer.Head.position+Vector3.up*.18f,officer.Head.forward,point,officer.Body,subject))
                {
                    ReportCrime(crime);
                    return;
                }
        }

        void AdvancePolice(float dt)
        {
            NoticeRemaining=Mathf.Max(0,NoticeRemaining-dt);
            bool arrived=Dispatch.OnScene;
            float previous=Dispatch.Remaining;
            Dispatch.Advance(dt);
            if (!arrived && Dispatch.OnScene) Announce("COPS ON SCENE",radio);
            if (Dispatch.Remaining>Officer.ApproachSeconds || Dispatch.Requested==0) return;
            float step=dt-Mathf.Max(0,previous-Officer.ApproachSeconds);
            map??=new PursuitMap(layout.Grid,root,staffDoor,safeDoor,Witnesses);
            map.RefreshDoors();
            int close=0;
            // Resolve every sight line before moving anyone so patrol order never
            // delays an alert. Suspicion stays individual until a cop confirms.
            bool confirmed=Dispatch.Pursued,visible=false;
            for(int i=0;i<Dispatch.Requested;i++)
            {
                var officer=patrol[i];
                if (officer.Health.Dead) continue;
                officer.Observe(layout,step,transform.position);
                confirmed|=officer.Vision.Confirmed;
                visible|=officer.SeesPlayer;
            }
            Coordinate(confirmed,visible,dt);
            for(int i=0;i<Dispatch.Requested;i++)
            {
                var officer=patrol[i];
                if (!officer.Health.Dead && officer.Advance(step,this,patrol[1-i],confirmed)) close++;
            }
            Arrest.Advance(close,dt);
            if (Dispatch.UpdatePursuit(confirmed,visible,close>0,dt))
            {
                leadTime=0;
                Announce("HEAT CLEARED",heatCleared,4f);
                RetireResponse();
                return;
            }
        }

        void RetireResponse()
        {
            tactics.Reset();
            lastSeen=lead=default;
            playerLead=false;
            reportCooldown=leadTime=0;
            for (int i=0;i<patrol.Length;i++)
            {
                var old=patrol[i];
                if (old.Health.Dead)
                {
                    // Leave the fallen model in the scene. Reuse the shop's painted materials.
                    var fresh=new Officer(root,Resources.Load<GameObject>("PatrolOfficer"),i);
                    for (int part=0;part<old.Parts.Length;part++)
                    {
                        old.Parts[part].SetPropertyBlock(null);
                        fresh.Parts[part].sharedMaterials=old.Parts[part].sharedMaterials;
                    }
                    patrol[i]=fresh;
                }
                patrol[i].EndPursuit();
            }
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
            internal ActorHealth Health { get; private set; }=new();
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

            public Officer(Transform parent,GameObject prefab,int index)
            {
                Vision.Alerted+=SpatialSound.PlayAlert;
                side=index==0?-1:1;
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
                model.Find("StunGun").SetParent(Torso,true);
                string variant=index==0?"A":"B",unused=index==0?"B":"A";
                foreach(string part in new[]{"Head","ForearmL","ForearmR"})
                    model.Find(part+unused).GetComponent<Renderer>().enabled=false;
                Head=Joint("Head"+variant,hips);
                for(int i=0;i<2;i++)
                {
                    string k=i==0?"L":"R";
                    thighs[i]=Joint("Thigh"+k,hips);
                    shins[i]=Joint("Shin"+k,thighs[i]);
                    arms[i]=Joint("Sleeve"+k,hips);
                    var forearm=Joint("Forearm"+k+variant,arms[i]);
                    forearm.localRotation=Quaternion.Euler(-32,0,0);
                    Limbs[i*4]=thighs[i].GetChild(0);
                    Limbs[i*4+1]=shins[i].GetChild(0);
                    Limbs[i*4+2]=arms[i].GetChild(0);
                    Limbs[i*4+3]=forearm.GetChild(0);
                }
                Parts=Pivot.GetComponentsInChildren<MeshRenderer>();
                Body=Pivot.gameObject.AddComponent<BoxCollider>();
                Body.isTrigger=true;
                Body.center=Vector3.up*.93f;
                Body.size=new Vector3(.58f,1.86f,.39f);
            }

            internal void EndPursuit()
            {
                Order(Duty.Hold,Pivot.position);
                Vision.ResetSight();
                SeesPlayer=false;
                elapsed=repath=scan=assisting=Flash=0;
                searchStep=searchId=0;
                Health=new ActorHealth();
                foreach (var part in Parts) part.SetPropertyBlock(null);
                Pivot.gameObject.SetActive(false);
            }

            internal void Observe(PursuitLayout layout,float dt,Vector3 target)
            {
                elapsed+=dt;
                if (elapsed-dt<=ApproachSeconds)
                {
                    Pivot.position=layout.Arrival(side,elapsed/ApproachSeconds);
                    Pivot.rotation=Quaternion.Euler(0,-side*Mathf.Lerp(37,90,ApproachBlend),0);
                }
                if (elapsed<ApproachSeconds) return;
                SeesPlayer=ActorVision.CanSee(Head.position+Vector3.up*.18f,Head.forward,target,Body);
                Vision.Advance(SeesPlayer,dt,Profile.noticeSeconds,Profile.alertSeconds);
            }

            float ApproachBlend => Mathf.Clamp01((ApproachSeconds-elapsed)*3);

            internal bool Advance(float dt,Store shop,Officer other,bool alerted)
            {
                float run=ApproachBlend;
                if (Ready)
                {
                    if (alerted) Vision.Confirm(Profile.alertSeconds);
                    run=Execute(shop,other,dt);
                }
                Pose(run);
                if (assisting>0)
                {
                    float angle=Mathf.Min(1,assisting*5);
                    hips.localPosition+=Vector3.down*(.12f*angle);
                    for(int i=0;i<2;i++) arms[i].localRotation=Quaternion.Euler(-48*angle,0,0);
                }
                if (!Pivot.gameObject.activeSelf) Pivot.gameObject.SetActive(true);
                if (!Vision.Confirmed || !SeesPlayer) return false;
                var chest=shop.transform.position-Vector3.up*.45f;
                var reach=Pivot.position+Vector3.up*.95f;
                return (chest-reach).sqrMagnitude<=ArrestMeter.Range*ArrestMeter.Range &&
                    !Physics.Linecast(chest,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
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

            float Follow(PursuitMap map,Vector3 target,Officer other,float dt,float stop,float speed)
            {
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
                Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(direction),650*dt);
                float travel=speed*dt;
                if (map.Clear(pos,target)) travel=Mathf.Min(travel,Mathf.Max(0,Vector3.Distance(pos,target)-stop));
                var delta=Vector3.ClampMagnitude(direction,travel);
                if (!other.Health.Dead && other.Pivot.gameObject.activeSelf)
                {
                    var gap=other.Pivot.position-pos;
                    // Let partners run shoulder to shoulder. Yield only the component
                    // that would close the gap, and never slide into a wall.
                    if ((gap-delta).sqrMagnitude<.62f*.62f && Vector3.Dot(delta,gap)>0)
                    {
                        var tangent=Vector3.ProjectOnPlane(delta,gap);
                        if (tangent.sqrMagnitude<.01f*delta.sqrMagnitude || !map.Clear(pos,pos+tangent)) return 0;
                        delta=tangent;
                    }
                }
                Pivot.position+=delta;
                steps.Advance(Pivot,delta,.97f,true);
                return delta.sqrMagnitude>.00001f?1:0;
            }
        }
    }
}
