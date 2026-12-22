using UnityEngine;

namespace RobAndRepeat
{
    // Flat shop and street. Rasterize the same boxes that constrain the player.
    // Both officers reuse the scratch space. Only doors change during pursuit.
    internal sealed class PursuitMap
    {
        const float Cell=.16f, Clearance=.28f;
        readonly int Width,Height,Count;
        readonly RectInt grid;
        readonly bool[] solid,seen;
        readonly int[] queue,parent;
        readonly BoxCollider[] doors;
        readonly Bounds[] walls;
        int count;
        internal int Version { get; private set; }

        int X(float x)=>Mathf.Clamp(Mathf.RoundToInt(x/Cell)-grid.xMin,1,Width-2);
        int Z(float z)=>Mathf.Clamp(Mathf.RoundToInt(z/Cell)-grid.yMin,1,Height-2);
        int Index(Vector3 p)=>Z(p.z)*Width+X(p.x);
        Vector3 Point(int i)=>new Vector3((i%Width+grid.xMin)*Cell,0,(i/Width+grid.yMin)*Cell);

        public PursuitMap(RectInt grid,Transform root,BoxCollider door,BoxCollider safeDoor,Store.Witness[] people,Store.Officer[] patrol,params BoxCollider[] extra)
        {
            if (grid.width<3 || grid.height<3) throw new System.ArgumentOutOfRangeException(nameof(grid));
            this.grid=grid;
            Width=grid.width;
            Height=grid.height;
            Count=checked(Width*Height);
            solid=new bool[Count];
            seen=new bool[Count];
            queue=new int[Count];
            parent=new int[Count];
            var boxes=root.GetComponentsInChildren<BoxCollider>();
            doors=new BoxCollider[extra.Length+2];
            doors[0]=door;
            doors[1]=safeDoor;
            extra.CopyTo(doors,2);
            walls=new Bounds[boxes.Length+doors.Length];
            foreach(var box in boxes)
            {
                if (box.isTrigger || System.Array.IndexOf(doors,box)>=0 || (Physics.DefaultRaycastLayers & (1<<box.gameObject.layer))==0) continue;
                bool actor=false;
                foreach(var witness in people) actor|=box==witness.Body;
                foreach(var cop in patrol) actor|=box==cop.Body;
                if (actor || box.TryGetComponent<DroppedItem>(out _) || box.bounds.max.y<.08f || box.bounds.min.y>1.85f) continue;
                var bounds=Expanded(box);
                walls[count++]=bounds;
                Mark(bounds,solid);
            }
            RefreshDoors();
            for(int i=0;i<Count;i++)
                if (i%Width==0 || i%Width==Width-1 || i<Width || i>=Count-Width) solid[i]=true;
        }

        internal void RefreshDoors()
        {
            for (int i=0;i<doors.Length;i++)
            {
                var bounds=Expanded(doors[i]);
                if (walls[count+i]==bounds) continue;
                walls[count+i]=bounds;
                Version++;
            }
        }

        static Bounds Expanded(BoxCollider box)
        {
            var b=box.bounds;
            b.center=new Vector3(b.center.x,0,b.center.z);
            b.Expand(2*Clearance);
            return b;
        }

        void Mark(Bounds b,bool[] cells)
        {
            var lo=b.min;
            var hi=b.max;
            for(int z=Z(lo.z);z<=Z(hi.z);z++)
                for(int x=X(lo.x);x<=X(hi.x);x++)
                    if (b.Contains(Point(z*Width+x))) cells[z*Width+x]=true;
        }

        internal bool Clear(Vector3 from,Vector3 to)
        {
            var ray=new Ray(from,to-from);
            float length=Vector3.Distance(from,to);
            for(int i=0;i<count+doors.Length;i++)
                if (walls[i].IntersectRay(ray,out float d) && d<=length) return false;
            return true;
        }

        // Return the farthest directly reachable point on a shortest grid route.
        // A closed office or a player on a counter leaves the nearest reachable cell as the goal.
        public Vector3 Next(Vector3 from,Vector3 goal)
        {
            if (Clear(from,goal)) return goal;
            System.Array.Copy(solid,seen,Count);
            for (int i=0;i<doors.Length;i++) Mark(walls[count+i],seen);
            int start=Index(from), target=Index(goal), best=start, tail=1;
            float distance=(Point(start)-goal).sqrMagnitude;
            seen[start]=true;
            queue[0]=start;
            for(int head=0;head<tail;head++)
            {
                int i=queue[head];
                if (i==target) { best=i; break; }
                float gap=(Point(i)-goal).sqrMagnitude;
                if (gap<distance) { best=i; distance=gap; }
                Visit(i-1,i); Visit(i+1,i); Visit(i-Width,i); Visit(i+Width,i);
            }
            while(best!=start)
            {
                var p=Point(best);
                if (Clear(from,p)) return p;
                best=parent[best];
            }
            return from;

            void Visit(int next,int previous)
            {
                if (seen[next]) return;
                seen[next]=true;
                parent[next]=previous;
                queue[tail++]=next;
            }
        }
    }
}
