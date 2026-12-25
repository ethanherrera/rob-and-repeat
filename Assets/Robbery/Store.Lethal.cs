using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        bool Lethal => PoliceDispatch.UsesFirearms(Dispatch.Heat);
        Robbery targetPlayer;
        readonly CopFireControl fireControl=new();
        CopPistol[] teamGuns=new CopPistol[PatrolSize];

        void ArmPatrol()
        {
            fireControl.Reset();
            StopTaser();
            Status.Advance(float.MaxValue);
            for (int i=0;i<patrol.Length;i++)
            {
                Arrest.Interrupt(i);
                if (!patrol[i].Health.Incapacitated) patrol[i].EquipPistol(true);
            }
        }

        void AdvancePistols(float dt,bool confirmed)
        {
            if (!suspect) suspect=GetComponentInParent<CharacterController>();
            if (!targetPlayer) targetPlayer=GetComponent<Robbery>();
            if (!suspect || !targetPlayer || targetPlayer.Health==0) return;
            var center=suspect.transform.TransformPoint(suspect.center);
            var target=center+Vector3.up*(suspect.height*.15f);
            System.Span<bool> eligible=stackalloc bool[patrol.Length];
            for (int i=0;i<patrol.Length;i++)
            {
                var cop=patrol[i];
                teamGuns[i]=cop.Gun;
                eligible[i]=false;
                if (!cop.Ready || cop.Health.Disarmed) continue;
                cop.pressure.Advance(dt);
                var origin=cop.Pivot.position+Vector3.up*1.46f;
                cop.FacingTarget=confirmed && cop.SeesPlayer && (!CityShop || !cop.Withdrawing && city.Pursuit.Rank(i)>=0);
                var aim=target;
                bool clear=false;
                if (cop.FacingTarget)
                {
                    // A counter can hide the chest while leaving the upper body exposed.
                    clear=ClearShot(cop,origin,aim);
                    if (!clear)
                    {
                        aim=center+Vector3.up*(suspect.height*.34f);
                        clear=ClearShot(cop,origin,aim);
                    }
                }
                cop.Aim.Observe(aim,clear,dt);
                if (cop.FacingTarget)
                {
                    cop.FacingPoint=aim;
                    cop.AimPoint=clear ? cop.Aim.Point : aim;
                }
                eligible[i]=clear && !cop.Retreating && !cop.pressure.Pinned && cop.duck<.02f;
            }
            int shooter=fireControl.Step(teamGuns,eligible,dt);
            if (shooter<0) return;
            var officer=patrol[shooter];
            var muzzle=officer.Pivot.position+Vector3.up*1.46f;
            var point=officer.Aim.Shot(muzzle,officer.Moving);
            officer.AimPoint=point;
            officer.Recoil=.15f;
            ResolveNpcShot(muzzle,point,center,officer);
            if (targetPlayer.Health>0 && officer.Gun.State==CopPistol.Phase.Reload)
            {
                officer.ReloadAudio.Play();
                officer.SeekCover=true;
            }
        }

        // Every NPC uses the same player capsule, cover, glass and spatial near-miss rules.
        void ResolveNpcShot(Vector3 muzzle,Vector3 point,Vector3 center,ICombatant shooter)
        {
            SpatialSound.PlayAt(Cue.PistolShot,muzzle);
            EmitSound(SoundEvent.CopGunshot,muzzle);
            var ray=new Ray(muzzle,point-muzzle);
            float entry=CopAim.Entry(ray,center,suspect.radius,suspect.height);
            bool blocked=CombatTrace(shooter,muzzle,point,out var hit);
            float stop=blocked ? hit.distance : float.PositiveInfinity;
            ShatterAlong(ray,Mathf.Min(entry,stop));
            if (float.IsPositiveInfinity(entry) && NearMiss(ray,center,suspect.radius,suspect.height,stop,out float pass))
                StartCoroutine(FlyBy(ray,pass,stop));
            if (entry<stop)
                targetPlayer.TakeDamage(CopPistol.Damage,muzzle);
            else if (blocked && OfficerAt(hit.collider)==null &&
                BodyOwner(hit.collider)==null && !BreakGlass(hit,point-muzzle))
                SurfaceImpact(hit);
        }

        // Closest point on the upright capsule axis. Require the shot to actually pass it.
        internal static bool NearMiss(Ray ray,Vector3 center,float radius,float height,float stop,out float pass)
        {
            var d=ray.direction;
            var offset=center-ray.origin;
            float horizontal=d.x*d.x+d.z*d.z;
            float t=horizontal>1e-6f ? (offset.x*d.x+offset.z*d.z)/horizontal : Vector3.Dot(offset,d);
            float half=Mathf.Max(0,height*.5f-radius);
            var axis=center+Vector3.up*Mathf.Clamp(t*d.y-offset.y,-half,half);
            pass=Vector3.Dot(axis-ray.origin,d);
            if (pass<=0 || pass>=stop) return false;
            float gap=Vector3.Distance(ray.GetPoint(pass),axis)-radius;
            return gap>0 && gap<=.5f;
        }

        internal static System.Collections.IEnumerator FlyBy(Ray ray,float pass,float stop)
        {
            // Skip the recording's silent lead. Its loudest burst crosses the player at 150 ms.
            var source=SpatialSound.PlayAt(Cue.BulletWhiz,ray.GetPoint(Mathf.Max(0,pass-1)));
            if (!source) yield break;
            source.time=.1f;
            while (source && source.isPlaying)
            {
                float travel=Mathf.Min(3f,(source.time-.15f)*20f);
                source.transform.position=ray.GetPoint(Mathf.Clamp(pass+travel,0,stop));
                if (travel>=3f || pass+travel>=stop) yield break;
                yield return null;
            }
        }

        // Both aim points are inside the current capsule. CharacterController.Move can
        // leave its physics proxy behind until the next fixed step. Only nearer cover counts.
        bool ClearShot(Officer cop,Vector3 origin,Vector3 point) =>
            !CombatTrace(cop,origin,point,out var hit) || hit.distance>=(point-origin).magnitude;

        // Share player hitscan filtering, including solid tray triggers. Civilians block fire.
        bool CombatTrace(ICombatant shooter,Vector3 origin,Vector3 point,out RaycastHit hit,StrikeKind kind=StrikeKind.Bullet)
        {
            var ray=new Ray(origin,point-origin);
            float distance=FirstSurface(ray,kind,out bool found,out _,out hit,shooter);
            foreach (var w in Witnesses)
                if (w!=shooter && !w.Gone && !w.Health.Incapacitated && w.Body.Raycast(ray,out var body,distance))
                { hit=body; distance=body.distance; found=true; }
            return found;
        }

        internal sealed partial class Officer
        {
            internal readonly CopPistol Gun=new();
            internal CopAim Aim;
            internal Vector3 AimPoint,FacingPoint;
            internal bool Moving,SeekCover,FacingTarget;
            readonly Transform[] forearms=new Transform[2];
            readonly Vector3[] shoulderRest=new Vector3[2];
            static readonly Vector3 PistolForearmScale=new(.82f,1,.82f);
            internal float Recoil;
            internal AudioSource ReloadAudio;
            Transform pistol,grip;
            GameObject freshMagazine,muzzleFlash;
            AnimationClip fire,reload;
            Vector3 gripRest;
            Quaternion restRotation;
            float coverTime;
            internal bool Retreating => coverTime>0;

            internal bool Reserves(Vector3 point)
            {
                if (!Ready) return false;
                if ((Pivot.position-point).sqrMagnitude<1) return true;
                if (coverTime>0 || peekTime>0) return (cover-point).sqrMagnitude<1 ||
                    hasPeek && (peekPoint-point).sqrMagnitude<1;
                return Assignment is Duty.Guard or Duty.Flank && (Destination-point).sqrMagnitude<1;
            }
            Vector3 cover;

            void BuildPistol()
            {
                for (int i=0;i<2;i++) shoulderRest[i]=arms[i].localPosition;
                var asset=WeaponLoadout.PistolModel;
                var model=Object.Instantiate(Resources.Load<GameObject>(asset),Torso,false);
                pistol=model.transform;
                WeaponLoadout.PrepareAnimatedWeapon(model);
                grip=pistol.Find("Grip");
                freshMagazine=grip.Find("FreshMagazine").gameObject;
                muzzleFlash=grip.Find("MuzzleFlash").gameObject;
                pistol.Find("ProjectileFX").GetComponent<Renderer>().enabled=false;
                pistol.Find("CasingFX").GetComponent<Renderer>().enabled=false;
                gripRest=grip.localPosition;
                restRotation=grip.localRotation;
                foreach (var clip in Resources.LoadAll<AnimationClip>(asset))
                {
                    if (clip.name=="Fire") fire=clip;
                    if (clip.name=="ReloadPartial") reload=clip;
                }
                ReloadAudio=SpatialSound.Attach(Pivot.gameObject,Cue.PistolReload);
                Health.Damaged+=OnOfficerHit;
            }

            void OnOfficerHit()
            {
                if (Health.Disarmed)
                {
                    Gun.Interrupt();
                    ReloadAudio.Stop();
                    FacingTarget=false;
                    raised=0;
                    Weapon.gameObject.SetActive(false);
                    pistol.gameObject.SetActive(false);
                    return;
                }
                if (!pistol.gameObject.activeSelf) return;
                Gun.Interrupt();
                if (!Health.Incapacitated) Pressure(.68f);
                SeekCover=true;
                if (!Health.Incapacitated) return;
                ReloadAudio.Stop();
                pistol.gameObject.SetActive(false);
            }

            internal void EquipPistol(bool enabled)
            {
                Weapon.gameObject.SetActive(!enabled && !Health.Disarmed);
                pistol.gameObject.SetActive(enabled && !Health.Disarmed);
                ReloadAudio.Stop();
                Gun.Reset(0);
                Aim=default;
                Recoil=coverTime=raised=duck=peekTime=0;
                pressure=default;
                partnerLost=lowCover=hasPeek=false;
                tucked=false;
                hips.localRotation=Quaternion.identity;
                if (Body) SetBodyHeight(1.86f);
                Moving=SeekCover=FacingTarget=false;
                for (int i=0;i<2;i++)
                {
                    arms[i].localPosition=shoulderRest[i];
                    forearms[i].localRotation=Quaternion.Euler(-32,0,0);
                    forearms[i].localScale=enabled ? PistolForearmScale : Vector3.one;
                }
                if (enabled && !Health.Disarmed) PistolPose(0);
            }

            void PistolPose(float dt)
            {
                bool loading=Gun.State==CopPistol.Phase.Reload;
                float cycle=loading ? Mathf.Sin(Mathf.PI*Gun.Progress) : 0;
                var direction=AimPoint-(Pivot.position+Vector3.up*1.46f);
                var flat=Vector3.ProjectOnPlane(direction,Vector3.up);
                // Torso follows the visible target. Only the hands follow lag and dispersion.
                var facing=Vector3.ProjectOnPlane(FacingPoint-Pivot.position,Vector3.up);
                if (FacingTarget && facing.sqrMagnitude>.001f)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(facing),dt*540);
                float yaw=FacingTarget ? Mathf.Clamp(Vector3.SignedAngle(Pivot.forward,flat,Vector3.up),-35,35) : 0;
                // Keep the sights up between bursts. Navigation controls the feet, not the grip.
                raised=Mathf.MoveTowards(raised,FacingTarget && !loading ? 1 : 0,dt*4);
                float pitch=Mathf.Atan2(direction.y,flat.magnitude)*Mathf.Rad2Deg;
                float kick=Mathf.Clamp01(Recoil/.15f);
                float angle=Mathf.Lerp(27,-pitch,raised)-kick*kick*9-cycle*37;
                // Bring the shoulders forward with the draw. Keep the grip within
                // reach of both arms as the muzzle tracks above and below eye level.
                var pose=Pivot.rotation*Quaternion.Euler(angle,yaw,cycle*36);
                var ready=hips.TransformPoint(new Vector3(0,1.17f+.07f*cycle,.345f-.08f*cycle));
                var sight=hips.TransformPoint(new Vector3(.012f,1.565f,0))+
                    pose*Vector3.forward*(.65f-.035f*kick);
                var hand=Vector3.Lerp(ready,sight,raised);
                var clip=loading ? reload : fire;
                float phase=loading ? Gun.Progress : Recoil>0 ? Mathf.Clamp01(1-Recoil/.15f+.1f) : 0;
                if (clip) clip.SampleAnimation(pistol.gameObject,phase*clip.length);
                grip.SetLocalPositionAndRotation(gripRest,restRotation);
                freshMagazine.SetActive(loading);
                muzzleFlash.SetActive(Recoil>.08f);
                pistol.localScale=Vector3.one*1.53f;
                pistol.rotation=pose*Quaternion.Euler(0,-90,0)*Quaternion.Euler(-90,0,0);
                // A steep pitch or turn can put the far hand beyond reach. Pull the
                // whole weapon in rather than separating either glove from the grip.
                System.Span<Vector3> offsets=stackalloc Vector3[2];
                for (int i=0;i<2;i++)
                {
                    float side=Mathf.Sign(shoulderRest[i].x);
                    arms[i].localPosition=shoulderRest[i]+new Vector3(-side*.044f,.067f,.091f)*raised;
                    offsets[i]=pose*(side>0 ? new Vector3(.035f,-.047f,-.026f)
                        : new Vector3(-.047f,-.069f-.16f*cycle,-.012f-.085f*cycle));
                    var center=arms[i].position-offsets[i];
                    float reach=forearms[i].localPosition.magnitude+PalmOffset(i).magnitude-.004f;
                    hand=center+Vector3.ClampMagnitude(hand-center,reach);
                }
                pistol.position+=hand-grip.position;
                for (int i=0;i<2;i++) ReachGrip(i,hand+offsets[i]);
                Recoil=Mathf.Max(0,Recoil-dt);
            }

            Vector3 PalmOffset(int index) => Vector3.Scale(
                new Vector3(.003f*Mathf.Sign(shoulderRest[index].x),-.315f,.06f),forearms[index].localScale);

            // Solve each two-piece arm from the shoulder to the glove center. Bend the
            // elbow down and out, keeping the mesh's authored wrist offset in the solve.
            void ReachGrip(int index,Vector3 goal)
            {
                var shoulder=arms[index];
                var elbow=forearms[index];
                float sign=Mathf.Sign(shoulder.localPosition.x);
                var palm=PalmOffset(index);
                float upper=elbow.localPosition.magnitude, lower=palm.magnitude;
                var axis=(goal-shoulder.position).normalized;
                float distance=Mathf.Clamp(Vector3.Distance(goal,shoulder.position),.1f,upper+lower-.001f);
                float along=(upper*upper-lower*lower+distance*distance)/(2*distance);
                float bend=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                var pole=Vector3.ProjectOnPlane(Pivot.right*(sign*.38f)-Vector3.up,axis).normalized;
                var upperDir=axis*along+pole*bend;
                shoulder.rotation=Quaternion.FromToRotation(Pivot.rotation*elbow.localPosition,upperDir)*Pivot.rotation;
                elbow.rotation=Quaternion.FromToRotation(Pivot.rotation*palm,goal-elbow.position)*Pivot.rotation;
            }

            bool CanPeek(Store shop,Vector3 from,Vector3 point)
            {
                if (!shop.map.Clear(from,point)) return false;
                var eye=point+Vector3.up*1.46f;
                var target=shop.lastSeen+Vector3.up*1.2f;
                return !Physics.Linecast(eye,target,out var hit,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) || hit.collider==shop.suspect || hit.collider==Body;
            }

            // Only score routes on a reaction, never on every animation frame.
            void ChooseCover(Store shop,Officer partner)
            {
                var pos=Pivot.position;
                float best=float.PositiveInfinity;
                bool injured=Wounded;
                void Consider(Vector3 p,bool low)
                {
                    if (partner.Reserves(p) || !shop.map.Clear(pos,p)) return;
                    var threat=shop.lastSeen+Vector3.up*1.2f;
                    if (!Physics.Linecast(p+Vector3.up*(low ? .96f : 1.32f),threat,out var hit,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                        hit.collider==Body || hit.collider==partner.Body || hit.collider==shop.suspect ||
                        shop.BodyOwner(hit.collider)!=null) return;
                    if (low && !hit.collider.TryGetComponent<CoverSurface>(out _)) return;
                    var tangent=Vector3.Cross(Vector3.up,shop.lastSeen-p).normalized*.85f;
                    var lane=p;
                    bool peek=low && CanPeek(shop,p,p);
                    if (!peek && !partner.Reserves(p+tangent) && CanPeek(shop,p,p+tangent))
                    { lane=p+tangent; peek=true; }
                    if (!peek && !partner.Reserves(p-tangent) && CanPeek(shop,p,p-tangent))
                    { lane=p-tangent; peek=true; }
                    float gain=Vector3.Distance(p,shop.lastSeen)-Vector3.Distance(pos,shop.lastSeen);
                    float cost=(pos-p).sqrMagnitude+(peek ? 0 : 8)-(injured ? 3 : .25f)*gain;
                    if (cost>=best) return;
                    best=cost;
                    cover=p;
                    lowCover=low;
                    peekPoint=lane;
                    hasPeek=peek;
                }
                foreach (var surface in CoverSurface.Active)
                    if (surface.TryApproach(Pivot.gameObject.scene,pos,out var face)) Consider(face,true);
                for (int i=0;i<16;i++)
                    Consider(pos+Quaternion.Euler(0,i*45,0)*Vector3.forward*(i<8 ? 1.6f : 3.2f),false);
                if (float.IsPositiveInfinity(best) && injured)
                {
                    // In the open, give ground briefly rather than rushing the shooter.
                    var back=pos+(pos-shop.lastSeen).normalized*1.6f;
                    if (shop.map.Clear(pos,back) && !partner.Reserves(back))
                    {
                        cover=back;
                        lowCover=hasPeek=false;
                        best=0;
                    }
                }
                if (float.IsPositiveInfinity(best)) return;
                coverTime=injured ? 1.35f : .72f;
                travelBudget=1.8f;
                repath=peekTime=0;
            }

            Vector3 peekPoint;
            float travelBudget,peekTime;
            internal float duck;
            bool lowCover,hasPeek,tucked;

            internal bool MoveToCover(Store shop,Officer partner,float dt,out float run)
            {
                run=0;
                tucked=false;
                if (SeekCover)
                {
                    SeekCover=false;
                    if (coverTime<=0 && (shop.Dispatch.Pursued || SeesPlayer)) ChooseCover(shop,partner);
                }
                if (coverTime>0)
                {
                    if (partner.Reserves(cover) || !shop.map.Clear(Pivot.position,cover) ||
                        (travelBudget-=dt)<=0 && (Pivot.position-cover).sqrMagnitude>.04f)
                    {
                        coverTime=repath=0;
                        return false;
                    }
                    if ((Pivot.position-cover).sqrMagnitude>.04f)
                    {
                        run=Follow(shop,cover,partner,dt,.12f,Profile.Speed);
                        return true;
                    }
                    tucked=lowCover;
                    if (!pressure.Pinned && Gun.State!=CopPistol.Phase.Reload) coverTime-=dt;
                    if (coverTime<=0 && hasPeek) { peekTime=1.65f; repath=0; }
                    return true;
                }
                if (pressure.Pinned) return true;
                if (peekTime<=0) return false;
                peekTime-=dt;
                if (partner.Reserves(peekPoint) || !shop.map.Clear(Pivot.position,peekPoint))
                { peekTime=0; return false; }
                run=Follow(shop,peekPoint,partner,dt,.1f,Profile.Speed*.7f);
                var look=shop.lastSeen-Pivot.position;
                if (look.sqrMagnitude>.01f)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(look),540*dt);
                if (Gun.State==CopPistol.Phase.Recover && !pressure.Pinned)
                { peekTime=0; SeekCover=true; }
                return true;
            }

            void SetBodyHeight(float height)
            {
                Body.size=new Vector3(.58f,height,.39f);
                Body.center=Vector3.up*(height*.5f);
            }

            void CoverPose(float dt)
            {
                float previous=duck;
                duck=Mathf.MoveTowards(duck,tucked ? 1 : 0,dt*5);
                if (previous!=duck) SetBodyHeight(1.86f-.86f*duck);
                if (duck<=0 && previous<=0) return;
                // Fold the legs about the hips and counter-rotate the shins as the torso leans.
                var tilt=Quaternion.Euler(36*duck,0,0);
                hips.localRotation=tilt;
                hips.localPosition+=Vector3.up*(.82f-.68f*duck)-tilt*(Vector3.up*.82f)
                    -Vector3.forward*(.28f*duck);
                Head.localRotation=Quaternion.Euler(-30*duck,0,0);
                for (int i=0;i<2;i++)
                {
                    thighs[i].localRotation=Quaternion.Euler(-129*duck,0,0);
                    shins[i].localRotation=Quaternion.Euler(169*duck,0,0);
                }
            }
        }
    }
}
