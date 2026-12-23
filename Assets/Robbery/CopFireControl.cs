using UnityEngine;

namespace RobAndRepeat
{
    // One warning and burst at a time. A waiting cop still moves and reloads.
    internal sealed class CopFireControl
    {
        internal const float Handoff=.6f;
        int owner=-1,next;
        float wait;

        internal void Reset() { owner=-1; next=0; wait=0; }

        internal int Step(CopPistol[] guns,System.ReadOnlySpan<bool> clear,float dt,float gap=Handoff)
        {
            if (dt<=0) return -1;
            wait=Mathf.Max(0,wait-dt);
            if (owner>=0 && !guns[owner].Tracking) owner=-1;
            if (owner<0 && wait<=0)
            {
                for (int j=0;j<guns.Length;j++)
                {
                    int i=(next+j)%guns.Length;
                    var gun=guns[i];
                    if (!clear[i] || (!gun.Tracking && gun.State!=CopPistol.Phase.Ready && gun.Remaining>dt)) continue;
                    owner=i;
                    next=(i+1)%guns.Length;
                    break;
                }
            }
            int fired=-1;
            for (int i=0;i<guns.Length;i++)
            {
                if (guns[i].Advance(dt,i==owner && clear[i])) fired=i;
            }
            if (owner>=0 && !guns[owner].Tracking)
            {
                if (fired>=0) wait=gap;
                owner=-1;
            }
            return fired;
        }
    }

    internal struct CopAim
    {
        internal const float Lag=.077f;
        internal Vector3 Point { get; private set; }
        bool acquired;
        Vector3 previous;
        internal void Observe(Vector3 target,bool visible,float dt,float lag=Lag)
        {
            if (!visible) { acquired=false; return; }
            if (!acquired || lag<=0) Point=target;
            else if (dt>0)
            {
                // Integrate the target's linear motion over this frame rather than
                // assuming it spent the entire interval at its newest position.
                float decay=Mathf.Exp(-dt/lag);
                Point=target+(Point-previous)*decay-(target-previous)*(lag*(1-decay)/dt);
            }
            previous=target;
            acquired=true;
        }

        // Triangular lateral spread calibrated to the previous stationary probabilities
        // for a 28 cm radius. Movement now matters through the actual tracked ray.
        internal Vector3 Shot(Vector3 origin,bool moving,float skill=1)
        {
            var dir=Point-origin;
            float accuracy=CopPistol.Accuracy(dir.magnitude,moving)*skill;
            float width=.28f/(1-Mathf.Sqrt(1-accuracy));
            return Point+Vector3.Cross(Vector3.up,dir).normalized*((Random.value-Random.value)*width);
        }

        // Distance to the live vertical capsule, independent of the physics proxy's
        // fixed update. Compare with the first world hit before applying damage.
        internal static float Entry(Ray ray,Vector3 center,float radius,float height)
        {
            Vector3 p=ray.origin-center,d=ray.direction;
            float half=Mathf.Max(0,height*.5f-radius);
            float a=d.x*d.x+d.z*d.z,b=p.x*d.x+p.z*d.z;
            float c=p.x*p.x+p.z*p.z-radius*radius;
            float disc=b*b-a*c;
            if (a>1e-7f && disc>=0)
            {
                float t=(-b-Mathf.Sqrt(disc))/a;
                if (t>=0 && Mathf.Abs(p.y+t*d.y)<=half) return t;
            }
            float Sphere(Vector3 offset)
            {
                float dot=Vector3.Dot(offset,d);
                float sq=dot*dot-offset.sqrMagnitude+radius*radius;
                return sq>=0 && dot<0 ? Mathf.Max(0,-dot-Mathf.Sqrt(sq)) : float.PositiveInfinity;
            }
            return Mathf.Min(Sphere(p-Vector3.up*half),Sphere(p+Vector3.up*half));
        }
    }
}
