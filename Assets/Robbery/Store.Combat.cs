using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        RaycastHit[] obstacles = new RaycastHit[16];
        MaterialPropertyBlock hitTint;
        public ActorHealth Health => Witnesses[0].Health;

        float FirstSurface(Ray aim, StrikeKind kind, out bool hitSurface, out Officer hitOfficer)
        {
            hitOfficer=null;
            hitSurface = false;
            bool bullet = kind == StrikeKind.Bullet;
            float limit = bullet ? Mathf.Infinity : 1.85f;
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
                if (BodyOwner(hit.collider)!=null) continue;
                if (hit.distance>limit) continue;
                var officer=hit.collider==patrol[0].Body ? patrol[0] : hit.collider==patrol[1].Body ? patrol[1] : null;
                if (officer==null && hit.collider.isTrigger && hit.collider != drawerFront && hit.collider != cashTray) continue;
                hitOfficer=officer;
                hitSurface = true;
                limit = Mathf.Min(limit, hit.distance);
            }
            return limit;
        }

        public bool Strike(Ray aim, StrikeKind kind, out bool hitSurface)
        {
            // Resolve one center-ray impact synchronously. ProjectileFX is visual only.
            float distance = FirstSurface(aim, kind, out hitSurface, out Officer hitOfficer);
            bool melee = kind != StrikeKind.Bullet;
            Transform closest = null;
            Witness victim = null;
            foreach (var candidate in Witnesses)
            {
                if (candidate.Gone || candidate.Health.Dead && !melee) continue;
                foreach (var part in candidate.Parts)
                {
                    if (!part.enabled || !part.bounds.IntersectRay(aim)) continue;
                    var inverse = part.transform.worldToLocalMatrix;
                    var local = new Ray(inverse.MultiplyPoint3x4(aim.origin), inverse.MultiplyVector(aim.direction));
                    if (!part.localBounds.IntersectRay(local, out float entry)) continue;
                    float depth = Vector3.Distance(aim.origin, part.transform.TransformPoint(local.GetPoint(entry)));
                    if (depth >= distance) continue;
                    victim = candidate;
                    closest = part.transform;
                    distance = depth;
                }
            }
            if (melee && !closest && hitSurface)
                PlayImpact(aim.GetPoint(distance), "Audio/MeleeContact");
            if (!closest)
            {
                if (hitOfficer==null) return false;
                ReportCrime(Crime.Killing);
                var pivot=hitOfficer.Pivot;
                bool behind=ActorHealth.FromBehind(pivot.forward,aim.origin-pivot.position);
                hitOfficer.Health.Hit(kind,behind,aim.GetPoint(distance).y>=hitOfficer.Head.position.y);
                FlashParts(hitOfficer.Parts);
                hitOfficer.Flash=.12f;
                if (hitOfficer.Health.Dead)
                {
                    hitOfficer.Body.enabled=false;
                    pivot.gameObject.AddComponent<CashierRagdoll>().FallOfficer(hitOfficer,
                        GetComponentInParent<CharacterController>(),aim.direction*1.6f);
                }
                return true;
            }

            // The ragdoll still drives the visible parts. Contact is audio-only after death.
            if (victim.Health.Dead)
            {
                PlayImpact(aim.GetPoint(distance), "Audio/KnifeHit");
                return true;
            }
            var skull = victim.Head;
            bool rear = ActorHealth.FromBehind(-victim.Pivot.forward, aim.origin - victim.Pivot.position);
            victim.Health.Hit(kind, rear, closest.IsChildOf(skull));
            victim.Actor.PlayHitGrunt();
            WitnessEvent(victim.Head.position,victim.Health.Dead ? Crime.Killing : Crime.Assault,victim.Body);
            FlashParts(victim.Parts);
            victim.Flash=.12f;
            if (kind == StrikeKind.Swing || kind == StrikeKind.Stab)
            {
                PlayImpact(aim.GetPoint(distance), victim.Health.Dead ? "Audio/BackstabKill" : "Audio/KnifeHit");
            }
            if (!victim.Health.Dead)
            {
                // Taking damage is itself a stimulus, even outside the sight cone.
                victim.Alarm(Crime.Assault);
                return true;
            }
            if (kind == StrikeKind.Bullet)
            {
                var cue = SpatialSound.Attach(gameObject, "Audio/GunKill");
                cue.spatialBlend = 0f;
                if (cue.clip) cue.Play();
                Destroy(cue, cue.clip ? cue.clip.length : 0f);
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

        static void PlayImpact(Vector3 point, string path)
        {
            var impact = SpatialSound.Attach(new GameObject("Melee impact"), path);
            impact.transform.position = point;
            if (impact.clip) impact.Play();
            Destroy(impact.gameObject, impact.clip ? impact.clip.length : 0f);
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
            foreach (var officer in patrol)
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
