using UnityEngine;

namespace RobAndRepeat
{
    internal sealed partial class MissionBend
    {
        internal const float HeatRadius=18;
        // Bank residents share the district grid, while officers contain the street entrance.
        internal const int BankSite=3;
        readonly bool[] reported=new bool[BankSite+1];
        readonly float[] onSite=new float[BankSite+1];
        readonly Vector3[,] posts=new Vector3[BankSite+1,Capacity];
        internal int Perimeter { get; private set; }=-1;
        internal bool AtReportedShop(Vector3 point)
        {
            if (VenueRoot) return false;
            if(reported[BankSite] && (InBank(point) || Flat(point-BankEntrance).sqrMagnitude<=HeatRadius*HeatRadius)) return true;
            for(int i=0;i<shops.Length;i++)
                if (reported[i] && Flat(point-sites[i].localPosition).sqrMagnitude<=HeatRadius*HeatRadius) return true;
            return false;
        }

        internal bool InsideSite(Store shop,Vector3 point) => Interior(point)==(shop.AtBank ? BankSite : System.Array.IndexOf(shops,shop));

        internal static bool InBank(Vector3 point)
        {
            var local=point-BankEntrance;
            return Mathf.Abs(local.x)<11 && local.z<=0 && local.z> -27.7f;
        }

        internal int Interior(Vector3 point)
        {
            if (VenueRoot) return -1;
            if(InBank(point)) return BankSite;
            for(int i=0;i<shops.Length;i++)
            {
                var offset=Flat(point-sites[i].localPosition);
                if (offset.sqrMagnitude<18*18 && shops[i].Inside(Quaternion.Inverse(sites[i].localRotation)*offset)) return i;
            }
            return -1;
        }

        Vector3 Front(int index,float side=0,float depth=7) =>
            index==BankSite ? BankEntrance+new Vector3(side,0,depth-4.8f) :
            sites[index].localPosition+sites[index].localRotation*new Vector3(side,0,-depth);

        void BuildPerimeters()
        {
            for(int i=0;i<reported.Length;i++)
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
            if (VenueRoot) return;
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
    }
}
