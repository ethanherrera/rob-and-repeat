using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal const float MeleeReach = 1.85f;
        RaycastHit[] obstacles = new RaycastHit[16];
        MaterialPropertyBlock hitTint;
        public ActorHealth Health => Witnesses[0].Health;

        Officer OfficerAt(Collider body)
        {
            foreach(var officer in Responders) if (officer.Body==body) return officer;
            return null;
        }

        float FirstSurface(Ray aim, StrikeKind kind, out bool hitSurface, out Officer hitOfficer, out RaycastHit contact, Officer shooter=null)
        {
            contact=default;
            hitOfficer=null;
            hitSurface = false;
            bool bullet = kind == StrikeKind.Bullet;
            float limit = bullet ? Mathf.Infinity : MeleeReach;
            // A full NonAlloc result is unordered and can omit the nearest surface.
            // Retry with room to spare, then reuse the buffer for subsequent shots.
            int count;
            while ((count = Physics.RaycastNonAlloc(aim, obstacles, limit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) == obstacles.Length)
                System.Array.Resize(ref obstacles, obstacles.Length * 2);

            for (int i = 0; i < count; i++)
            {
                var hit = obstacles[i];
                // The actor's movement box is replaced by its animated parts below.
                // Drawer and patrol hit boxes also stop a shot.
                if (shooter!=null && (hit.collider==shooter.Body || hit.collider==suspect)) continue;
                if (BodyOwner(hit.collider)!=null) continue;
                if (hit.distance>limit) continue;
                var officer=OfficerAt(hit.collider);
                if (officer==null && hit.collider.isTrigger && hit.collider != drawerFront && hit.collider != cashTray) continue;
                contact=hit;
                hitOfficer=officer;
                hitSurface = true;
                limit = Mathf.Min(limit, hit.distance);
            }
            return limit;
        }

        public bool Strike(Ray aim, StrikeKind kind, out bool hitSurface)
        {
            // Emit before damage so even a fatal first hit alerts the partner.
            if (kind==StrikeKind.Bullet) ReactToAttack(true,aim.origin);
            // Resolve one center-ray impact synchronously. ProjectileFX is visual only.
            float distance = FirstSurface(aim, kind, out hitSurface, out Officer hitOfficer,out var contact);
            bool melee = kind != StrikeKind.Bullet;
            Transform closest = null;
            Witness victim = null;
            foreach (var candidate in Witnesses)
            {
                if (candidate.Gone || candidate.Health.Dead && !melee) continue;
                if (NearestPart(candidate.Parts, aim, ref distance, out var part))
                {
                    victim = candidate;
                    closest = part;
                }
            }
            if (!melee) IncomingShot(aim,distance,closest ? null : hitOfficer,!closest && hitOfficer==null && hitSurface);
            // Ragdoll colliders ignore raycasts. Test visible officer parts just like fallen witnesses.
            bool fallenOfficer = false;
            if (melee)
                foreach (var officer in Responders)
                    if (officer.Health.Dead && officer.Pivot.gameObject.activeInHierarchy &&
                        NearestPart(officer.Parts, aim, ref distance, out _)) fallenOfficer = true;
            if (fallenOfficer)
            {
                SpatialSound.PlayAt(CombatSounds.Impact(kind, Contact.Flesh), aim.GetPoint(distance));
                return true;
            }
            if (!closest)
            {
                if (hitOfficer==null)
                {
                    if (hitSurface && BreakGlass(contact,aim.direction)) return false;
                    if (hitSurface && !melee) BulletImpacts.Hit(gameObject,contact);
                    else if (hitSurface) SpatialSound.PlayAt(CombatSounds.Impact(kind, Contact.Solid), aim.GetPoint(distance));
                    return false;
                }
                if (hitOfficer==Security) AlertSecurity(transform.position,Crime.Assault);
                else ReportCrime(Crime.Killing);
                Dispatch.BreakSilence();
                var pivot=hitOfficer.Pivot;
                bool behind=ActorHealth.FromBehind(pivot.forward,aim.origin-pivot.position);
                hitOfficer.Health.Hit(kind,behind,aim.GetPoint(distance).y>=hitOfficer.Head.position.y);
                CombatSounds.Hit(hitOfficer.Voice, kind, aim.GetPoint(distance), hitOfficer.Health.Dead);
                FlashParts(hitOfficer.Parts);
                hitOfficer.Flash=.12f;
                if (hitOfficer.Health.Dead)
                {
                    if (hitOfficer!=Security) Dispatch.OfficerDown();
                    else
                    {
                        if (Taser.Owner==SecuritySlot) CancelAim();
                        WitnessEvent(hitOfficer.Head.position,Crime.Killing,hitOfficer.Body);
                    }
                    hitOfficer.Body.enabled=false;
                    pivot.gameObject.AddComponent<CashierRagdoll>().FallOfficer(hitOfficer,
                        GetComponentInParent<CharacterController>(),aim.direction*1.6f);
                }
                return true;
            }

            // The ragdoll still drives the visible parts. Contact is audio-only after death.
            if (victim.Health.Dead)
            {
                SpatialSound.PlayAt(CombatSounds.Impact(kind, Contact.Flesh), aim.GetPoint(distance));
                return true;
            }
            var skull = victim.Head;
            bool rear = ActorHealth.FromBehind(-victim.Pivot.forward, aim.origin - victim.Pivot.position);
            victim.Health.Hit(kind, rear, closest.IsChildOf(skull));
            victim.ReturnLoot();
            CombatSounds.Hit(victim.Actor.Voice, kind, aim.GetPoint(distance), victim.Health.Dead);
            WitnessEvent(victim.Head.position,victim.Health.Dead ? Crime.Killing : Crime.Assault,victim.Body);
            FlashParts(victim.Parts);
            victim.Flash=.12f;
            if (!victim.Health.Dead)
            {
                // Taking damage is itself a stimulus, even outside the sight cone.
                victim.Call.NewOffense(Crime.Assault,Dispatch.Heat);
                victim.Alarm(Crime.Assault);
                return true;
            }
            if (victim.Actor==Cashier)
            {
                if (carrying) bundles[placed].position = pickupFrom;
                carrying = false;
            }
            victim.Located=false;
            victim.Body.enabled = false;
            var ragdoll = victim.Pivot.gameObject.AddComponent<CashierRagdoll>();
            var controller = transform.GetComponentInParent<CharacterController>();
            ragdoll.Fall(victim.Actor.transform, controller, aim.direction * 1.6f);
            return true;
        }

        static bool NearestPart(MeshRenderer[] parts, Ray aim, ref float distance, out Transform closest)
        {
            closest = null;
            foreach (var part in parts)
            {
                if (!part.enabled || !part.bounds.IntersectRay(aim)) continue;
                var inverse = part.transform.worldToLocalMatrix;
                var local = new Ray(inverse.MultiplyPoint3x4(aim.origin), inverse.MultiplyVector(aim.direction));
                if (!part.localBounds.IntersectRay(local, out float entry)) continue;
                float depth = Vector3.Distance(aim.origin, part.transform.TransformPoint(local.GetPoint(entry)));
                if (depth >= distance) continue;
                closest = part.transform;
                distance = depth;
            }
            return closest != null;
        }

        void FlashParts(MeshRenderer[] parts)
        {
            hitTint ??= new MaterialPropertyBlock();
            hitTint.SetColor("_BaseColor", new Color(1, .055f, .035f));
            hitTint.SetColor("_EmissionColor", new Color(.62f, .012f, .006f));
            foreach (var part in parts) part.SetPropertyBlock(hitTint);
        }

        void UpdateFlash()
        {
            foreach (var officer in Responders)
            {
                if (officer.Flash<=0) continue;
                officer.Flash-=Time.deltaTime;
                if (officer.Flash<=0)
                    foreach (var part in officer.Parts) part.SetPropertyBlock(null);
            }
            foreach (var victim in Witnesses)
            {
                if (victim.Flash<=0) continue;
                victim.Flash-=Time.deltaTime;
                if (victim.Flash<=0)
                    foreach (var part in victim.Parts) part.SetPropertyBlock(null);
            }
        }
    }
}
