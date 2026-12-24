using UnityEngine;

namespace RobAndRepeat
{
    // Perception reports detection once. The actor decides how to react.
    [System.Serializable]
    public sealed class ActorVision
    {
        internal const float Range = 12f;
        internal const float HalfAngle = 55f;
        const float NoticeSeconds = 1.5f, ForgetSeconds = 1f, AlertSeconds = 1f;
        static readonly float MinDot = Mathf.Cos(HalfAngle * Mathf.Deg2Rad);
        public float Suspicion { get; private set; }
        public event System.Action Alerted;
        internal event System.Action SuspicionStarted;
        public bool Confirmed { get; private set; }
        public float AlertRemaining { get; private set; }

        static readonly RaycastHit[] sightHits=new RaycastHit[32];
        public static bool CanSee(Vector3 eyes, Vector3 forward, Vector3 target, Collider observer, Collider subject=null,float range=Range)
        {
            Vector3 offset = target - eyes;
            float distance = offset.magnitude;
            if (distance < .001f || distance > range ||
                Vector3.Dot(forward.normalized, offset) < MinDot * distance) return false;

            // The sight point lies inside the player's capsule. Raycast from it to
            // avoid treating the capsule as cover. The observer's body contains its eyes.
            return !Physics.Raycast(target, -offset / distance, out var hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider == observer || hit.collider == subject ||
                GlassPane.Passes(hit,out _) && ThroughGlass(target,-offset/distance,distance,observer,subject);
        }

        static bool ThroughGlass(Vector3 origin,Vector3 direction,float distance,Collider observer,Collider subject)
        {
            int count=Physics.RaycastNonAlloc(origin,direction,sightHits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if (count==sightHits.Length) return false;
            for (int i=0;i<count;i++)
                if (sightHits[i].collider!=observer && sightHits[i].collider!=subject &&
                    !GlassPane.Passes(sightHits[i],out _)) return false;
            return true;
        }

        public bool Advance(bool visible, float dt, float noticeSeconds=NoticeSeconds, float alertSeconds=AlertSeconds)
        {
            if (Confirmed)
            {
                AlertRemaining = Mathf.Max(0, AlertRemaining - dt);
                return false;
            }
            bool calm = Suspicion == 0;
            Suspicion = Mathf.MoveTowards(Suspicion, visible ? 1 : 0,
                dt / (visible ? noticeSeconds : ForgetSeconds));
            if (calm && Suspicion > 0 && Suspicion < 1) SuspicionStarted?.Invoke();
            if (Suspicion < 1) return false;
            Confirm(alertSeconds);
            return true;
        }

        internal void ResetSight()
        {
            Confirmed=false;
            AlertRemaining=Suspicion=0;
        }

        public void Confirm(float alertSeconds=AlertSeconds)
        {
            if (Confirmed) return;
            Confirmed = true;
            Suspicion = 0;
            AlertRemaining = alertSeconds;
            Alerted?.Invoke();
        }
    }
}
