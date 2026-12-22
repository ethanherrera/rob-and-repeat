using UnityEngine;

namespace RobAndRepeat
{
    public enum StrikeKind { Swing, Stab, Bullet }

    [System.Serializable]
    public sealed class ActorHealth
    {
        public const int Maximum = 6;
        public int Remaining { get; private set; } = Maximum;
        internal event System.Action Damaged;
        internal void Restore() => Remaining=Maximum;
        public bool Dead => Remaining == 0;

        public static bool FromBehind(Vector3 facing, Vector3 toAttacker)
        {
            facing.y = toAttacker.y = 0;
            return Vector3.Dot(facing.normalized, toAttacker.normalized) <= -.5f;
        }

        public void Hit(StrikeKind strike, bool behind, bool head)
        {
            if (Dead) return;
            int damage = strike switch
            {
                StrikeKind.Bullet => head ? Maximum : 2,
                StrikeKind.Stab => behind ? Maximum : 3,
                _ => behind ? 3 : 2
            };
            Remaining = Mathf.Max(0, Remaining - damage);
            Damaged?.Invoke();
        }
    }
}
