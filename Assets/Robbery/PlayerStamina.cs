using UnityEngine;

namespace RobAndRepeat
{
    public sealed class PlayerStamina
    {
        public const float Capacity = 10f;
        const float Delay = 1f, RefillSeconds = 5f;
        float delayLeft, readyLeft;
        public float Seconds { get; private set; } = Capacity;
        public bool Exhausted { get; private set; }
        public bool Visible => Seconds < Capacity || readyLeft > 0;
        public bool Recovering => Seconds < Capacity && delayLeft <= 0;

        public void Tick(float dt, bool sprinting)
        {
            if (dt <= 0) return;
            if (sprinting && !Exhausted)
            {
                Seconds = Mathf.Max(0, Seconds - dt);
                Exhausted = Seconds == 0;
                delayLeft = Delay;
                return;
            }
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
                Exhausted = false;
                readyLeft = 1f;
            }
        }
    }
}
