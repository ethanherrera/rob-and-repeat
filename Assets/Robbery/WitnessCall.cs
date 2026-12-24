using UnityEngine;

namespace RobAndRepeat
{
    // A report, physical compliance and emotional recovery have separate lifetimes.
    public sealed class WitnessCall
    {
        public readonly float ReachSeconds, DialSeconds;
        internal static WitnessCall SecurityRadio() => new WitnessCall(0,0);
        public float Duration => ReachSeconds+DialSeconds;

        // Sample once per witness. Squaring independent uniform rolls favors
        // fast reactions without changing timing when a call is interrupted.
        internal WitnessCall(float reachRoll,float dialRoll)
        {
            ReachSeconds=Mathf.Lerp(.35f,1.25f,reachRoll*reachRoll);
            DialSeconds=Mathf.Lerp(2.75f,4.75f,dialRoll*dialRoll);
        }

        bool interrupted;
        float elapsed;
        public bool Panicked { get; private set; }
        public float Compliance { get; private set; }
        public Crime Known { get; private set; }
        Crime covered;
        public bool Pending => Known>covered;
        public bool Calling => Pending && Compliance <= 0 && !interrupted;
        public float Progress => Mathf.Clamp01((elapsed-ReachSeconds)/DialSeconds);
        public float RingProgress => Mathf.Clamp01(elapsed/Duration);
        public float Reach => Mathf.Clamp01(elapsed/ReachSeconds);

        // A more serious unreported crime must survive the end of a lesser pursuit.
        internal void EndIncident()
        {
            bool pending=Pending;
            covered=Crime.None;
            if (pending) return;
            Known=Crime.None;
            elapsed=0;
            interrupted=false;
        }

        internal void Startle() => Panicked=true;

        internal void Settle()
        {
            if (Pending || Compliance>0) return;
            Panicked=false;
            interrupted=false;
        }

        // A new attack after a downgrade can be reported again. Never reopen
        // an old report just because the player has been hiding.
        internal void NewOffense(Crime crime,Crime heat)
        {
            if (crime<=heat || Pending || covered<crime) return;
            covered=heat;
            if (Known>heat) Known=heat;
        }

        public bool Alarm(Crime crime=Crime.Robbery)
        {
            if (crime<=Known) return false;
            Panicked=true;
            Known=crime;
            interrupted=false;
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
            interrupted = true;
            elapsed = 0;
        }

        internal void Interrupt()
        {
            if (Pending) { elapsed=0; interrupted=true; }
        }

        internal void Reinforce(float seconds)
        {
            if (Compliance>0) Compliance=Mathf.Max(Compliance,seconds);
        }

        public bool Tick(float dt, bool busy, float decay=1)
        {
            if (!Panicked || busy || dt <= 0) return false;
            float held=0;
            if (Compliance>0)
            {
                if (decay<=0) return false;
                held=Mathf.Min(dt,Compliance/decay);
                Compliance=Mathf.Max(0,Compliance-held*decay);
                if (Compliance<.0001f) Compliance=0;
            }
            if (!Pending || Compliance>0 || held>=dt) return false;
            interrupted=false;
            elapsed+=dt-held;
            return elapsed>=Duration;
        }
    }
}
