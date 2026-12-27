using UnityEngine;

namespace RobAndRepeat
{
    internal sealed partial class CivilianResistance
    {
        // A bank civilian can leave the encounter permanently. Local guards
        // resume their patrol with the same wounds, weapon and remaining rounds.
        internal void AlphaHolster()
        {
            if (Phase==ResistancePhase.Yield) { Stop(); return; }
            if (!Armed) return;
            lost=elapsed=exposure=0;
            Revealed=false;
            Enter(ResistancePhase.Hidden);
        }
    }

    public sealed partial class Robbery : IImpactWorld
    {
        Transform IImpactWorld.EffectsRoot => AlphaRoot;
        Transform IImpactWorld.View => transform;
        CharacterController IImpactWorld.Player => player;
        bool IImpactWorld.ActorCollider(Collider body) => body.transform.IsChildOf(alphaRoster);
        float IImpactWorld.FloorLift(Vector3 point) => .012f;

        MaterialPropertyBlock alphaImpactTint;

        static void Holster(AlphaActor actor)
        {
            actor.Rig.Resistance?.AlphaHolster();
            actor.Rig.HideProp();
            if (actor.Reload) actor.Reload.Stop();
            actor.Aim=default;
        }

        void GuardAction(AlphaActor actor,bool visible,float dt)
        {
            var rig=actor.Rig;
            var ai=rig.Resistance;
            if (!ArmedGuard(actor))
            {
                rig.HideProp();
                Frighten(actor);
                return;
            }
            var center=player.transform.TransformPoint(player.center);
            var muzzle=actor.Pivot.position+Vector3.up*1.4f;
            var target=center+Vector3.up*(player.height*.12f);
            var delta=center-actor.Pivot.position;
            delta.y=0;
            if (visible)
            {
                actor.Walk(false);
                actor.Face(center,dt);
            }
            bool clear=visible && AlphaUnobstructed(target,muzzle,player);
            if (visible && !clear)
            {
                target=center+Vector3.up*(player.height*.34f);
                clear=AlphaUnobstructed(target,muzzle,player);
            }
            bool facing=clear && Vector3.Dot(actor.Facing,delta.normalized)>.93f;
            bool aimed=visible && weapons.HasGunEquipped &&
                Vector3.Dot(transform.forward,(rig.Head.position-transform.position).normalized)>.94f;
            actor.Aim.Observe(target,clear,dt,ai.Profile.aimLag);
            var action=ai.Tick(dt,rig.Vision.Confirmed,true,visible,aimed,delta.magnitude,actor.Nerve,facing);
            switch (action)
            {
                case ResistanceAction.Reveal:
                    SpatialSound.PlayAt(CombatSounds.Equip(ai.Weapon),muzzle);
                    break;
                case ResistanceAction.Reload:
                    if (!actor.Reload) actor.Reload=SpatialSound.Attach(actor.Pivot.gameObject,Cue.PistolReload);
                    actor.Reload.Play();
                    break;
                case ResistanceAction.Surrender:
                    rig.HideProp();
                    Frighten(actor);
                    return;
                case ResistanceAction.Flee:
                    Holster(actor);
                    rig.Vision.ResetSight();
                    return;
                case ResistanceAction.Fire:
                    GuardShot(actor,muzzle,center);
                    break;
            }
            if (ai.Active && actor.Pivot) rig.FightPose();
        }

