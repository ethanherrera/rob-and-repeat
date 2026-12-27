using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal readonly Taser Taser=new();
        internal PlayerStatus Status=new();
        internal TaserProfile Tuning { get; private set; }
        float sparkSeconds, sparkDeadline;
        // A shop can stop ticking while the player is on another block or police change weapons.
        internal float SparkTime
        {
            get => Mathf.Min(sparkSeconds,Mathf.Max(0,sparkDeadline-Time.time));
            private set { sparkSeconds=value; sparkDeadline=Time.time+value; }
        }
        internal Vector3 SparkStart, SparkEnd;
        CharacterController suspect;
        AudioSource charge,discharge,crackle;
        bool taserPaused;
        float retryDelay;
        // A lost sight line must not immediately restart the cue on either cop.
        const float RetrySeconds=1.5f;

        void SetupTaser()
        {
            Tuning=ActorProfiles.Load().taser;
            charge=SpatialSound.Attach(gameObject, Cue.TaserAim);
            discharge=SpatialSound.Attach(gameObject, Cue.TaserFire);
            crackle=SpatialSound.Attach(gameObject, Cue.TaserStun);
        }

        internal void PauseTaser(bool paused)
        {
            if (!charge || paused==taserPaused) return;
            taserPaused=paused;
            foreach (var cop in patrol)
            {
                if (!cop?.ReloadAudio) continue;
                if (paused) cop.ReloadAudio.Pause(); else cop.ReloadAudio.UnPause();
            }
            if (paused) { charge.Pause(); discharge.Pause(); crackle.Pause(); }
            else { charge.UnPause(); discharge.UnPause(); crackle.UnPause(); }
        }

        void CancelAim()
        {
            if (Taser.Owner>=0) retryDelay=RetrySeconds;
            Taser.Cancel();
            charge.Stop();
        }

        internal void StopTaser()
        {
            if (!charge) return;
            CancelAim();
            foreach (var cop in patrol) if (cop?.ReloadAudio) cop.ReloadAudio.Stop();
            discharge.Stop();
            crackle.Stop();
            SparkTime=retryDelay=0;
        }

        // Start inside the cop's body. Stop at real cover, the player or another actor.
        bool Trace(Officer cop,Vector3 point,out Vector3 end)
        {
            var origin=cop.Pivot.position+Vector3.up*1.32f;
            var ray=new Ray(origin,point-origin);
            float range=Tuning.range;
            Collider first=null;
            if (Physics.Raycast(ray,out var hit,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                range=hit.distance;
                first=hit.collider;
            }
            end=ray.GetPoint(range);
            return first==suspect;
        }

        void AdvanceTaser(bool alerted,float dt)
        {
            if (Lethal && !Royale) return;
            retryDelay=Mathf.Max(0,retryDelay-dt);
            bool stunned=Status.Stunned;
            Status.Advance(dt);
            if (stunned && !Status.Stunned) crackle.Stop();
            sparkSeconds=Mathf.Max(0,sparkSeconds-dt);
            foreach (var cop in Responders) cop.Recharge=Mathf.Max(0,cop.Recharge-dt);
            if (!suspect) suspect=GetComponentInParent<CharacterController>();
            if (HoldingEntrance || CityShop && city.Perimeter>=0) alerted=false;
            if (!suspect || (!alerted && !GuardEngaging) || !Status.Vulnerable)
            {
                if (Taser.Owner>=0) CancelAim();
                return;
            }

            var target=suspect.bounds.center+Vector3.up*(suspect.height*.15f);
            bool InRange(Officer cop)
            {
                float distance=Vector3.Distance(cop.Pivot.position,suspect.transform.position);
                return cop.Ready && !cop.Health.Disarmed && distance>ArrestMeter.Range && distance<=Tuning.range;
            }

            if (Taser.Owner<0)
            {
                if (retryDelay>0) return;
                int best=-1;
                float closest=float.PositiveInfinity;
                for (int i=0;i<Responders.Length;i++)
                {
                    var candidate=Responders[i];
                    if (candidate==Security ? !GuardEngaging : Lethal || !alerted) continue;
                    if (CityShop && candidate!=Security && (candidate.Withdrawing || city.Pursuit.Rank(i)<0)) continue;
                    if (!InRange(candidate) || !candidate.Vision.Confirmed || !candidate.SeesPlayer || candidate.Recharge>0 ||
                        candidate.Vision.AlertRemaining>0 || !Trace(candidate,target,out _)) continue;
                    var pos=candidate.Pivot.position;
                    if (layout!=null && layout.Entering(pos,target)) continue;
                    float distance=(pos-target).sqrMagnitude;
                    if (distance>=closest) continue;
                    best=candidate==Security ? SecuritySlot : i;
                    closest=distance;
                }
                if (best>=0 && Taser.Begin(best,target)) charge.Play();
                return;
            }

            var shooter=TaserActor(Taser.Owner);
            // Once raised, finish the shot even if another cop closes in. Never track through cover.
            if (!shooter.Ready || shooter.Health.Disarmed || shooter.Withdrawing || (shooter==Security ? !GuardEngaging : !alerted || Lethal))
            {
                CancelAim();
                return;
            }
            var aim=shooter.SeesPlayer && Trace(shooter,target,out _) ? target : Taser.Target;
            if (!Taser.Advance(Tuning,aim,dt)) return;
            SparkStart=shooter.Weapon.position;
            SparkTime=.14f;
            bool hit=Trace(shooter,Taser.Target,out SparkEnd);
            shooter.Recharge=Tuning.cooldown;
            CancelAim();
            discharge.Play();
            if (hit && Status.Stun(Tuning)) crackle.Play();
        }

        internal sealed partial class Officer
        {
            internal float Recharge;
            internal readonly Transform Weapon;
            readonly Vector3 holster,weaponScale;
            readonly Quaternion holsterRotation;
            float raised;

            void AimWeapon(bool aiming,Vector3 target,float dt)
            {
                raised=Mathf.MoveTowards(raised,aiming?1:0,dt*5);
                if (raised==0)
                {
                    Weapon.localScale=weaponScale;
                    Weapon.localPosition=holster;
                    Weapon.localRotation=holsterRotation;
                    return;
                }
                var direction=target-(Pivot.position+Vector3.up*1.32f);
                var flat=Vector3.ProjectOnPlane(direction,Vector3.up);
                if (aiming && flat.sqrMagnitude>.001f) Pivot.rotation=Quaternion.LookRotation(flat);
                float pitch=Mathf.Atan2(direction.y,flat.magnitude)*Mathf.Rad2Deg;
                var arm=arms[1];
                float sign=Mathf.Sign(arm.localPosition.x);
                arm.localRotation=Quaternion.Slerp(arm.localRotation,
                    Quaternion.Euler(0,-sign*18,0)*Quaternion.Euler(-90-pitch,0,0),raised);
                var grip=arm.TransformPoint(new Vector3(0,-.68f,.14f));
                Weapon.localScale=weaponScale*(1+.35f*raised);
                Weapon.position=Vector3.Lerp(Torso.TransformPoint(holster),grip,raised);
                Weapon.rotation=Quaternion.Slerp(Torso.rotation*holsterRotation,
                    Pivot.rotation*Quaternion.Euler(-pitch,0,0)*holsterRotation,raised);
            }
        }
    }
}
