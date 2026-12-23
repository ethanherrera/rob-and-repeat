using UnityEngine;

namespace RobAndRepeat
{
    internal sealed partial class MissionBend
    {
        internal const float HeatRadius=18;
        readonly bool[] reported=new bool[3];
        readonly float[] onSite=new float[3];
        readonly Vector3[,] posts=new Vector3[3,Capacity];
        readonly System.Collections.Generic.HashSet<Collider> panes=new();
        readonly RaycastHit[] sightHits=new RaycastHit[32];
        internal int Perimeter { get; private set; }=-1;
        internal bool AtReportedShop(Vector3 point)
        {
            for(int i=0;i<shops.Length;i++)
                if (reported[i] && Flat(point-sites[i].localPosition).sqrMagnitude<=HeatRadius*HeatRadius) return true;
            return false;
        }

        internal bool InsideSite(Store shop,Vector3 point) => Interior(point)==System.Array.IndexOf(shops,shop);

        internal int Interior(Vector3 point)
        {
            for(int i=0;i<shops.Length;i++)
            {
                var offset=Flat(point-sites[i].localPosition);
                if (offset.sqrMagnitude<18*18 && shops[i].Inside(Quaternion.Inverse(sites[i].localRotation)*offset)) return i;
            }
            return -1;
        }

        Vector3 Front(int index,float side=0,float depth=7) =>
            sites[index].localPosition+sites[index].localRotation*new Vector3(side,0,-depth);

        void BuildPerimeters()
        {
            for(int i=0;i<shops.Length;i++)
            {
                // Reserve the centre lane for the getaway. Partners watch from opposite sides.
                for(int slot=0;slot<Capacity;slot++)
                {
                    float side=(slot%2==0 ? -1 : 1)*(slot%4<2 ? 4.5f : 8);
                    var point=Front(i,side,slot<4 ? 11 : 15);
                    for(int j=0;j<24 && !Routes.Open(point);j++)
                        point=Front(i,side+Mathf.Sign(side)*(j%3-1),10+slot/4*4+j/3*.5f);
                    posts[i,slot]=point;
                }
            }
        }

        internal Vector3 Post(int slot)=>posts[Perimeter,slot];
        internal Vector3 PerimeterFocus=>Front(Perimeter,0,4.8f);
        internal Vector3 StreetLead=>Perimeter<0 ? Lead : Front(Perimeter);
        bool entrancesExcluded;
        void RecordSite(Vector3 point)
        {
            if (!entrancesExcluded)
            {
                for(int site=0;site<sites.Length;site++)
                    Routes.ExcludeEntrance(Front(site,0,4.8f),sites[site].localRotation*Vector3.right);
                entrancesExcluded=true;
            }
            int i=Interior(point);
            if (i>=0) reported[i]=true;
        }

        void ClearSites()
        {
            System.Array.Clear(reported,0,reported.Length);
            System.Array.Clear(onSite,0,onSite.Length);
            Perimeter=-1;
        }

        internal void TickPerimeter(float dt)
        {
            int i=Perimeter;
            if(i<0) return;
            foreach(var cop in Roster)
            {
                if(!cop.Ready || cop.Withdrawing ||
                    (CityPoint(cop.Pivot.position)-PerimeterFocus).sqrMagnitude>12*12) continue;
                if(onSite[i]==0 && AtReportedShop(CityPoint(transform.position)))
                    Active.OrderSurrender();
                onSite[i]+=dt;
                return;
            }
        }

        internal void OfficerAttacked(Vector3 origin)
        {
            int i=Interior(CityPoint(origin));
            if(i>=0) onSite[i]=Mathf.Max(onSite[i],10);
        }

        internal bool FireAllowed => Perimeter<0 || onSite[Perimeter]>=(Dispatch.Heat switch
        {
            Crime.Lockdown=>2, Crime.Manhunt=>5, _=>8
        });

        internal void AddPane(Collider pane)=>panes.Add(pane);
        internal bool ClearPane(RaycastHit hit) => hit.point.y>1.1f && hit.point.y<2.4f && panes.Contains(hit.collider);

        // Only the glazed band is transparent. Continue checking for shelves, walls and people.
        internal bool ThroughGlass(Vector3 target,Vector3 direction,float distance,Collider observer)
        {
            int count=Physics.RaycastNonAlloc(target,direction,sightHits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(count==sightHits.Length) return false;
            for(int i=0;i<count;i++)
                if(sightHits[i].collider!=observer && !ClearPane(sightHits[i])) return false;
            return true;
        }
    }
}
