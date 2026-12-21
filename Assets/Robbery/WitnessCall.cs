using UnityEngine;

namespace RobAndRepeat
{
    // Panic persists after a report. Only newly reportable information restarts the clock.
    public sealed class WitnessCall
    {
        public const float ReachSeconds = 1.5f, DialSeconds = 4f;
        const float AfterStanding = 1f;
        float hesitation;
        float elapsed;
        public bool Panicked { get; private set; }
        public float Compliance { get; private set; }
        public Crime Known { get; private set; }
        Crime covered;
        public bool Pending => Known>covered;
        public bool Calling => Pending && Compliance <= 0 && elapsed >= hesitation;
        public float Progress => Mathf.Clamp01((elapsed-hesitation-ReachSeconds)/DialSeconds);
        public float RingProgress => Mathf.Clamp01((elapsed-hesitation)/(ReachSeconds+DialSeconds));
        public float Reach => Mathf.Clamp01((elapsed-hesitation)/ReachSeconds);

        public WitnessCall(float delay) => hesitation = delay;
        public bool Alarm(Crime crime=Crime.Robbery)
        {
            if (crime<=Known) return false;
            Panicked=true;
            Known=crime;
            elapsed=0;
            return true;
        }

        public void Acknowledge(Crime heat)
        {
            if (heat<=covered) return;
            covered=heat;
            if (!Pending) elapsed=0;
        }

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
            if (!Pending) return false;
            elapsed += dt-held;
            return Progress >= 1;
        }
    }
}
