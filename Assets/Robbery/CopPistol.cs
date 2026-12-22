using UnityEngine;

namespace RobAndRepeat
{
    // Each dispatched officer owns a magazine. Reserve rounds never touch the career.
    internal sealed class CopPistol
    {
        internal const int Damage=25;
        internal const float PartnerDelay=.4f;
        internal enum Phase { Ready, Aim, Burst, Recover, Reload }
        internal const float ReloadSeconds=2, AimSeconds=.72f;
        internal Phase State { get; private set; }
        internal int Rounds { get; private set; }=ItemInstance.MagazineSize;
        internal float Remaining { get; private set; }
        internal bool Tracking => State is Phase.Aim or Phase.Burst;
        internal float Progress => 1-Mathf.Clamp01(Remaining/(State==Phase.Reload ? ReloadSeconds : AimSeconds));
        int shotsLeft;
        float delay,obstructed;

        internal void Reset(float stagger)
        {
            State=Phase.Ready;
            Rounds=ItemInstance.MagazineSize;
            Remaining=0;
            delay=stagger;
            obstructed=0;
        }

        internal void Interrupt()
        {
            if (State==Phase.Reload) return;
            State=Phase.Recover;
            Remaining=Mathf.Max(.45f,Remaining);
        }

        // Never catch up multiple shots in one frame. Losing sight requires a fresh warning.
        internal bool Advance(float dt,bool clear)
        {
            if (dt<=0) return false;
            if (State is Phase.Reload or Phase.Recover)
            {
                Remaining-=dt;
                if (Remaining>0) return false;
                if (State==Phase.Reload) Rounds=ItemInstance.MagazineSize;
                State=Phase.Ready;
            }
            if (!clear)
            {
                // Brief occlusion pauses the wind-up, but never lets a bullet through.
                obstructed+=dt;
                if (State!=Phase.Aim || obstructed>=.15f) State=Phase.Ready;
                return false;
            }
            obstructed=0;
            if (State==Phase.Ready)
            {
                State=Phase.Aim;
                Remaining=AimSeconds+delay;
                delay=0;
                return false;
            }
            Remaining-=dt;
            if (Remaining>0) return false;
            if (State==Phase.Aim) shotsLeft=Random.Range(2,4);
            Rounds--;
            if (Rounds==0) { State=Phase.Reload; Remaining=ReloadSeconds; }
            else if (--shotsLeft==0) { State=Phase.Recover; Remaining=1.15f; }
            else { State=Phase.Burst; Remaining=.3f; }
            return true;
        }

        internal static float Accuracy(float distance,bool moving)
        {
            float chance=distance<=3 ? .85f : distance<=8 ? .65f : distance<=15 ? .45f : distance<=25 ? .25f : .1f;
            return moving ? chance*.8f : chance;
        }
    }
}
