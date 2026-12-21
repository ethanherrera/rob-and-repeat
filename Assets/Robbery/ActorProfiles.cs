using UnityEngine;

namespace RobAndRepeat
{
    // Shared configuration only. Each actor owns its own timers and decisions.
    public sealed class ActorProfiles : ScriptableObject
    {
        [System.Serializable]
        public sealed class Civilian
        {
            [Min(.1f)] public float noticeSeconds=1.5f, walkSpeed=1.44f;
            public Vector2 initialWait, browseWait, callDelay, surrender;
            internal void Validate()
            {
                Clamp(ref initialWait);
                Clamp(ref browseWait);
                Clamp(ref callDelay);
                Clamp(ref surrender);
            }
            static void Clamp(ref Vector2 interval)
            {
                interval.x=Mathf.Max(.1f,interval.x);
                interval.y=Mathf.Max(interval.x,interval.y);
            }
        }

        [System.Serializable]
        public sealed class Patrol
        {
            [Min(.1f)] public float noticeSeconds=.75f, alertSeconds=.55f, searchSpeed=2.85f;
            [Range(.01f,.99f)] public float walkToSprint=.5f;
            public bool canFlank=true;
            [Min(0)] public float chaseScore=1, flankScore=1.2f, detourCost=.25f, reconsiderSeconds=.35f;
            [Min(.1f)] public float flankOffset=1.45f, closeDistance=2.4f;
            internal float Speed => Mathf.Lerp(PlayerMotion.WalkSpeed,PlayerMotion.SprintSpeed,walkToSprint);
        }

        public Civilian customer, cashier;
        public Patrol patrol;
        internal static ActorProfiles Load() => Resources.Load<ActorProfiles>("ActorProfiles");
        void OnValidate()
        {
            customer?.Validate();
            cashier?.Validate();
        }
    }
}
