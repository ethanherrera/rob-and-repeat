namespace RobAndRepeat
{
    public enum Crime { None, Robbery, Assault, Killing }

    // The strongest active report sets Heat. Losing a chase clears it for this visit.
    public sealed class PoliceDispatch
    {
        public const float ResponseSeconds=8f;
        public const float EscapeSeconds=3f;
        float unseen;
        public bool Pursued { get; private set; }
        public Crime Heat { get; private set; }
        public int Requested => Heat==Crime.None ? 0 : Heat==Crime.Robbery ? 1 : 2;
        public float Remaining { get; private set; }
        public bool OnScene => Requested>0 && Remaining<=0;

        public bool Report(Crime crime)
        {
            if (crime<=Heat) return false;
            if (Heat==Crime.None) Remaining=ResponseSeconds;
            Heat=crime;
            return true;
        }

        // Only a confirmed chase starts the escape requirement. A second cop
        // catching sight of the player interrupts the gap even during suspicion.
        public bool UpdatePursuit(bool confirmed,bool visible,bool arresting,float dt)
        {
            if (!OnScene || dt<=0) return false;
            Pursued|=confirmed || arresting;
            if (!Pursued) return false;
            unseen=visible || arresting ? 0 : unseen+dt;
            if (unseen<EscapeSeconds) return false;
            Heat=Crime.None;
            Pursued=false;
            unseen=0;
            return true;
        }

        public void Advance(float dt)
        {
            if (dt>0 && Remaining>0) Remaining=System.Math.Max(0,Remaining-dt);
        }
    }
}
