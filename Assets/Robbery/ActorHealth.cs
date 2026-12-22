using UnityEngine;

namespace RobAndRepeat
{
    public enum StrikeKind { Swing, Stab, Bullet, Bash }

    [System.Serializable]
    public sealed class ActorHealth
    {
        public const int Maximum = 6;
        public int Remaining { get; private set; } = Maximum;
        internal event System.Action Damaged;
        internal void Restore() { Remaining=Maximum; KnockedOut=false; }
        public bool Incapacitated => Remaining==0;
        public bool KnockedOut { get; private set; }
        public bool Dead => Incapacitated && !KnockedOut;
        internal Crime Injury => Dead ? Crime.Killing : Crime.Assault;

        public static bool FromBehind(Vector3 facing, Vector3 toAttacker)
        {
            facing.y = toAttacker.y = 0;
            return Vector3.Dot(facing.normalized, toAttacker.normalized) <= -.5f;
        }

        public void Hit(StrikeKind strike, bool behind, bool head, bool limb=false)
        {
            if (Incapacitated || strike==StrikeKind.Bash && !behind) return;
            int damage = strike switch
            {
                StrikeKind.Bash => Maximum,
                StrikeKind.Bullet => head ? Maximum : 2,
                StrikeKind.Stab => behind ? Maximum : 3,
                _ => behind ? 3 : 2
            };
            Remaining = Mathf.Max(0, Remaining - damage);
            KnockedOut=Incapacitated && (strike==StrikeKind.Bash || strike==StrikeKind.Bullet && limb && !head);
            Damaged?.Invoke();
        }
    }
}
