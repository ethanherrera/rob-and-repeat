namespace RobAndRepeat
{
    public enum Crime { None, Robbery, Assault, Killing, Manhunt, Lockdown }

    // Heat, a patrol's location fix and the next arrival are separate job-only clocks.
    public sealed partial class PoliceDispatch
    {
        public const float ResponseSeconds=10f;
        public const int MaxLevel=5;
        internal const int MaxSquadSize=4;
        internal static bool UsesFirearms(Crime level)=>level>=Crime.Assault;
        public static float QuietSeconds(Crime level) => level switch
        {
            Crime.Robbery => 6, Crime.Assault => 8, Crime.Killing => 12,
            Crime.Manhunt => 16, Crime.Lockdown => 20, _ => 0
        };
        static float BackupSeconds(Crime level) => level switch
        {
            Crime.Lockdown => 20, Crime.Manhunt => 25, Crime.Killing => 35, _ => 45
        };
        internal readonly IncidentBook Incidents=new();
        float unseen;
        int losses;
        internal bool Cooling { get; private set; }
        public bool Pursued { get; private set; }
        public Crime Heat { get; private set; }
        internal Crime Peak { get; private set; }
        public int Requested { get; private set; }
        public float Remaining { get; private set; }
        internal bool Replacement { get; private set; }
        public bool OnScene => Requested>0 && Remaining<=0;

        public bool Report(Crime crime,bool localPatrol=false)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current is { } settings && (settings.NoHeat || settings.Silent)) return false;
#endif
            if (crime<=Heat) return false;
            if (Heat==Crime.None)
            {
                Remaining=localPatrol ? 0 : ResponseSeconds;
                Requested=2;
            }
            BreakSilence();
            Heat=crime;
            if (crime>Peak) Peak=crime;
            return true;
        }

        internal void OfficerDown()
        {
            if (Heat==Crime.None) return;
            BreakSilence();
            losses++;
            Report(losses>=4 ? Crime.Lockdown : losses>=2 ? Crime.Manhunt : Crime.Killing);
        }

        // Commit the wave at the time of the loss. Further reports cannot postpone it.
        internal void SquadCleared()
        {
            if (Heat==Crime.None || Replacement) return;
            Requested=Heat==Crime.Lockdown ? MaxSquadSize : Heat==Crime.Manhunt ? 3 : 2;
            Remaining=BackupSeconds(Heat);
            Replacement=true;
            Pursued=false;
        }

        public bool UpdatePursuit(bool confirmed,bool visible,bool arresting,float dt,bool suspicious=false)
        {
            if ((!OnScene && !Replacement) || dt<=0) return false;
            Pursued|=confirmed || arresting;
            Cooling=!arresting && !visible && !suspicious;
            if (arresting || (confirmed && visible)) unseen=0;
            else if (Cooling) unseen+=dt;
            while (Heat!=Crime.None && unseen>=QuietSeconds(Heat))
            {
                unseen-=QuietSeconds(Heat);
                Heat--;
            }
            if (Heat!=Crime.None) return false;
            Incidents.Resolve();
            Peak=Crime.None;
            Requested=losses=0;
            Remaining=unseen=0;
            Cooling=Replacement=Pursued=false;
            return true;
        }

        internal void HearGunshot()
        {
            BreakSilence();
            if (OnScene) Pursued=true;
        }

        internal void BreakSilence() { unseen=0; Cooling=false; }

        public void Advance(float dt)
        {
            if (dt<=0 || Remaining<=0) return;
            Remaining=System.Math.Max(0,Remaining-dt);
            if (Remaining<=0) Replacement=false;
        }
    }
}
