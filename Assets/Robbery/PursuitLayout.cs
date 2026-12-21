using UnityEngine;

namespace RobAndRepeat
{
    // X and Z are in world space. Grid bounds are cell coordinates.
    public abstract class PursuitLayout
    {
        public abstract RectInt Grid { get; }
        public abstract Vector3 GuardPost { get; }
        public abstract bool CoverExit(Vector3 known,bool holding);
        public abstract bool InOffice(Vector3 point);
        public abstract Vector3 DoorApproach(Vector3 from);
        public abstract Vector3 Arrival(float side,float progress);
        public abstract Vector3 SearchPoint(Vector3 origin,int step,float side,bool unlocked);
    }

    public sealed class CornerShopLayout : PursuitLayout
    {
        public override RectInt Grid => new(-60,-76,120,160);
        public override Vector3 GuardPost => new(.99f,0,-5.65f);
        public override bool InOffice(Vector3 p) =>
            p.z>=4.9f && p.z<=8.6f && p.x>=2.18f && p.x<=5.98f;
        public override Vector3 DoorApproach(Vector3 from) =>
            new(4.08f,0,InOffice(from)?5.55f:4.15f);
        public override Vector3 Arrival(float side,float progress) =>
            new(side*Mathf.Lerp(14,1.48f,progress),0,-6.55f);

        public override bool CoverExit(Vector3 known,bool holding)
        {
            bool inside=Mathf.Abs(known.x)<4.8f && known.z>-4.8f && known.z<4.9f || InOffice(known);
            return inside && known.z>=(holding ? -3.35f : -2f);
        }

        public override Vector3 SearchPoint(Vector3 origin,int step,float side,bool unlocked)
        {
            Vector3 goal=origin;
            if (step>0)
            {
                bool interior=Mathf.Abs(origin.x)<4.8f && Mathf.Abs(origin.z)<4.9f || InOffice(origin);
                if (!interior)
                {
                    float offset=side*(step==1 ? 1.8f : 3.5f);
                    if (Mathf.Abs(origin.x)>4.9f) goal.z=Mathf.Clamp(origin.z+offset,-11,12);
                    else goal.x=Mathf.Clamp(origin.x+offset,-8.5f,8.5f);
                }
                else if (unlocked && origin.z>1 && step==1)
                    goal=InOffice(origin)?new Vector3(4,0,3):new Vector3(4.08f,0,6.1f);
                else if (origin.x<-.6f) goal=new Vector3(-2.5f,0,step==1?2.97f:-2.1f);
                else goal=step==1?new Vector3(2.3f,0,1.6f):new Vector3(-.1f,0,-2.2f);
            }
            return goal;
        }
    }
}
