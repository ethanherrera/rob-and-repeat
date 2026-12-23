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
            public Vector2 initialWait, browseWait, surrender;
            internal void Validate()
            {
                Clamp(ref initialWait);
                Clamp(ref browseWait);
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
            [Range(.01f,.99f)] public float walkToSprint=.25f;
            public bool canFlank=true;
            [Min(0)] public float chaseScore=1, flankScore=1.2f, detourCost=.25f, reconsiderSeconds=.35f;
            [Min(.1f)] public float flankOffset=1.45f, closeDistance=2.4f;
            internal float Speed => Mathf.Lerp(PlayerMotion.WalkSpeed,PlayerMotion.SprintSpeed,walkToSprint);
        }

        [System.Serializable]
        public sealed class Crowd
        {
            [Min(0)] public int difficultLimit=1;
            [Range(0,1)] public float difficultChance=.63f;
            [Min(0)] public float escapeSpacing=1.65f;
            [Range(.5f,2)] public float resolve=1;
        }

        [System.Serializable]
        public sealed class Resistance
        {
            [Range(0,100)] public int marketTickets=3,royaleTickets=10;
            [Range(0,100)] public int fists=60,marketPistol=3,royalePistol=12;
            [Range(.1f,1)] public float accuracy=.57f;
            [Min(.1f)] public float aimLag=.31f, approachSpeed=2.65f;
        }

        public Resistance resistance=new();
        public Crowd crowd=new();
        public TaserProfile taser=new();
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