        void GuardShot(AlphaActor shooter,Vector3 muzzle,Vector3 center)
        {
            var point=shooter.Aim.Shot(muzzle,false,shooter.Rig.Resistance.Profile.accuracy);
            var ray=new Ray(muzzle,point-muzzle);
            SpatialSound.PlayAt(Cue.PistolShot,muzzle);
            float entry=CopAim.Entry(ray,center,player.radius,player.height);
            bool blocked=Physics.SphereCast(ray,AlphaSightRadius,out var hit,ActorVision.Range+2,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider!=player;
            float stop=blocked ? hit.distance : float.PositiveInfinity;
            foreach (var other in alphaPeople)
                if (other!=shooter && !other.Rig.Health.Incapacitated &&
                    other.Body.Raycast(ray,out _,Mathf.Min(entry,stop))) return;
            if (entry<stop) TakeDamage(CopPistol.Damage,muzzle);
            else if (blocked) BulletImpacts.Hit(alphaWorld,hit);
        }

        internal void AlphaKnockout(AlphaActor actor)
        {
            if (!AlphaRear(actor,transform.position)) return;
            HitAlphaActor(actor,StrikeKind.Bash,HitZone.Torso,actor.Rig.Head.position,transform.forward,true);
            AlphaReport(player.transform.position,crime:Crime.Assault);
        }

        internal bool AlphaStrike(Ray aim,StrikeKind strike)
        {
            // Bash is target-locked by the pocket interaction during wind-up.
            if (strike==StrikeKind.Bash) return false;
            bool shot=strike==StrikeKind.Bullet;
            float range=shot ? Mathf.Infinity : Store.MeleeReach;
            if (Physics.SphereCast(aim,AlphaSightRadius,out var world,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                range=world.distance;
            Transform part=null;
            AlphaActor victim=null;
            foreach (var actor in alphaPeople)
            {
                if (shot && actor.Rig.Health.Dead) continue;
                if (!Store.NearestPart(actor.Rig.Parts,aim,ref range,out var hit)) continue;
                part=hit;
                victim=actor;
            }
            // Let the regular strike resolver handle a nearer responder.
            if (victim!=null && store && store.NearestOfficer(aim,ref range,out _)!=null) victim=null;
            var source=player.transform.position;
            bool observed=AlphaWitnessed(source);
            if (shot)
            {
                foreach (var actor in alphaPeople)
                {
                    if (actor.Down || (actor.Pivot.position-source).sqrMagnitude>15*15) continue;
                    // A shot has a local sound origin, independent of playback volume.
                    observed=true;
                    if (ArmedGuard(actor)) continue;
                    actor.Incident=source;
                    Frighten(actor);
                }
            }
            if (victim!=null)
            {
                var rig=victim.Rig;
                bool rear=ActorHealth.FromBehind(victim.Facing,aim.origin-victim.Pivot.position);
                HitAlphaActor(victim,strike,Store.Region(part,rig.Head,rig.Limbs),aim.GetPoint(range),aim.direction,rear);
                observed|=!rig.Health.Incapacitated;
            }
            var crime=victim!=null && victim.Rig.Health.Dead ? Crime.Killing : Crime.Assault;
            AlphaReport(source,confirmed:observed,crime:crime);
            return victim!=null;
        }

        void HitAlphaActor(AlphaActor actor,StrikeKind strike,HitZone zone,Vector3 point,Vector3 direction,bool rear)
        {
            var rig=actor.Rig;
            bool standing=!actor.Inventory.Body;
            bool alive=!rig.Health.Dead;
            bool anchor=rig.CarriesCredential;
            if (!rig.ReceiveHit(this,strike,rear,zone,point,direction,ref alphaImpactTint,anchor)) return;
            if (alive && rig.Health.Dead)
                facts?.Kill(store,strike,zone==HitZone.Head,actor.Spec.guard ? "Guard" : "Civilian");
            if (actor.Reload) actor.Reload.Stop();
            if (!rig.Health.Incapacitated)
            {
                IdentifyPlayer(actor,player.transform.position);
                return;
            }
            if (!standing) return;
            actor.Searching=actor.Fear=0;
            rig.Vision.ResetSight();
            if (anchor)
            {
                // A body near stairs or a doorway must retain its searchable
                // chest on the public side until the last credential leaves.
                actor.Anchor=actor.Pivot.Find(rig.Head.parent.name+" physics").GetComponent<Rigidbody>();
                actor.Anchor.constraints=RigidbodyConstraints.FreezePositionX|RigidbodyConstraints.FreezePositionZ;
            }
        }
    }
}
