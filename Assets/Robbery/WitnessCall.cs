using UnityEngine;

namespace RobAndRepeat
{
    // Job-local clock. The first completed call ends the job. No wall-clock or save state.
    public sealed class WitnessCall
    {
        public const float ReachSeconds = 1.5f, DialSeconds = 4f;
        const float AfterStanding = 1f;
        float hesitation;
        float elapsed;
        public bool Panicked { get; private set; }
        public float Compliance { get; private set; }
        public bool Calling => Panicked && Compliance <= 0 && elapsed >= hesitation;
        public float Progress => Mathf.Clamp01((elapsed-hesitation-ReachSeconds)/DialSeconds);
        public float RingProgress => Mathf.Clamp01((elapsed-hesitation)/(ReachSeconds+DialSeconds));
        public float Reach => Mathf.Clamp01((elapsed-hesitation)/ReachSeconds);

        public WitnessCall(float delay) => hesitation = delay;
        public void Alarm() => Panicked = true;

        public void Threaten(float duration)
        {
            Alarm();
            Compliance = duration;
            hesitation = AfterStanding;
            elapsed = 0;
        }

        public bool Tick(float dt, bool busy)
        {
            if (!Panicked || busy || dt <= 0) return false;
            float held = Mathf.Min(dt,Compliance);
            Compliance -= held;
            elapsed += dt-held;
            return Progress >= 1;
        }
    }
}
