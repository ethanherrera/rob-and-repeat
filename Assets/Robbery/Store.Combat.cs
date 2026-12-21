using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        ActorHealth health;
        MeshRenderer[] hitParts;
        RaycastHit[] obstacles = new RaycastHit[16];
        MaterialPropertyBlock hitTint;
        float flashRemaining;
        public ActorHealth Health => health ??= new ActorHealth();

        float FirstSurface(Ray aim, StrikeKind kind, out bool hitSurface)
        {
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
                // Only the drawer triggers represent solid geometry.
                if (hit.collider == cashierBody) continue;
                if (hit.collider.isTrigger && hit.collider != drawerFront && hit.collider != cashTray) continue;
                hitSurface = true;
                limit = Mathf.Min(limit, hit.distance);
            }
            return limit;
        }

        public bool Strike(Ray aim, StrikeKind kind, out bool hitSurface)
        {
            // Resolve one center-ray impact synchronously. ProjectileFX is visual only.
            float distance = FirstSurface(aim, kind, out hitSurface);
            bool melee = kind != StrikeKind.Bullet;
            if (Health.Dead && !melee) return false;
            hitParts ??= Cashier.GetComponentsInChildren<MeshRenderer>();
            Transform closest = null;
            foreach (var part in hitParts)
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
            if (melee && !closest && hitSurface)
                PlayImpact(aim.GetPoint(distance), "Audio/MeleeContact");
            if (!closest) return false;

            // The ragdoll still drives the visible parts. Contact is audio-only after death.
            if (Health.Dead)
            {
                PlayImpact(aim.GetPoint(distance), "Audio/KnifeHit");
                return true;
            }
            var skull = Cashier.transform.Find("Torso/Head");
            bool rear = ActorHealth.FromBehind(-mover.forward, aim.origin - mover.position);
            Health.Hit(kind, rear, closest.IsChildOf(skull));
            Cashier.PlayHitGrunt();
            FlashHit();
            if (kind == StrikeKind.Swing || kind == StrikeKind.Stab)
            {
                PlayImpact(aim.GetPoint(distance), Health.Dead ? "Audio/BackstabKill" : "Audio/KnifeHit");
            }
            if (!Health.Dead)
            {
                // Taking damage is itself a stimulus, even outside the sight cone.
                Cashier.Attacked();
                return true;
            }
            if (kind == StrikeKind.Bullet)
            {
                var cue = SpatialSound.Attach(gameObject, "Audio/GunKill");
                cue.spatialBlend = 0f;
                if (cue.clip) cue.Play();
                Destroy(cue, cue.clip ? cue.clip.length : 0f);
            }
            if (carrying) bundles[placed].position = pickupFrom;
            carrying = false;
            cashierBody.enabled = false;
            var ragdoll = mover.gameObject.AddComponent<CashierRagdoll>();
            var controller = transform.GetComponentInParent<CharacterController>();
            ragdoll.Fall(Cashier.transform, controller, aim.direction * 1.6f);
            return true;
        }

        static void PlayImpact(Vector3 point, string path)
        {
            var impact = SpatialSound.Attach(new GameObject("Melee impact"), path);
            impact.transform.position = point;
            if (impact.clip) impact.Play();
            Destroy(impact.gameObject, impact.clip ? impact.clip.length : 0f);
        }

        void FlashHit()
        {
            hitTint ??= new MaterialPropertyBlock();
            hitTint.SetColor("_BaseColor", new Color(1, .055f, .035f));
            hitTint.SetColor("_EmissionColor", new Color(.62f, .012f, .006f));
            foreach (var part in hitParts) part.SetPropertyBlock(hitTint);
            flashRemaining = .12f;
        }

        void UpdateFlash()
        {
            if (flashRemaining <= 0) return;
            flashRemaining -= Time.deltaTime;
            if (flashRemaining <= 0)
                foreach (var part in hitParts) part.SetPropertyBlock(null);
        }
    }
}
