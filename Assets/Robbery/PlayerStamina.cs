using UnityEngine;

namespace RobAndRepeat
{
    public sealed class PlayerStamina
    {
        public const float Capacity = 10f;
        const float Delay = 1f, RefillSeconds = 5f;
        float delayLeft, readyLeft;
        public float Seconds { get; private set; } = Capacity;
        bool exhausted;
        public bool Exhausted => exhausted && !Boosted;
        internal float BoostLeft { get; private set; }
        internal bool Boosted => BoostLeft>0;
        internal float SprintSpeed => PlayerMotion.SprintSpeed*(Boosted ? 1.25f : 1);
        internal void Boost() => BoostLeft=10;
        public bool Visible => Seconds < Capacity || readyLeft > 0;
        public bool Recovering => Seconds < Capacity && delayLeft <= 0;

        public void Tick(float dt, bool sprinting)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Stamina==true) { Seconds=Capacity; exhausted=false; return; }
#endif
            if (dt <= 0) return;
            if (Boosted)
            {
                float boosted=Mathf.Min(dt,BoostLeft);
                BoostLeft-=boosted;
                Recover(boosted);
                dt-=boosted;
                if (dt<=0) return;
            }
            if (sprinting && !Exhausted)
            {
                Seconds = Mathf.Max(0, Seconds - dt);
                exhausted = Seconds == 0;
                delayLeft = Delay;
                return;
            }
            Recover(dt);
        }

        void Recover(float dt)
        {
            if (Seconds == Capacity)
            {
                readyLeft = Mathf.Max(0, readyLeft - dt);
                return;
            }
            float wait = Mathf.Min(dt, delayLeft);
            delayLeft -= wait;
            Seconds = Mathf.Min(Capacity, Seconds + (dt - wait) * Capacity / RefillSeconds);
            if (Seconds == Capacity)
            {
                exhausted = false;
                readyLeft = 1f;
            }
        }
    }
}
