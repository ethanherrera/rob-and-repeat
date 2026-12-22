using UnityEngine;

namespace RobAndRepeat
{
    // Shared evidence in street coordinates. No player transform or current hiding spot.
    internal sealed class DistrictSearch
    {
        internal const int Samples=48;
        readonly Vector3[] points=new Vector3[Samples];
        readonly float[] distance=new float[Samples], clearedUntil=new float[Samples];
        readonly int[] assignment=new int[MissionBend.Capacity];
        readonly float[] deadline=new float[MissionBend.Capacity];
        CityRoutes grid;
        Vector3 origin,heading;
        int count,version=-1,scan;
        float age,scanIn;
        bool inspected;
        internal void Reset() => version=-1;

        internal void Begin(CityRoutes routes,Vector3 lead,Vector3 velocity)
        {
            grid=routes;
            origin=lead;
            heading=velocity.sqrMagnitude>.5f ? velocity.normalized : Vector3.zero;
            version=routes.Version;
            age=scanIn=0;
            scan=0;
            inspected=false;
            count=routes.SearchPoints(lead,points,distance);
            System.Array.Fill(assignment,-1);
            System.Array.Clear(clearedUntil,0,clearedUntil.Length);
        }

        internal void Advance(MissionBend city,float dt,Vector3 velocity)
        {
            if (version!=city.Routes.Version) Begin(city.Routes,city.Lead,velocity);
            age+=dt;
            scanIn-=dt;
            if (scanIn>0 || count==0) return;
            scanIn=.25f;
            // Stagger checks over one second, including at maximum Heat.
            for(int slot=0;slot<city.Roster.Length;slot++)
            {
                var cop=city.Roster[slot];
                if (!cop.Ready || cop.Withdrawing)
                {
                    assignment[slot]=-1;
                    continue;
                }
                if (cop.SeesPlayer) continue; // Suspicion is not proof that the area is empty.
                var pos=city.CityPoint(cop.Pivot.position);
                if ((pos-origin).sqrMagnitude<2) inspected=true;
                for(int i=scan;i<count;i+=4)
                {
                    if (clearedUntil[i]>age || (points[i]-pos).sqrMagnitude>100) continue;
                    // Check low enough that a counter or fence can still conceal a crouched player.
                    var target=city.WorldPoint(points[i])+Vector3.up*.85f;
                    if (ActorVision.CanSee(cop.Eyes,cop.Head.forward,target,cop.Body,range:10))
                        Cleared(points[i]);
                }
            }
            scan=(scan+1)%4;
        }

        void Cleared(Vector3 point)
        {
            // A player could double back. Suppress this patch temporarily, never the entire street.
            for(int i=0;i<count;i++)
                if ((point-points[i]).sqrMagnitude<6.25f && grid.Clear(point,points[i])) clearedUntil[i]=age+6;
        }

        internal Vector3 Assign(int slot,int rank,Vector3 position)
        {
            if ((position-origin).sqrMagnitude<2) inspected=true;
            if (!inspected && rank==0)
            {
                assignment[slot]=-1;
                return origin;
            }
            int previous=assignment[slot];
            if (previous>=0 && clearedUntil[previous]<=age)
            {
                if ((position-points[previous]).sqrMagnitude<1.44f && grid.Clear(position,points[previous])) Cleared(points[previous]);
                else if (age<deadline[slot]) return points[previous];
                else clearedUntil[previous]=age+2;
            }
            assignment[slot]=-1;
            float best=float.NegativeInfinity;
            int choice=-1;
            for(int i=0;i<count;i++)
            {
                if (clearedUntil[i]>age) continue;
                float separation=10;
                for(int j=0;j<assignment.Length;j++)
                {
                    int other=assignment[j];
                    if (other<0 || deadline[j]<=age || clearedUntil[other]>age) continue;
                    separation=Mathf.Min(separation,Vector3.Distance(points[i],points[other]));
                }
                if (separation<4) continue;
                // Spread along reachable paths and gradually forget the last observed heading.
                float radius=Mathf.Min(19,5+age*1.7f);
                float direction=Vector3.Dot(heading,(points[i]-origin).normalized);
                float score=direction*Mathf.Max(0,7-age*.65f)+separation*.55f
                    -Mathf.Abs(distance[i]-radius)-Vector3.Distance(position,points[i])*.24f;
                if (score<=best) continue;
                best=score;
                choice=i;
            }
            if (choice<0) return position;
            assignment[slot]=choice;
            deadline[slot]=age+Mathf.Clamp(Vector3.Distance(position,points[choice])*.55f+3,5,18);
            return points[choice];
        }
    }
}
