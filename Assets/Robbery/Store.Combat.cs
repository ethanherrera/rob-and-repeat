using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        ActorHealth health;
        MeshRenderer[] hitParts;
        readonly RaycastHit[] obstacles = new RaycastHit[16];
        MaterialPropertyBlock hitTint;
        float flashRemaining;
        public ActorHealth Health => health ??= new ActorHealth();

        public bool Strike(Ray aim, StrikeKind kind)
        {
            if (Health.Dead) return false;
            float distance = kind == StrikeKind.Bullet ? 25f : 1.85f;
            // Ignore the broad movement collider. Check the animated pieces against
            // the nearest solid surface, including cover between the arms and torso.
            int count = Physics.RaycastNonAlloc(aim, obstacles, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (obstacles[i].collider != cashierBody)
                    distance = Mathf.Min(distance, obstacles[i].distance);

            hitParts ??= Cashier.GetComponentsInChildren<MeshRenderer>();
            Transform closest = null;
            foreach (var part in hitParts)
            {
                if (!part.enabled || !part.bounds.IntersectRay(aim)) continue;
                var inverse = part.transform.worldToLocalMatrix;
                var local = new Ray(inverse.MultiplyPoint3x4(aim.origin), inverse.MultiplyVector(aim.direction));
                if (!part.localBounds.IntersectRay(local, out float entry)) continue;
                float depth = Vector3.Distance(aim.origin, part.transform.TransformPoint(local.GetPoint(entry)));
                if (depth > distance) continue;
                closest = part.transform;
                distance = depth;
            }
            if (!closest) return false;
            var skull = Cashier.transform.Find("Torso/Head");
            bool rear = ActorHealth.FromBehind(-mover.forward, aim.origin - mover.position);
            Health.Hit(kind, rear, closest.IsChildOf(skull));
            FlashHit();
            if (!Health.Dead)
            {
                // Taking damage is itself a stimulus, even outside the sight cone.
                Cashier.Attacked();
                return true;
            }
            if (carrying) bundles[placed].position = pickupFrom;
            carrying = false;
            cashierBody.enabled = false;
            var ragdoll = mover.gameObject.AddComponent<CashierRagdoll>();
            var controller = transform.GetComponentInParent<CharacterController>();
            ragdoll.Fall(Cashier.transform, controller, aim.direction * 1.6f);
            return true;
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
