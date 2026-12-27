using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal enum Duty { Contain, Hold, Patrol, Investigate, Search, Chase, Guard, Flank, Rescue }
        PursuitLayout layout;
        CopTactics tactics;
        Vector3 lead;
        float leadTime;
        int leadId;
        bool playerLead;
        float reportCooldown;

#if UNITY_EDITOR
        internal string TeamTarget => CityShop && Dispatch.Heat!=Crime.None ?
            $"Lead {city.Lead.x:F1}, {city.Lead.z:F1}" : Dispatch.Pursued ? $"Last known {lastSeen.x:F1}, {lastSeen.z:F1}" :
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

        internal enum SoundEvent { Sprint, Landing, Door, Safe, Register, Glass, Impact, Gunshot, CopGunshot }

        internal void HearCityShot(Vector3 point,float radius)
        {
            SecuritySound(SoundEvent.Gunshot,point,radius);
            foreach(var w in Witnesses)
            {
                if (w.Gone || w.Health.Incapacitated || w.BeingTied ||
                    (w.Pivot.position-point).sqrMagnitude>radius*radius) continue;
                if (w.Sees(point)) w.Identify();
                w.Call.NewOffense(Crime.Assault,LocalReports);
                w.Alarm(Crime.Assault);
                if (w.Call.Known==Crime.Assault && w.source==null)
                    w.ShotLocation=city.CityPoint(point);
                w.Call.Acknowledge(LocalReports);
                w.NoticeDisturbance(point);
                w.Gunfire(point);
            }
        }

        internal const float GunshotRadius=26f;

        internal void EmitSound(SoundEvent sound,Vector3 point)
        {
            float radius=sound switch
            {
                SoundEvent.Gunshot or SoundEvent.CopGunshot => !CityShop && Inside(point) ? float.PositiveInfinity : GunshotRadius,
                SoundEvent.Glass => 14,
                SoundEvent.Impact => 8,
                SoundEvent.Register => 3.5f,
                SoundEvent.Safe or SoundEvent.Door => 2.5f,
                SoundEvent.Sprint or SoundEvent.Landing => 3,
                _ => throw new System.ArgumentOutOfRangeException(nameof(sound))
            };

#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current is { } settings)
            {
                if(settings.Layers.Contains("hearing")) { debugOrigin=point; debugRadius=radius; debugUntil=Time.time+2; }
                if(settings.Silent) return;
            }
#endif
            if (CityShop && sound==SoundEvent.Gunshot)
            {
                city.BroadcastShot(point,radius);
                foreach(var cop in patrol)
                {
                    if (!cop.Ready || !ActorVision.CanSee(cop.Eyes,cop.Head.forward,point,cop.Body,null,16)) continue;
                    CityReport(Crime.Assault,city.CityPoint(point));
                    Dispatch.HearGunshot();
                    return;
                }
                // Audibility can redirect an existing search, but cannot identify the shooter.
                Noise(point,radius);
                return;
            }
            SecuritySound(sound,point,radius);
            bool gun=sound is SoundEvent.Gunshot or SoundEvent.CopGunshot;
            foreach(var w in sound==SoundEvent.Glass ? Reporters : Witnesses)
            {
                if (w.Gone || w.Health.Incapacitated || w.BeingTied) continue;
                if (gun)
                {
                    // Standalone player fire alarms the whole shop. Cop fire is not
                    // a new report against the player.
                    if ((CityShop || sound==SoundEvent.CopGunshot) && (w.Pivot.position-point).sqrMagnitude>radius*radius) continue;
                    if (sound==SoundEvent.CopGunshot && w.Fighting) continue;
                    if (sound==SoundEvent.Gunshot && w.Sees(point)) w.Identify();
                    w.Alarm();
                    w.Call.Acknowledge(LocalReports);
                    w.NoticeDisturbance(point);
                    w.Gunfire(point);
                }
                else if ((w.Pivot.position-point).sqrMagnitude<=radius*radius)
                {
                    if (sound==SoundEvent.Glass)
                    {
                        if (Venue) WitnessOffense(w,Crime.Robbery,point);
                        else w.Alarm();
                        w.NoticeDisturbance(point);
                    }
                    else if (sound!=SoundEvent.Impact || !w.Call.Panicked) w.LookTowardSound(point);
                }
            }
            if (sound==SoundEvent.CopGunshot) return;
            if (!gun)
            {
                Noise(point,radius,sound is not (SoundEvent.Glass or SoundEvent.Impact));
                return;
            }
            if (!Dispatch.OnScene) return;
            foreach(var listener in patrol)
            {
                if (!listener.Ready || (listener.Pivot.position-point).sqrMagnitude>radius*radius) continue;
                Dispatch.HearGunshot();
                lastSeen=Floor(point);
                observedLastStep=false;
                observedMotion=default;
                leadTime=0;
                sourcePriority=1f;
                foreach(var cop in patrol)
                    if (cop.Ready) cop.Vision.Confirm(cop.Profile.alertSeconds);
                return;
            }
        }

        void Noise(Vector3 point,float radius,bool aboutPlayer=true)
        {
            if (Dispatch.Heat==Crime.None || sourcePriority>0) return;
            foreach(var cop in patrol)
                if (cop.Ready && (cop.Pivot.position-point).sqrMagnitude<=radius*radius)
                {
                    if (CityShop) city.Noise(point);
                    else Investigate(point,aboutPlayer);
                    if (aboutPlayer) soundPause=1;
                    return;
                }
        }

        // A shout supplies a location, never a cop's visual confirmation or arrest contact.
        void GatherClues(bool visible,float dt)
        {
            sourcePriority=Mathf.Max(0,sourcePriority-dt);
            reportCooldown-=dt;
            if (Dispatch.OnScene) leadTime=Mathf.Max(0,leadTime-dt);
            foreach(var w in Witnesses)
            {
                if (w.Gone || w.BankGuard) continue;
                if (w.Health.Incapacitated || w.Restrained) continue;
                if (visible || reportCooldown>0 || !w.Call.Panicked || w.Actor.Recovering ||
                    (w.Activity!=WitnessActivity.None && !w.Fleeing) || !w.Sees(transform.position)) continue;
                foreach(var cop in patrol)
                {
                    if (!cop.Ready || (cop.Eyes-w.Head.position).sqrMagnitude>49 ||
                        Physics.Linecast(w.Head.position,cop.Eyes,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider!=cop.Body) continue;
                    Investigate(transform.position,true);
                    reportCooldown=1;
                    break;
                }
            }
        }

        // Route through the staff doorway only when the lock has already been picked.
        Vector3 DoorRoute(Vector3 from,Vector3 destination)
        {
            if (Royale && !layout.InOffice(from))
            {
                var passage=PassageRoute(from,destination);
                if (passage!=destination) return passage;
            }
            if (layout.InOffice(from)==layout.InOffice(destination) || staffOpen) return destination;
            var approach=layout.DoorApproach(from);
            if (doorLock.Solved && (from-approach).sqrMagnitude<1f && map.Clear(from,approach))
            {
                SetDoor(ref staffOpen, true, staffDoorSound);
            }
            return approach;
        }

        void Coordinate(bool alerted,bool visible,float dt,System.ReadOnlySpan<bool> contact)
        {
            bool pair=patrol[0].Ready && patrol[1].Ready;
            GatherClues(visible,dt);
            if (alerted && visible)
            {
                var sighting=Floor(transform.position);
                observedMotion=observedLastStep && dt>0 ?
                    Vector3.Lerp(observedMotion,Vector3.ClampMagnitude((sighting-lastSeen)/dt,PlayerMotion.SprintSpeed*MovementScale),1-Mathf.Exp(-12*dt)) : default;
                lastSeen=sighting;
                leadTime=0;
            }
            observedLastStep=alerted && visible;
            // Quiet sounds are clues. A gunshot replaces the last known position.
            var clue=leadTime>0 && (playerLead || !alerted) ? lead : lastSeen;
            var predicted=clue+Vector3.ClampMagnitude(observedMotion*.45f,1.8f);
            bool anticipate=alerted && !visible && leadTime<=0 && (predicted-clue).sqrMagnitude>.36f &&
                map.Clear(clue,predicted);
            tactics.Assign(pair,alerted,lastSeen,patrol[0].Pivot.position,patrol[1].Pivot.position);
            tactics.Advance(dt);
            Witness assigned=null;
            for(int i=0;i<patrol.Length;i++)
            {
                var cop=patrol[i];
                if (!cop.Ready) continue;
                if (Lethal) foreach(var peer in patrol) if (peer!=cop) ObservePartner(cop,peer);
                var pos=cop.Pivot.position;
                if (contact[i])
                {
                    cop.Order(Duty.Chase,lastSeen);
                    continue;
                }
                if (alerted && !cop.SeesPlayer && sourcePriority>0 && leadTime<=0 && (pos-lastSeen).sqrMagnitude>1.1f)
                {
                    cop.Order(Duty.Chase,lastSeen);
                    continue;
                }
                if (alerted && visible && tactics.Guard==i && !cop.SeesPlayer)
                {
                    cop.Order(Duty.Guard,layout.GuardPost);
                    continue;
                }
                if (alerted && visible && !cop.SeesPlayer)
                {
                    // A radio update supplies a destination, never a firing solution.
                    cop.Order(Duty.Investigate,lastSeen);
                    continue;
                }
                if (alerted && cop.SeesPlayer)
                {
                    var goal=lastSeen;
                    // The supporting cop approaches a free shoulder in open space.
                    var profile=cop.Profile;
                    var flank=goal;
                    bool clear=false;
                    if (pair && tactics.Guard<0 && i==1 && profile.canFlank && !layout.Entering(pos,goal) &&
                        (pos-goal).sqrMagnitude>profile.closeDistance*profile.closeDistance)
                    {
                        var across=Vector3.Cross(Vector3.up,(goal-patrol[0].Pivot.position).normalized);
                        if (Vector3.Dot(pos-goal,across)<0) across=-across;
                        flank=goal+across*profile.flankOffset;
                        if (Lethal)
                        {
                            // Stay at pistol distance, keep the current shoulder while legal,
                            // and try the other lane before collapsing onto the lead cop.
                            var back=(pos-goal).normalized*Mathf.Min(3.5f,Vector3.Distance(pos,goal));
                            var near=goal+back+across*profile.flankOffset;
                            var far=goal+back-across*profile.flankOffset;
                            if (cop.Assignment==Duty.Flank &&
                                (far-cop.Destination).sqrMagnitude<(near-cop.Destination).sqrMagnitude)
                                (near,far)=(far,near);
                            bool Lane(Vector3 point) => !patrol[0].Reserves(point) &&
                                map.Clear(pos,point) && map.Clear(goal,point);
                            flank=Lane(near) ? near : far;
                            clear=across.sqrMagnitude>.01f && Lane(flank);
                        }
                        else clear=across.sqrMagnitude>.01f && map.Clear(goal,flank) && map.Clear(pos,flank);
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
                {
                    bool support=pair && i==1 && tactics.Guard<0;
                    bool predict=anticipate && (support || !pair);
                    cop.Search(layout,predict ? predicted : clue,leadId,alerted,support && !predict,doorLock.Solved,dt);
                }
                else cop.Patrol(layout,dt);
            }
        }

        internal sealed partial class Officer
        {
            internal bool Ready => !Health.Incapacitated && elapsed>=ApproachSeconds;
            internal Vector3 Eyes => Head.position+Vector3.up*.18f;
            internal Duty Assignment { get; private set; }
            internal Vector3 Destination { get; private set; }
            Witness rescue;
            float assisting,scan;
            int searchStep,searchId,patrolStep;
            float stalled;

            internal void Patrol(PursuitLayout layout,float dt)
            {
                if (Assignment!=Duty.Patrol) scan=stalled=0;
                var goal=layout.PatrolPoint(patrolStep,side);
                if ((Pivot.position-goal).sqrMagnitude<1.1f) scan+=dt;
                if (scan>(side<0 ? .78f : 1.05f) || stalled>.85f)
                {
                    patrolStep++;
                    scan=stalled=0;
                    goal=layout.PatrolPoint(patrolStep,side);
                }
                Order(Duty.Patrol,goal);
            }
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
                    if (w==assigned || !w.Located || w.Health.Incapacitated || !w.Restrained) continue;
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
                    scan=stalled=0;
                }
                var goal=layout.SearchPoint(origin,searchStep,side,unlocked);
                if ((Pivot.position-goal).sqrMagnitude<1.1f)
                {
                    scan+=dt;
                }
                if (scan>.48f || stalled>.75f)
                {
                    scan=stalled=0;
                    searchStep=(searchStep+1)%3;
                    goal=layout.SearchPoint(origin,searchStep,side,unlocked);
                }
                Order(pursuit || searchStep>0?Duty.Search:Duty.Investigate,goal);
            }

            internal float Execute(Store shop,Officer other,float dt)
            {
                var pos=Pivot.position;
                if (Assignment==Duty.Hold) return 0;
                var goal=guardRole ? shop.StaffRoute(pos,shop.InteriorLead(Destination)) :
                    Assignment==Duty.Contain ? Destination : shop.DoorRoute(pos,Destination);
                bool guarding=Assignment is Duty.Guard or Duty.Contain;
                bool searching=Assignment is Duty.Search or Duty.Investigate or Duty.Patrol;
                // Once at a search point, stop steering toward it so the sight cone can sweep.
                if (searching && goal==Destination && (pos-goal).sqrMagnitude<(guardRole ? .2f : 1.1f))
                {
                    Pivot.rotation*=Quaternion.Euler(0,side*125*dt,0);
                    return 0;
                }
                bool shooting=shop.Lethal && Gun.Tracking;
                float stop=guarding || guardRole && Assignment!=Duty.Chase ? .14f : !guardRole && shop.Lethal && SeesPlayer && Assignment==Duty.Chase ? 4f : .86f;
                float run=Follow(shop,goal,other,dt,stop,searching ? Profile.searchSpeed : shooting ? Profile.Speed*.55f : Profile.Speed);
                stalled=searching && run==0 ? stalled+dt : 0;
                if (Assignment==Duty.Contain && pos.z>-9)
                {
                    var entrance=Vector3.back*4.8f;
                    Pivot.rotation=Quaternion.LookRotation(entrance-pos);
                }
                else if (guarding && (pos-goal).sqrMagnitude<.4f)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.Euler(0,guardRole ? 180 : -31,0),480*dt);
                if (rescue!=null)
                {
                    if (rescue.Health.Incapacitated || !rescue.Restrained || (pos-Destination).sqrMagnitude>1.15f ||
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
