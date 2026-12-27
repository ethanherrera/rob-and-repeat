using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // Stable district coordinates. Flood backwards from a report once for the whole
    // squad. Also gives real walking distances for choosing connected approaches.
    internal sealed class CityRoutes
    {
        const int Width=881, Height=521, Count=Width*Height;
        const float Cell=.25f, Headroom=1.94f, MaxStep=.21f;
        internal const float MinMoveSquared=.00001f;
        readonly Vector3 Origin=MissionBend.Offset+new Vector3(0,0,-140);
        readonly bool[] walls=new bool[Count], blocked=new bool[Count];
        readonly int[] queue=new int[Count], next=new int[Count], distance=new int[Count], stamp=new int[Count];
        readonly List<BoxCollider> doors=new();
        readonly List<Quaternion> angles=new();
        readonly Transform streets;
        int version,source=-1,read,end;
        internal int Version { get; private set; }

        readonly float[] pavement;
        readonly bool[] exterior;
        readonly List<Vector3> slides=new();

        // Response is on the entry level, like the streets surrounding San Rosario
        // shops. Never project an officer across water or onto a ceiling. Only the
        // exported floor slabs support this grid. Doors remain live obstacles.
        internal CityRoutes(Transform world,Vector3 approach)
        {
            streets=world;
            Origin=new Vector3(-60,0,-50);
            pavement=new float[Count];
            System.Array.Fill(walls,true);
            var boxes=world.GetComponentsInChildren<BoxCollider>();
            foreach (var box in boxes)
            {
                if (box.transform.parent!=world || box.isTrigger || !box.enabled) continue;
                var b=box.bounds;
                // Include the ship's sloping gangway and its low pier. Do not
                // treat the submerged hold or steep stair undersides as streets.
                var normal=box.transform.up;
                if (b.max.y< -2.05f || b.max.y>.17f || normal.y<.98f) continue;
                var top=box.transform.TransformPoint(box.center+Vector3.up*(box.size.y*.5f));
                for (int z=Mathf.Max(1,Z(b.min));z<=Mathf.Min(Height-2,Z(b.max));z++)
                    for (int x=Mathf.Max(1,X(b.min));x<=Mathf.Min(Width-2,X(b.max));x++)
                    {
                        int k=z*Width+x;
                        var sample=Point(k);
                        sample.y=Vector3.Dot(normal,top-sample)/normal.y;
                        var pos=box.transform.InverseTransformPoint(sample)-box.center;
                        if (Mathf.Abs(pos.x)>box.size.x*.5f || Mathf.Abs(pos.z)>box.size.z*.5f) continue;
                        if (walls[k] || pavement[k]<sample.y) pavement[k]=sample.y;
                        walls[k]=false;
                    }
            }
            foreach (var box in boxes)
            {
                if (!box.enabled || box.isTrigger ||
                    (Physics.DefaultRaycastLayers & (1<<box.gameObject.layer))==0) continue;
                var bounds=box.bounds;
                if (bounds.max.y<=.17f)
                {
                    // The top of a solid on a lower pier can be below deck level.
                    // Leave body clearance beside it wherever it rises above a step.
                    if (box.transform.parent==world && bounds.max.y>=-2.05f && box.size.y>MaxStep &&
                        box.transform.up.y>.999f) Paint(box,walls,bounds.max.y);
                }
                else if (bounds.min.y>=Headroom)
                {
                    if (box.transform.parent==world) Paint(box,blocked);
                }
                else if (box.transform.parent==world) Paint(box,walls);
                else
                {
                    doors.Add(box);
                    angles.Add(default);
                    slides.Add(default);
                }
            }
            // Trace the outdoor approach once, before anyone opens a door. Include
            // roofs in this flood so an open loading bay or skylight can't turn an
            // indoor floor into a spawn point. Walking still uses the live doors.
            for(int i=0;i<Count;i++) blocked[i]|=walls[i];
            foreach(var door in doors) Paint(door,blocked);
            Focus(approach);
            while(read<end) Expand();
            exterior=new bool[Count];
            for(int i=0;i<end;i++) exterior[queue[i]]=true;
            Refresh();
        }

        internal bool Exterior(Vector3 point)=>exterior[Index(point)];

        internal Vector3 Supported(Vector3 point)
        {
            if (pavement!=null) point.y=pavement[Index(point)];
            return point;
        }

        internal CityRoutes(Transform root,Store[] shops,BoxCollider vault=null)
        {
            streets=root;
            if(vault) doors.Add(vault);
            var ignore=new HashSet<BoxCollider>();
            foreach(var shop in shops) shop.CityColliders(ignore,doors);
            foreach(var box in root.GetComponentsInChildren<BoxCollider>())
                if (box.enabled && !box.isTrigger && !ignore.Contains(box) && !doors.Contains(box) &&
                    (Physics.DefaultRaycastLayers & (1<<box.gameObject.layer))!=0 &&
                    box.bounds.max.y>.08f && box.bounds.min.y<1.82f) Paint(box,walls);
            for(int i=0;i<Count;i++)
                if (i%Width==0 || i%Width==Width-1 || i<Width || i>=Count-Width) walls[i]=true;
            foreach(var door in doors) angles.Add(default);
            Refresh();
        }

        // The district patrol grid is independent of player collision and indoor guard routes.
        // Seal only the route through each storefront when the first response begins.
        internal void ExcludeEntrance(Vector3 door,Vector3 across)
        {
            for(int i=-12;i<=12;i++)
                for(int j=-2;j<=2;j++)
                {
                    int k=Index(door+across*(i*Cell*.5f)+Vector3.Cross(Vector3.up,across)*(j*Cell*.5f));
                    walls[k]=blocked[k]=true;
                }
            source=-1;
            Version++;
        }

        internal void Refresh(bool force=false)
        {
            bool changed=force || Version==0;
            for(int i=0;i<doors.Count;i++)
            {
                var angle=doors[i].enabled ? doors[i].transform.parent.localRotation : default;
                if (angles[i]==angle && (pavement==null || slides[i]==doors[i].transform.position)) continue;
                if (pavement!=null) slides[i]=doors[i].transform.position;
                angles[i]=angle;
                changed=true;
            }
            if (!changed) return;
            walls.CopyTo(blocked,0);
            foreach(var door in doors) if(door.enabled) Paint(door,blocked);
            source=-1;
            Version++;
        }

        void Paint(BoxCollider box,bool[] mask,float? top=null)
        {
            var t=box.transform;
            var center=streets.InverseTransformPoint(t.TransformPoint(box.center));
            var half=Vector3.Scale(t.lossyScale,box.size)*.5f;
            var across=streets.InverseTransformDirection(t.right);
            var along=streets.InverseTransformDirection(t.forward);
            // Half the diagonal of the officer's .58 x .39 m body on venue routes.
            float padding=pavement==null ? .30f : .35f;
            float w=Mathf.Abs(half.x)+padding,d=Mathf.Abs(half.z)+padding;
            int radius=Mathf.CeilToInt((w+d)/Cell);
            int cx=X(center),cz=Z(center);
            for(int z=Mathf.Max(0,cz-radius);z<=Mathf.Min(Height-1,cz+radius);z++)
                for(int x=Mathf.Max(0,cx-radius);x<=Mathf.Min(Width-1,cx+radius);x++)
                {
                    int k=z*Width+x;
                    if (top.HasValue && pavement[k]+MaxStep>=top.Value) continue;
                    var v=Point(k)-center;
                    if (Mathf.Abs(Vector3.Dot(v,across))<=w && Mathf.Abs(Vector3.Dot(v,along))<=d) mask[k]=true;
                }
        }

        int X(Vector3 p)=>Mathf.RoundToInt((p.x-Origin.x)/Cell);
        int Z(Vector3 p)=>Mathf.RoundToInt((p.z-Origin.z)/Cell);
        Vector3 Point(int k)=>Origin+new Vector3(k%Width,0,k/Width)*Cell;
        int Index(Vector3 p)=>Mathf.Clamp(Z(p),0,Height-1)*Width+Mathf.Clamp(X(p),0,Width-1);
        internal bool Open(Vector3 p)=>!blocked[Index(p)];
        bool CanStep(int from,int to)=>!blocked[to] &&
            (pavement==null || Mathf.Abs(pavement[to]-pavement[from])<=MaxStep);

        internal bool CanWalk(Vector3 a,Vector3 b)
        {
            if (!Clear(a,b)) return false;
            if (pavement==null) return true;
            // Movement between samples must clear the grid points on both
            // sides. Keep the same centre tolerance as the mover so a final
            // sub-step cannot strand an officer at a single-cell doorway.
            float half=Cell*.5f-Mathf.Sqrt(MinMoveSquared);
            var left=new Vector3(-half,0,half);
            var right=new Vector3(half,0,half);
            return Clear(a+left,b+left) && Clear(a-left,b-left) &&
                   Clear(a+right,b+right) && Clear(a-right,b-right);
        }

        internal bool Clear(Vector3 a,Vector3 b)
        {
            // Visit every crossed cell in order. Sampling can miss a clipped
            // corner on a long waypoint, then reject the first short step forever.
            int k=Index(a),last=Index(b);
            if (blocked[k]) return false;
            int x=k%Width,z=k/Width,tx=last%Width,tz=last/Width;
            int sx=tx>x ? 1 : -1,sz=tz>z ? 1 : -1;
            float dx=Mathf.Abs(b.x-a.x),dz=Mathf.Abs(b.z-a.z);
            float edgeX=(Origin.x+(x+.5f*sx)*Cell-a.x)*sx;
            float edgeZ=(Origin.z+(z+.5f*sz)*Cell-a.z)*sz;
            while(k!=last)
            {
                int previous=k;
                if (z==tz || x!=tx && edgeX*dz<edgeZ*dx)
                {
                    x+=sx;
                    k+=sx;
                    edgeX+=Cell;
                }
                else
                {
                    z+=sz;
                    k+=sz*Width;
                    edgeZ+=Cell;
                }
                if (!CanStep(previous,k)) return false;
            }
            return true;
        }

        int Nearest(Vector3 p)
        {
            int k=Index(p);
            if (!blocked[k]) return k;
            for(int r=1;r<=18;r++)
                for(int i=-r;i<=r;i++)
                    for(int side=-1;side<=1;side+=2)
                    {
                        int a=Index(p+new Vector3(i,0,r*side)*Cell);
                        if (!blocked[a]) return a;
                        int b=Index(p+new Vector3(r*side,0,i)*Cell);
                        if (!blocked[b]) return b;
                    }
            return -1;
        }

        internal void Focus(Vector3 goal)
        {
            int k=Nearest(goal);
            if (source==k && k>=0) return;
            source=k;
            version++;
            read=end=0;
            if (k<0) return;
            stamp[k]=version;
            next[k]=k;
            distance[k]=0;
            queue[end++]=k;
        }

        void Visit(int k,int parent)
        {
            if (stamp[k]==version || !CanStep(parent,k)) return;
            stamp[k]=version;
            distance[k]=distance[parent]+1;
            next[k]=parent;
            queue[end++]=k;
        }

        void Expand()
        {
            int k=queue[read++];
            Visit(k-1,k); Visit(k+1,k); Visit(k-Width,k); Visit(k+Width,k);
        }

        // The breadth-first queue is ordered by walking distance. Sample each ring
        // evenly so a solid wall cannot turn a short straight-line guess into a long detour.
        internal int SearchPoints(Vector3 lead,Vector3[] points,float[] metres)
        {
            Focus(lead);
            int count=0;
            for(int ring=0;ring<4;ring++)
            {
                int radius=Mathf.RoundToInt((5+5*ring)/Cell);
                while(read<end && distance[queue[read]]<radius) Expand();
                int first=LowerBound(radius-Mathf.RoundToInt(1/Cell));
                int length=LowerBound(radius)-first;
                int samples=Mathf.Min(points.Length/4,length);
                for(int i=0;i<samples;i++)
                {
                    int k=queue[first+(2*i+1)*length/(2*samples)];
                    points[count]=Point(k);
                    metres[count++]=distance[k]*Cell;
                }
            }
            return count;
        }

        // Sample a band of walking distances. The caller checks visibility and separation.
        internal bool Candidate(System.Random random,float near,float far,out Vector3 result)
        {
            while(read<end && distance[queue[read]]*Cell<far) Expand();
            int lo=LowerBound(Mathf.CeilToInt(near/Cell));
            int limit=LowerBound(Mathf.CeilToInt(far/Cell));
            result=lo<limit ? Point(queue[random.Next(lo,limit)]) : default;
            return lo<limit;
        }

        int LowerBound(int steps)
        {
            int lo=0,hi=read;
            while(lo<hi)
            {
                int mid=(lo+hi)/2;
                if (distance[queue[mid]]<steps) lo=mid+1;
                else hi=mid;
            }
            return lo;
        }

        internal Vector3 Next(Vector3 from,Vector3 goal)
        {
            if (CanWalk(from,goal)) return goal;
            Focus(goal);
            int k=Nearest(from);
            if (source<0 || k<0) return from;
            while(read<end && stamp[k]!=version) Expand();
            if (stamp[k]!=version) return from;
            int step=k;
            for(int i=0;i<36 && step!=source;i++)
            {
                int further=next[step];
                if (!CanWalk(from,Point(further))) break;
                step=further;
            }
            return Point(step);
        }
    }
}
