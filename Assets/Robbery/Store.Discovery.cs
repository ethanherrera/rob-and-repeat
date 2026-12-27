using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // One dispatch is shared by all Mission Bend sites. Identity follows the victim,
    // while membership uses one horizontal snapshot at the time of the first report.
    internal sealed class BodyIncident
    {
        internal const float Radius=40;
        internal readonly int Id;
        internal readonly Vector3 Center;
        internal Crime Peak;
        internal bool Resolved;
        internal BodyIncident(int id,Vector3 center) { Id=id; Center=center; }
    }

    internal sealed class Evidence
    {
        internal readonly Transform Anchor;
        internal readonly Crime Severity;
        internal readonly Store.Witness Civilian;
        internal readonly CashierRagdoll Ragdoll;
        internal BodyIncident Incident;
        internal bool Present => Anchor && Anchor.gameObject.activeInHierarchy &&
            (Severity!=Crime.Robbery || Civilian.Restrained && !Civilian.Health.Incapacitated);
        internal Vector3 Point => Ragdoll ? Ragdoll.Center : Anchor.position;
        internal bool Reportable => Incident==null || !Incident.Resolved && Severity>Incident.Peak;
        internal Evidence(Transform anchor,Crime severity,Store.Witness civilian=null,CashierRagdoll ragdoll=null)
        {
            Anchor=anchor; Severity=severity; Civilian=civilian; Ragdoll=ragdoll;
        }
    }

    internal sealed class IncidentBook
    {
        internal readonly List<Evidence> Bodies=new();
        int sequence;
        internal Evidence Add(Evidence item)
        {
            for(int i=Bodies.Count-1;i>=0;i--)
                if (!Bodies[i].Present) Bodies.RemoveAt(i);
            // A second hit can turn a downed survivor into a fatality on the same rig.
            if (item.Ragdoll)
                for (int i=Bodies.Count-1;i>=0;i--)
                    if (Bodies[i].Ragdoll==item.Ragdoll)
                    {
                        item.Incident=Bodies[i].Incident;
                        Bodies.RemoveAt(i);
                    }
            Bodies.Add(item);
            return item;
        }

        internal bool Record(Evidence item,Vector3 center)
        {
            if (!item.Reportable) return false;
            if (item.Incident==null)
            {
                var zone=new BodyIncident(++sequence,center);
                foreach(var candidate in Bodies)
                {
                    if (!candidate.Present || candidate.Incident!=null) continue;
                    var delta=candidate.Point-center;
                    delta.y=0;
                    if (delta.sqrMagnitude<=BodyIncident.Radius*BodyIncident.Radius) candidate.Incident=zone;
                }
                item.Incident=zone;
            }
            item.Incident.Peak=item.Severity;
            return true;
        }

        internal void Resolve()
        {
            foreach(var item in Bodies)
                if (item.Incident!=null) item.Incident.Resolved=true;
        }
    }

    public sealed partial class Store
    {
        // A witnessed drag is a new act even if the victim was already reported.
        internal void ObserveDrag(Vector3 eyes,Vector3 body)
        {
            foreach(var w in Witnesses)
                if (!w.Gone && !w.Health.Incapacitated && !w.Call.Panicked && w.Sees(body) && w.Sees(eyes))
                {
                    w.Alarm();
                    w.NoticeDisturbance(eyes);
                }
            if (GuardSees(body) && GuardSees(eyes)) AlertSecurity(eyes,Crime.Robbery);
            foreach(var cop in patrol)
                if (cop.Ready && ActorVision.CanSee(cop.Eyes,cop.Head.forward,body,cop.Body) &&
                    ActorVision.CanSee(cop.Eyes,cop.Head.forward,eyes,cop.Body))
                {
                    ReportCrime(Crime.Robbery);
                    break;
                }
        }

        internal Evidence RegisterBody(Witness w)
        {
            var item=new Evidence(w.Head,w.Health.Incapacitated ? w.Health.Injury : Crime.Robbery,w,w.Inventory.Body);
            return w.Evidence=Dispatch.Incidents.Add(item);
        }

        internal void ReportBody(Evidence item,Vector3 point)
        {
            if (!Dispatch.Incidents.Record(item,point)) return;
            if (CityShop) CityReport(item.Severity,city.CityPoint(point));
            else ReportCrime(item.Severity);
            if (!Dispatch.Pursued) Investigate(point,false);
        }

        void CompleteReport(Witness w)
        {
            if (w.source!=null && w.source.Severity==w.Call.Known)
            {
                ReportBody(w.source,CityShop ? city.WorldPoint(w.reportPoint) : w.reportPoint);
                w.Call.Acknowledge(w.source.Severity);
            }
            else if (CityShop && w.Call.Known==Crime.Assault && w.ShotLocation.HasValue)
            {
                CityReport(Crime.Assault,w.ShotLocation.Value,fromCaller:true);
            }
            else if (Venue) CityReport(w.Call.Known,w.reportPoint,fromCaller:true);
            else ReportCrime(w.Call.Known);
        }

        internal sealed partial class Witness
        {
            internal Evidence Evidence,source;
            internal Vector3 reportPoint;
            Evidence checking;
            readonly HashSet<Evidence> recognized=new();
            Vector3 lastBody;
            float lost,hesitation;
            bool runFromBody,walkingToBody;
            internal bool Dialing => BankGuard ? home.guards.Caller==this && home.GuardCalling : Call.Calling && hesitation<=0 && !Fleeing && !Health.Incapacitated;

            internal void Recognize(Store shop,Evidence item,Vector3 point)
            {
                recognized.RemoveWhere(ExpiredEvidence);
                recognized.Add(item);
                if (!item.Reportable)
                {
                    if (!Call.Panicked)
                    {
                        Actor.Threaten();
                        Vision.Confirm();
                        Call.Startle();
                        recoveringIncident=true;
                        quietTime=2.5f;
                        evacuate=!Employee;
                    }
                    return;
                }
                if (Call.Pending && Call.Known>item.Severity) return;
                if (Call.Pending && Call.Known==item.Severity && source!=null) return;
                Call.NewOffense(item.Severity,shop.LocalReports);
                Alarm(item.Severity);
                source=item;
                reportPoint=shop.CityShop ? shop.city.CityPoint(point) : point;
                NoticeDisturbance(point);
                if (shop.LocalReports>=item.Severity) shop.ReportBody(item,point);
            }

            internal void CancelInspection()
            {
                if (checking==null) return;
                checking=null;
                walkingToBody=false;
                lost=0;
                Returning=true;
                wait=0;
                if (!Call.Panicked) Actor.ShopWalk(false);
                if (!Vision.Confirmed) Vision.ResetSight();
            }

            internal bool InspectBody(Store shop,float dt)
            {
                if (Activity!=WitnessActivity.None || Actor.Recovering || InConversation || recoveringIncident ||
                    Call.Pending || shop.recentShot>0 || Mind.ThreatVisible)
                {
                    CancelInspection();
                    return false;
                }
                if (checking==null)
                {
                    foreach(var item in shop.Dispatch.Incidents.Bodies)
                    {
                        if (item.Civilian==this || !item.Present || recognized.Contains(item) ||
                            Call.Panicked && (!item.Reportable || item.Severity<=Call.Known) ||
                            !Sees(item.Point,item.Civilian?.Body)) continue;
                        checking=item;
                        lastBody=shop.CityShop ? shop.city.CityPoint(item.Point) : item.Point;
                        PauseBrowse();
                        Vision.ResetSight();
                        travelTime=lost=0;
                        break;
                    }
                }
                if (checking==null) return false;
                bool seen=checking.Present && Sees(checking.Point,checking.Civilian?.Body);
                if (seen) { lastBody=shop.CityShop ? shop.city.CityPoint(checking.Point) : checking.Point; lost=0; }
                else if ((lost+=dt)>1.6f) { CancelInspection(); return false; }
                var remembered=shop.CityShop ? shop.city.WorldPoint(lastBody) : lastBody;
                var gap=Floor(remembered-Pivot.position);
                bool nervous=Mind.Type is Persona.Runner or Persona.Coward;
                bool helpful=Mind.Disposition==Disposition.Protector;
                bool approach=(!nervous || helpful) && gap.sqrMagnitude>2.25f && !counterDuty;
                if (approach!=walkingToBody)
                {
                    walkingToBody=approach;
                    if (!Call.Panicked) Actor.ShopWalk(approach);
                }
                if (approach)
                {
                    shop.RefreshNavigation();
                    Travel(shop,Floor(remembered),dt,Employee);
                }
                else
                {
                    if (gap.sqrMagnitude>.01f)
                        Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(-gap),240*dt);
                    lookPitch=Mathf.MoveTowards(lookPitch,24,70*dt);
                }
                float duration=nervous && !helpful ? .55f : approach ? 3f : helpful ? 1.5f : .95f;
                if (Vision.Advance(seen,dt,duration))
                {
                    var item=checking;
                    CancelInspection();
                    Recognize(shop,item,remembered);
                    runFromBody=!Employee && nervous && !helpful && Call.Pending;
                    hesitation=helpful ? 1.65f : .85f;
                    if (Call.Pending) Call.Interrupt();
                    if (Employee && item.Reportable)
                        foreach(var peer in shop.Witnesses)
                            if (peer!=this && peer.Mind.Staff && !peer.Gone && !peer.Health.Incapacitated &&
                                !peer.Down && (peer.Pivot.position-Pivot.position).sqrMagnitude<36)
                                peer.NoticeDisturbance(remembered);
                }
                return true;
            }
        }

        internal sealed partial class Officer
        {
            internal readonly HashSet<Evidence> Examined=new();
        }

        static bool ExpiredEvidence(Evidence item) => !item.Present;

        void CheckResponders()
        {
            foreach(var cop in Responders)
            {
                if (!cop.Ready || !cop.Pivot.gameObject.activeInHierarchy ||
                    (cop==Security ? GuardHostile : Dispatch.Pursued && cop.SeesPlayer)) continue;
                foreach(var item in Dispatch.Incidents.Bodies)
                {
                    if (!item.Present || cop.Examined.Contains(item) ||
                        !ActorVision.CanSee(cop.Eyes,cop.Head.forward,item.Point,cop.Body,item.Civilian?.Body)) continue;
                    cop.Examined.RemoveWhere(ExpiredEvidence);
                    cop.Examined.Add(item);
                    if (item.Severity==Crime.Robbery) item.Civilian.Located=true;
                    if (cop==Security)
                    {
                        guardLead=InteriorLead(item.Point);
                        inspectLead=5;
                        if (item.Reportable) QueueGuardReport(item.Point,item.Severity,item);
                    }
                    else
                    {
                        if (!Dispatch.Pursued) cop.Order(Duty.Investigate,Floor(item.Point));
                        ReportBody(item,item.Point);
                    }
                    break;
                }
            }
        }
    }
}
