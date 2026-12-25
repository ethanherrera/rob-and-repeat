using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        Witness visitor,host;
        float socialWait=3,meeting,chat;
        int nextVisitor;
        bool customerPair;
        internal Witness Speaker => chat>0 && visitor.CanChat && host.CanChat ?
            ((int)(chat/1.15f)%2==0 ? host : visitor) : null;
        internal Witness Listener => Speaker==host ? visitor : host;

        // One pair at a time. Approach the other shopper or the public side
        // of a service counter, then return to the interrupted browsing route.
        void SocialStep(float dt)
        {
            if (visitor==null)
            {
                socialWait-=dt;
                if (socialWait>0 || Dispatch.Heat!=Crime.None) return;
                socialWait=1;
                foreach(var w in Witnesses) if (w.Call.Panicked && !w.Gone && !w.Health.Incapacitated) return;
                int n=Witnesses.Length;
                for(int i=0;i<n && visitor==null;i++)
                {
                    int index=(nextVisitor+i)%n;
                    var a=Witnesses[index];
                    if (a.Bank || a.Mind.Staff || !a.CanChat || a.Returning) continue;
                    float best=float.PositiveInfinity;
                    for(int j=0;j<n;j++)
                    {
                        var b=Witnesses[j];
                        if (b.Bank || a==b || b.Mind.Staff==customerPair || !b.CanChat || Restricted(b.Pivot.position)) continue;
                        float distance=(a.Pivot.position-b.Pivot.position).sqrMagnitude;
                        if (distance>=best) continue;
                        visitor=a;
                        host=b;
                        best=distance;
                    }
                    if (visitor!=null) nextVisitor=(index+1)%n;
                }
                if (visitor==null) { customerPair=!customerPair; return; }
                RefreshNavigation();
                meeting=0;
                host.PauseBrowse();
                visitor.Returning=true;
                visitor.Actor.ShopWalk(true);
            }
            foreach(var w in Witnesses)
                if (w.Call.Panicked && !w.Gone && !w.Health.Incapacitated) { EndChat(); return; }
            if (!visitor.CanChat || !host.CanChat || Dispatch.Heat!=Crime.None || (meeting+=dt)>13)
            {
                EndChat();
                return;
            }
            if (chat<=0)
            {
                var dest=host.Pivot.position;
                if ((visitor.Pivot.position-dest).sqrMagnitude>2.35f*2.35f ||
                    Physics.Linecast(visitor.Head.position,host.Head.position,out var hit,Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && hit.collider!=host.Body)
                {
                    visitor.Travel(this,dest,dt,false);
                    return;
                }
                visitor.Actor.ShopWalk(false);
                chat=3.45f;
            }
            visitor.Face(host,dt);
            host.Face(visitor,dt);
            visitor.Gesturing=Speaker==visitor;
            host.Gesturing=Speaker==host;
            chat-=dt;
            if (chat<=0) EndChat();
        }

        void EndChat()
        {
            visitor.ResumeBrowse();
            host.ResumeBrowse();
            visitor=host=null;
            chat=0;
            customerPair=!customerPair;
            socialWait=3.5f;
        }

        internal sealed partial class Witness
        {
            internal Vector3 Mouth => (left.position+right.position)*.5f-Vector3.up*.085f;
            internal bool Returning;
            internal bool CanChat => !Call.Panicked && !Health.Incapacitated && Activity==WitnessActivity.None &&
                !Actor.Recovering && Vision.Suspicion==0 && (!counterDuty || Actor.CanCompliment || wait<=0);
            internal bool InConversation,Gesturing;
            internal void PauseBrowse()
            {
                if (wait<=0) Actor.ShopWalk(false);
            }
            internal void Face(Witness other,float dt)
            {
                InConversation=true;
                var away=Pivot.position-other.Pivot.position;
                if (away.sqrMagnitude>.001f)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(away),320*dt);
            }
            internal void ResumeBrowse()
            {
                Gesturing=InConversation=false;
                if (Call.Panicked || Health.Incapacitated || Activity!=WitnessActivity.None) return;
                if (Returning) wait=0;
                if (wait<=0) Actor.ShopWalk(true);
            }
            Vector3 travelPoint;
            float travelTime;
            int travelVersion;
            internal bool Travel(Store shop,Vector3 dest,float dt,bool staff)
            {
                var pos=Pivot.position;
                if ((pos-dest).sqrMagnitude<.18f) return true;
                var goal=staff ? shop.StaffRoute(pos,dest) : dest;
                travelTime-=dt;
                if (travelTime<=0 || travelVersion!=shop.map.Version || (pos-travelPoint).sqrMagnitude<.0025f)
                {
                    travelPoint=shop.map.Next(pos,goal);
                    travelTime=.2f;
                    travelVersion=shop.map.Version;
                }
                var delta=travelPoint-pos;
                if (delta.sqrMagnitude<.00001f) return false;
                var facing=Quaternion.LookRotation(-delta);
                Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,facing,320*dt);
                if (Quaternion.Angle(Pivot.rotation,facing)>40) return false;
                var move=AvoidPlayer(pos,Vector3.ClampMagnitude(delta,shop.TravelDistance(Profile.walkSpeed,dt,Health)),Floor(shop.transform.position));
                if (!AllowedInRoom(shop,pos+move) || !staff && !shop.Restricted(pos) && shop.Restricted(pos+move)) return false;
                if (move.sqrMagnitude<.000001f || !shop.map.Clear(pos,pos+move)) return false;
                Pivot.position+=move;
                steps.Advance(Pivot,move,.6f);
                return false;
            }
        }
    }
}
