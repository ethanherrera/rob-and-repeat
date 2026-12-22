using UnityEngine;

namespace RobAndRepeat
{
    // The response budget includes officers securing the area. Only a subset close in.
    internal sealed class CityPursuit
    {
        readonly int[] ranks=new int[MissionBend.Capacity];
        readonly float[] scores=new float[MissionBend.Capacity];
        internal static float CoolingRate(Crime heat)
        {
            float seconds=heat switch
            {
                Crime.Robbery=>5, Crime.Assault=>6, Crime.Killing=>8,
                Crime.Manhunt=>10, Crime.Lockdown=>12, _=>0
            };
            return seconds>0 ? PoliceDispatch.QuietSeconds(heat)/seconds : 1;
        }

        internal static int Limit(Crime heat) => heat switch
        {
            Crime.Robbery=>1, Crime.Assault or Crime.Killing=>2,
            Crime.Manhunt=>3, Crime.Lockdown=>4, _=>0
        };
        internal CityPursuit() => Reset();
        internal void Reset() => System.Array.Fill(ranks,-1);
        internal int Rank(int slot) => ranks[slot];

        internal void Select(MissionBend city)
        {
            for(int i=0;i<ranks.Length;i++)
            {
                var cop=city.Roster[i];
                if (!cop.Ready || cop.Withdrawing) scores[i]=float.PositiveInfinity;
                else
                {
                    // Prefer personal contact over a radio fix. Small advantages don't swap roles.
                    float metres=Vector3.Distance(city.CityPoint(cop.Pivot.position),city.Lead);
                    scores[i]=metres-(cop.SeesPlayer ? 10 : 0)-(ranks[i]==0 ? 3 : ranks[i]>0 ? 1 : 0);
                }
            }
            Reset();
            for(int rank=0;rank<Limit(city.Dispatch.Heat);rank++)
            {
                int best=-1;
                for(int i=0;i<scores.Length;i++)
                    if (scores[i]<(best<0 ? float.PositiveInfinity : scores[best])) best=i;
                if (best<0) break;
                ranks[best]=rank;
                scores[best]=float.PositiveInfinity;
            }
        }
    }

    // A glimpse after a break in contact is different from continuous tracking.
    internal struct CitySight
    {
        float lost,glimpse;
        bool following;
        internal float Range => following ? 22 : 16;
        internal bool Track(bool seen,bool pursued,float distance,float dt)
        {
            if (!seen)
            {
                glimpse=0;
                lost+=dt;
                if (lost>=.55f) following=false;
                return false;
            }
            lost=0;
            glimpse+=dt;
            if (pursued && (distance<=5 || glimpse>=.4f)) following=true;
            return !pursued || following;
        }
    }
}
