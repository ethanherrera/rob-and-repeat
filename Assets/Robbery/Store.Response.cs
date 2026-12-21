using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal enum Duty { Hold, Investigate, Search, Chase, Guard, Flank, Rescue }
        readonly PursuitLayout layout=new CornerShopLayout();
        CopTactics tactics;
        Vector3 lead;
        float leadTime;
        int leadId;
        bool playerLead;
        float reportCooldown;

#if UNITY_EDITOR
        internal string TeamTarget => Dispatch.Pursued ? $"Last known {lastSeen.x:F1}, {lastSeen.z:F1}" :
            leadTime>0 ? $"Lead {lead.x:F1}, {lead.z:F1}" : "No shared target";
#endif
        static Vector3 Floor(Vector3 p) => new(p.x,0,p.z);

        void Investigate(Vector3 point,bool aboutPlayer)
        {
            point=Floor(point);
            if ((point-lead).sqrMagnitude>.16f || leadTime<=0) leadId++;
            lead=point;
            leadTime=9;
            playerLead=aboutPlayer;
        }

        void Noise(Vector3 point,float radius)
        {
            if (Dispatch.Heat==Crime.None) return;
            foreach(var cop in patrol)
                if (cop.Ready && (cop.Pivot.position-point).sqrMagnitude<=radius*radius)
                {
                    Investigate(point,true);
                    return;
                }
        }

        // A shout supplies a location, never a cop's visual confirmation or arrest contact.
        void GatherClues(bool visible,float dt)
        {
            reportCooldown-=dt;
            if (Dispatch.OnScene) leadTime=Mathf.Max(0,leadTime-dt);
            foreach(var w in Witnesses)
            {
                if (w.Gone) continue;
                if (w.Health.Dead || w.Restrained)
                {
                    if (w.Located) continue;
                    foreach(var cop in patrol)
                    {
                        if (!cop.Ready || !ActorVision.CanSee(cop.Eyes,cop.Head.forward,w.Head.position,cop.Body,w.Body)) continue;
                        w.Located=true;
                        if (w.Health.Dead)
                        {
                            ReportCrime(Crime.Killing);
                            if (!visible && !Dispatch.Pursued) Investigate(w.Head.position,false);
                        }
                        break;
                    }
                    continue;
                }
                if (visible || reportCooldown>0 || !w.Call.Panicked || w.Actor.Recovering ||
                    (w.Activity!=WitnessActivity.None && !w.Fleeing) || !w.Sees(transform.position)) continue;
                foreach(var cop in patrol)
                {
                    if (!cop.Ready || (cop.Eyes-w.Head.position).sqrMagnitude>49 ||
                        Physics.Linecast(w.Head.position,cop.Eyes,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                    Investigate(transform.position,true);
                    reportCooldown=1;
                    break;
                }
            }
        }

        // Route through the staff doorway only when the lock has already been picked.
        Vector3 DoorRoute(Vector3 from,Vector3 destination)
        {
            if (layout.InOffice(from)==layout.InOffice(destination) || staffOpen) return destination;
            var approach=layout.DoorApproach(from);
            if (doorLock.Solved && (from-approach).sqrMagnitude<1f && map.Clear(from,approach))
            {
                staffOpen=true;
                if (staffDoorSound.clip) staffDoorSound.Play();
            }
            return approach;
        }

        void Coordinate(bool alerted,bool visible,float dt)
        {
            bool pair=patrol[0].Ready && patrol[1].Ready;
            GatherClues(visible,dt);
            if (alerted && visible)
            {
                lastSeen=Floor(transform.position);
                leadTime=0;
            }
            else if (alerted && leadTime>0 && playerLead) lastSeen=lead;
            tactics.Assign(pair,alerted,lastSeen,patrol[0].Pivot.position,patrol[1].Pivot.position);
            Witness assigned=null;
            for(int i=0;i<patrol.Length;i++)
            {
                var cop=patrol[i];
                if (!cop.Ready) continue;
                var pos=cop.Pivot.position;
                if (alerted && tactics.Guard==i)
                {
                    cop.Order(Duty.Guard,layout.GuardPost);
                    continue;
                }
                if (alerted && visible)
                {
                    var goal=lastSeen;
                    // The supporting cop approaches a free shoulder in open space.
                    var profile=cop.Profile;
                    var flank=goal;
                    bool clear=false;
                    if (pair && tactics.Guard<0 && i==1 && profile.canFlank &&
                        (pos-goal).sqrMagnitude>profile.closeDistance*profile.closeDistance)
                    {
                        var across=Vector3.Cross(Vector3.up,(goal-patrol[0].Pivot.position).normalized);
                        if (Vector3.Dot(pos-goal,across)<0) across=-across;
                        flank=goal+across*profile.flankOffset;
                        clear=across.sqrMagnitude>.01f && map.Clear(goal,flank) && map.Clear(pos,flank);
                    }
                    float detour=clear ? Vector3.Distance(pos,flank)-Vector3.Distance(pos,goal) : 0;
                    if (cop.Choice.Choose(profile,clear,dt,detour)) cop.Order(Duty.Flank,flank);
                    else cop.Order(Duty.Chase,goal);
                    continue;
                }
                if (!alerted && cop.Vision.Suspicion>0 && cop.SeesPlayer)
                {
                    cop.Order(Duty.Hold,pos);
                    continue;
                }
                if (!alerted && !(leadTime>0 && playerLead))
                {
                    var casualty=cop.FindRescue(Witnesses,assigned);
                    if (casualty!=null)
                    {
                        assigned=casualty;
                        cop.Order(Duty.Rescue,Floor(casualty.Pivot.position),casualty);
                        continue;
                    }
                }
                if (alerted || leadTime>0)
                    cop.Search(layout,alerted?lastSeen:lead,leadId,alerted,pair && i==1 && tactics.Guard<0,doorLock.Solved,dt);
                else cop.Order(Duty.Hold,pos);
            }
        }

        internal sealed partial class Officer
        {
            internal bool Ready => !Health.Dead && elapsed>=ApproachSeconds;
            internal Vector3 Eyes => Head.position+Vector3.up*.18f;
            internal Duty Assignment { get; private set; }
            internal Vector3 Destination { get; private set; }
            Witness rescue;
            float assisting,scan;
            int searchStep,searchId;
            Vector3 origin;
            bool chasingLead;

            internal void Order(Duty duty,Vector3 goal,Witness person=null)
            {
                if (duty is not (Duty.Chase or Duty.Flank)) Choice.Reset();
                if (duty!=Assignment || (Destination-goal).sqrMagnitude>1) repath=0;
                if (person!=rescue) assisting=0;
                rescue=person;
                Assignment=duty;
                Destination=goal;
            }

            internal Witness FindRescue(Witness[] witnesses,Witness assigned)
            {
                Witness best=null;
                float distance=float.MaxValue;
                foreach(var w in witnesses)
                {
                    if (w==assigned || !w.Located || w.Health.Dead || !w.Restrained) continue;
                    if (w==rescue) return w;
                    float gap=(w.Pivot.position-Pivot.position).sqrMagnitude;
                    if (gap<distance) { best=w; distance=gap; }
                }
                return best;
            }

            internal void Search(PursuitLayout layout,Vector3 clue,int id,bool pursuit,bool support,bool unlocked,float dt)
            {
                if (id!=searchId || chasingLead!=pursuit || (clue-origin).sqrMagnitude>.25f ||
                    Assignment is not (Duty.Search or Duty.Investigate))
                {
                    searchId=id;
                    chasingLead=pursuit;
                    origin=clue;
                    searchStep=support?1:0;
                    scan=0;
                }
                var goal=layout.SearchPoint(origin,searchStep,side,unlocked);
                if ((Pivot.position-goal).sqrMagnitude<1.1f)
                {
                    scan+=dt;
                    if (scan>.48f && searchStep<2) { scan=0; searchStep++; }
                }
                Order(pursuit || searchStep>0?Duty.Search:Duty.Investigate,goal);
            }

            internal float Execute(Store shop,Officer other,float dt)
            {
                var pos=Pivot.position;
                if (Assignment==Duty.Hold) return 0;
                var goal=shop.DoorRoute(pos,Destination);
                bool guarding=Assignment==Duty.Guard;
                bool searching=Assignment is Duty.Search or Duty.Investigate;
                // Once at a search point, stop steering toward it so the sight cone can sweep.
                if (searching && goal==Destination && (pos-goal).sqrMagnitude<1.1f)
                {
                    Pivot.rotation*=Quaternion.Euler(0,side*125*dt,0);
                    return 0;
                }
                float run=Follow(shop.map,goal,other,dt,guarding ? .14f : .86f,searching ? Profile.searchSpeed : Profile.Speed);
                if (guarding && (pos-goal).sqrMagnitude<.4f)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.Euler(0,-31,0),480*dt);
                if (rescue!=null)
                {
                    if (rescue.Health.Dead || !rescue.Restrained || (pos-Destination).sqrMagnitude>1.15f ||
                        !shop.map.Clear(pos,Destination)) assisting=0;
                    else if ((assisting+=dt)>=1.15f)
                    {
                        rescue.Release();
                        Order(Duty.Hold,pos);
                    }
                }
                return run;
            }
        }
    }
}
