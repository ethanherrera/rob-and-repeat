using UnityEngine;

namespace RobAndRepeat
{
    [System.Serializable]
    public sealed class TaserProfile
    {
        [Min(1.51f)] public float range=6;
        [Min(.1f)] public float windup=1.2f;
        [Min(0)] public float commit=.35f, cooldown=5;
        [Min(.1f)] public float duration=2;
        [Min(0)] public float immunity=3;
    }

    public sealed class PlayerStatus
    {
        public float Remaining { get; private set; }
        public float Immunity { get; private set; }
        public bool Stunned => Remaining>0;
        public bool Vulnerable => !Stunned && Immunity<=0;

        public bool Stun(TaserProfile profile)
        {
            if (!Vulnerable) return false;
            Remaining=profile.duration;
            Immunity=profile.immunity;
            return true;
        }

        public void Advance(float dt)
        {
            if (dt<=0) return;
            Immunity=Mathf.Max(0,Immunity-Mathf.Max(0,dt-Remaining));
            Remaining=Mathf.Max(0,Remaining-dt);
        }
    }

    // One aim reservation per team. Individual weapons recharge independently.
    public sealed class Taser
    {
        public int Owner { get; private set; }=-1;
        public float Progress { get; private set; }
        public Vector3 Target { get; private set; }
        public bool Committed { get; private set; }
        public bool Begin(int owner,Vector3 target)
        {
            if (Owner>=0 || owner<0) return false;
            Owner=owner;
            Target=target;
            return true;
        }

        public bool Advance(TaserProfile profile,Vector3 target,float dt)
        {
            if (Owner<0 || dt<=0) return false;
            if (!Committed) Target=target;
            Progress=Mathf.Min(1,Progress+dt/profile.windup);
            Committed=Progress>=1-profile.commit/profile.windup;
            return Progress>=1;
        }

        public void Cancel()
        {
            Owner=-1;
            Progress=0;
            Committed=false;
        }
    }
}
