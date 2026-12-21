using UnityEngine;

namespace RobAndRepeat
{
    // Perception reports detection once. The actor decides how to react.
    [System.Serializable]
    public sealed class ActorVision
    {
        const float Range = 12f, HalfAngle = 55f;
        const float NoticeSeconds = 1.5f, ForgetSeconds = 1f, AlertSeconds = 1f;
        static readonly float MinDot = Mathf.Cos(HalfAngle * Mathf.Deg2Rad);
        public float Suspicion { get; private set; }
        public event System.Action Alerted;
        public bool Confirmed { get; private set; }
        public float AlertRemaining { get; private set; }

        public static bool CanSee(Vector3 eyes, Vector3 forward, Vector3 target, Collider observer)
        {
            Vector3 offset = target - eyes;
            float distance = offset.magnitude;
            if (distance < .001f || distance > Range ||
                Vector3.Dot(forward.normalized, offset) < MinDot * distance) return false;

            // The sight point lies inside the player's capsule. Raycast from it to
            // avoid treating the capsule as cover. The observer's body contains its eyes.
            return !Physics.Raycast(target, -offset / distance, out var hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider == observer;
        }

        public bool Advance(bool visible, float dt)
        {
            if (Confirmed)
            {
                AlertRemaining = Mathf.Max(0, AlertRemaining - dt);
                return false;
            }
            Suspicion = Mathf.MoveTowards(Suspicion, visible ? 1 : 0,
                dt / (visible ? NoticeSeconds : ForgetSeconds));
            if (Suspicion < 1) return false;
            Confirm();
            return true;
        }

        public void Confirm()
        {
            if (Confirmed) return;
            Confirmed = true;
            Suspicion = 0;
            AlertRemaining = AlertSeconds;
            Alerted?.Invoke();
        }
    }
}
