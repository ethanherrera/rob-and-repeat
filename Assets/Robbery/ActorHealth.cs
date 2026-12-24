using UnityEngine;

namespace RobAndRepeat
{
    public enum StrikeKind { Swing, Stab, Bullet, Bash }

    internal enum HitZone { Torso, Head, LeftArm, RightArm, LeftLeg, RightLeg }

    [System.Serializable]
    public sealed class ActorHealth
    {
        public const int Maximum = 6;
        public int Remaining { get; private set; } = Maximum;
        internal event System.Action Damaged;
        internal const int LimbThreshold=4;
        readonly int[] damageByZone=new int[(int)HitZone.RightLeg+1];
        internal int DamageAt(HitZone zone) => damageByZone[(int)zone];
        internal bool Disarmed => Wounded(HitZone.LeftArm) || Wounded(HitZone.RightArm);
        internal float Mobility => Wounded(HitZone.LeftLeg) || Wounded(HitZone.RightLeg) ? .65f : 1f;
        bool Wounded(HitZone zone) => DamageAt(zone)>0;
        internal void Restore() { Remaining=Maximum; KnockedOut=false; System.Array.Clear(damageByZone,0,damageByZone.Length); }
        public bool Incapacitated => KnockedOut || Dead;
        public bool KnockedOut { get; private set; }
        public bool Dead => Remaining==0;
        internal Crime Injury => Dead ? Crime.Killing : Crime.Assault;

        public static bool FromBehind(Vector3 facing, Vector3 toAttacker)
        {
            facing.y = toAttacker.y = 0;
            return Vector3.Dot(facing.normalized, toAttacker.normalized) <= -.5f;
        }

        public void Hit(StrikeKind strike, bool behind, bool head, bool limb=false)
            => Apply(strike,behind,head ? HitZone.Head : limb ? HitZone.LeftLeg : HitZone.Torso);

        // Local damage triggers separation once. Only the shared health pool decides death.
        internal bool Apply(StrikeKind strike,bool behind,HitZone zone)
        {
            if (Dead) return false;
            if (strike==StrikeKind.Bash)
            {
                if (!behind || KnockedOut) return false;
                KnockedOut=true;
                Damaged?.Invoke();
                return false;
            }
            int damage = strike switch
            {
                StrikeKind.Bullet => zone==HitZone.Head ? Maximum : 2,
                StrikeKind.Stab => behind && zone is HitZone.Head or HitZone.Torso ? Maximum : 3,
                _ => behind ? 3 : 2
            };
            int previous=DamageAt(zone);
            damageByZone[(int)zone]+=damage;
            Remaining=Mathf.Max(0,Remaining-damage);
            bool limb=zone is not (HitZone.Head or HitZone.Torso);
            bool lost=limb && previous<LimbThreshold && DamageAt(zone)>=LimbThreshold;
            KnockedOut=!Dead && (KnockedOut || lost && zone is HitZone.LeftLeg or HitZone.RightLeg);
            Damaged?.Invoke();
            return lost || Dead && zone==HitZone.Head;
        }
    }
}
