namespace RobAndRepeat
{
    // Only compare legal visible-pursuit options. Losing a route overrides commitment.
    public sealed class PursuitChoice
    {
        public float FlankScore { get; private set; }
        public bool Available { get; private set; }
        public bool Flanking { get; private set; }
        public float Remaining { get; private set; }
        public void Reset()
        {
            FlankScore=0;
            Available=Flanking=false;
            Remaining=0;
        }

        public bool Choose(ActorProfiles.Patrol profile,bool clearAlternative,float dt,float extraDistance=0)
        {
            Remaining=UnityEngine.Mathf.Max(0,Remaining-dt);
            Available=profile.canFlank && clearAlternative;
            FlankScore=profile.flankScore-UnityEngine.Mathf.Max(0,extraDistance)*profile.detourCost;
            if (!Available)
            {
                if (Flanking) Remaining=profile.reconsiderSeconds;
                Flanking=false;
            }
            else if (Remaining<=0)
            {
                Flanking=FlankScore>profile.chaseScore;
                Remaining=profile.reconsiderSeconds;
            }
            return Flanking;
        }
    }
}
