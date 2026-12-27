using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        // The guard owns a stable arrest and taser slot across squad replacements.
        internal const int SecuritySlot=MissionBend.Capacity;
        internal Officer Security { get; private set; }
        Officer[] responders;
        Officer[] Responders => responders ?? patrol;
        Officer TaserActor(int slot) => slot==SecuritySlot ? Security : patrol[slot];
        void RefreshResponders()
        {
            if (Security==null) return;
            responders=new Officer[patrol.Length+1];
            patrol.CopyTo(responders,0);
            responders[patrol.Length]=Security;
        }

        static readonly Vector3[] Rounds={
            new(3.65f,0,1.6f),new(6.07f,0,4.2f),new(6.07f,0,6.4f),
            new(6.16f,0,9.1f),new(6.1f,0,6.2f),new(2.78f,0,6.15f),
            new(-1.32f,0,6.1f),new(-1.32f,0,3.7f),new(-3.7f,0,1.2f),
            new(-3.7f,0,-3.25f),new(0,0,-3.6f),new(3.65f,0,-3.3f)
        };
        int round;
        Vector3 guardLead;
        float inspectLead,guardQuiet,roundPause,roundTime;
        float nod { get=>Security.Greeting; set=>Security.Greeting=value; }
        readonly SecurityTeam guards=new();
        internal WitnessCall GuardCall => guards.Call;
        internal bool GuardCalling => guards.Caller?.Available==true && guards.Pending>LocalReports;
        void CancelGuardReport() => guards.Cancel();

        internal void QueueGuardReport(Vector3 point,Crime crime,Evidence source=null,ISecurityMember sender=null)
        {
            if (crime>LocalReports)
                guards.Request(sender ?? Security,crime,CityShop ? city.CityPoint(point) : point,source);
        }

        void AdvanceGuardReport(float dt)
        {
            guards.Age(dt);
            if (!guards.Advance(dt,LocalReports)) return;
            var crime=guards.Pending;
            if (guards.Source!=null)
                ReportBody(guards.Source,CityShop ? city.WorldPoint(guards.Incident) : guards.Incident);
            else if (CityShop) CityReport(crime,guards.Incident,fromCaller:true);
            else ReportCrime(crime);
            if (!CityShop || city.Active==this) radio.Play();
            guards.Cancel();
        }

        // Armed witness rigs keep their own sensing and weapon actions. The team can
        // supply a search point but never certifies a clear shot for another member.
        void CoordinateGuard(Witness w,float dt,WeaponType equipped)
        {
            if (!((ISecurityMember)w).Available)
            {
                if (w.Call.Compliance>0 && !w.Restrained) w.AdvanceCall(this,dt);
                return;
            }
            bool sees=w.RecognizedSuspect && MissionBend.InBank(transform.position) && w.Sees(transform.position);
            if (sees) guards.Sight(Floor(transform.position));
            if (w.Call.Pending)
            {
                var incident=w.ShotLocation ?? (w.source!=null ? w.reportPoint :
                    city.CityPoint(sees ? transform.position : w.Pivot.position));
                guards.Request(w,w.Call.Known,incident,w.source);
            }
            var post=guards.Assignment(w);
            if (post!=SecurityTeam.Post.Patrol && !w.Call.Panicked)
            {
                w.Alarm();
                w.Identify();
                w.Mind.Hear(guards.LastSeen);
            }
            w.Fight(this,dt,equipped);
            if (sees || w.Down || w.Health.Incapacitated || w.Sees(transform.position)) return;
            if (post==SecurityTeam.Post.Respond) w.SecurePost(this,guards.LastSeen,dt);
            if (post==SecurityTeam.Post.Exit) w.SecurePost(this,MissionBend.BankEntrance+Vector3.back*2,dt);
        }

        internal bool GuardEngaging => GuardHostile && Inside(transform.position);
        static readonly Vector3 LobbyPost=new(0,0,-3.65f);
        Vector3 InteriorLead(Vector3 point) => Inside(point) ? Floor(point) : LobbyPost;
        internal bool GuardHostile => Security!=null && Security.Ready && Security.Vision.Confirmed;
        internal bool Warning => Security!=null && Security.Ready && !GuardHostile &&
            Security.Vision.Suspicion>0 && Restricted(transform.position);

        void SetUpSecurity()
        {
            Security=new Officer(root,RollFemale(),SecuritySlot,Arrest);
            guards.Register(Security);
            Security.Pivot.name="Royale security";
            Security.EquipPistol(false);
            Security.Spawn(new Vector3(3.65f,0,-3.25f),true);
            RefreshResponders();
        }

        internal void ComplimentSecurity()
        {
            Security?.Compliment();
        }
        internal void ThreatenSecurity()
        {
            if (!Security.Ready) return;
            AlertSecurity(transform.position,Crime.Robbery);
            WitnessEvent(Security.Head.position,Crime.Robbery,Security.Body);
        }
        bool GuardSees(Vector3 point,Collider subject=null) => Security!=null && Security.Ready &&
            ActorVision.CanSee(Security.Eyes,Security.Head.forward,point,Security.Body,subject);

        void AlertSecurity(Vector3 point,Crime crime,Evidence evidence=null)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Silent==true) return;
#endif
            if (Security==null || !Security.Ready) return;
            Security.Vision.Confirm(Security.Profile.alertSeconds);
            guardQuiet=inspectLead=nod=0;
            guardLead=InteriorLead(point);
            QueueGuardReport(point,crime,evidence);
        }

        void SecuritySound(SoundEvent sound,Vector3 point,float reach)
        {
            if (Security==null || !Security.Ready || sound==SoundEvent.CopGunshot ||
                (Security.Pivot.position-point).sqrMagnitude>reach*reach) return;
            if (sound==SoundEvent.Gunshot) AlertSecurity(point,Crime.Assault);
            else if (!GuardHostile)
            {
                guardLead=InteriorLead(point);
                inspectLead=5;
                nod=0;
            }
        }

        void ObserveSecurity(WeaponType weapon,Vector3 point,bool tampering,float dt)
        {
            var g=Security;
            if (g==null || !g.Ready) return;
            bool visible=Inside(transform.position) && GuardSees(transform.position);
            bool armed=Inside(transform.position) && CanThreatenAt(g.Pivot.position,weapon) && GuardSees(point);
            bool warning=visible && Restricted(transform.position) && !armed && !tampering;
            g.SeeSuspect(visible);
            if (g.Vision.Advance(armed || visible && tampering || warning,dt,warning ? 3f : g.Profile.noticeSeconds,g.Profile.alertSeconds))
                AlertSecurity(transform.position,Crime.Robbery);
            if (GuardHostile) return;
            if (armed || visible && (warning || tampering))
            {
                guardLead=Floor(transform.position);
                inspectLead=.5f;
                nod=0;
                return;
            }
        }

        void AdvanceSecurity(float dt)
        {
            var g=Security;
            if (GuardHostile)
            {
                if (g.SeesPlayer)
                {
                    guards.Sight(Floor(transform.position));
                    guardLead=guards.LastSeen;
                    guardQuiet=0;
                }
                else if ((guardQuiet+=dt)>6) g.StandDown();
            }
            if (GuardHostile)
            {
                if (!Inside(transform.position) && GuardSees(transform.position))
                {
                    guardLead=LobbyPost;
                    g.Order(Duty.Guard,LobbyPost);
                }
                else if (g.SeesPlayer) g.Order(Duty.Chase,guardLead);
                else g.Search(layout,guardLead,0,true,false,true,dt);
            }
            else if (g.Vision.Suspicion>0) g.Order(Duty.Investigate,guardLead);
            else if (nod>0) g.Order(Duty.Hold,g.Pivot.position);
            else if (inspectLead>0)
            {
                inspectLead-=dt;
                g.Order(Duty.Investigate,guardLead);
            }
            else if (g.FindRescue(Witnesses,null) is Witness person)
                g.Order(Duty.Rescue,Floor(person.Pivot.position),person);
            else
            {
                roundTime+=dt;
                if ((g.Pivot.position-Rounds[round]).sqrMagnitude<1.1f) roundPause+=dt;
                if (roundPause>.72f || roundTime>9)
                {
                    round=(round+1)%Rounds.Length;
                    roundPause=roundTime=0;
                }
                g.Order(Duty.Patrol,Rounds[round]);
            }
            g.SecurityStep(this,dt,nod);
            nod=Mathf.Max(0,nod-dt);
        }

        internal sealed partial class Officer : ISecurityMember,IComplimentTarget
        {
            internal float Greeting;
            public bool CanCompliment => Ready && !Vision.Confirmed && Vision.Suspicion==0 && Greeting<=0 &&
                (guardRole || Assignment==Duty.Patrol);
            public void Compliment()
            {
                if (CanCompliment) Greeting=1.1f;
            }
            bool ISecurityMember.Available => guardRole && Ready && Pivot.gameObject.activeInHierarchy;
            internal void SeeSuspect(bool visible) => SeesPlayer=visible;
            internal void SecurityStep(Store shop,float dt,float nod)
            {
                elapsed+=dt;
                Pose(Execute(shop,null,dt));
                if (nod>0 || Vision.Suspicion>0)
                {
                    var to=Floor(shop.transform.position-Pivot.position);
                    if (to.sqrMagnitude>.01f) Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(to),400*dt);
                    if (nod>0) Head.localRotation=Quaternion.Euler(18*Mathf.Abs(Mathf.Sin(nod*5.7f)),0,0);
                }
                AimWeapon(shop.Taser.Owner==SecuritySlot,shop.Taser.Target,dt);
            }
        }

        // Staff swing the real door without completing the player's lock puzzle.
        bool closeOffice;
        Vector3 StaffRoute(Vector3 pos,Vector3 goal)
        {
            if (layout.InOffice(pos)!=layout.InOffice(goal) && (layout.InOffice(pos) || pos.z>5.2f))
            {
                if (staffOpen) return PassageGoal(staffDoor,pos,goal,6.1f,7.2f);
                var approach=layout.DoorApproach(pos);
                if ((pos-approach).sqrMagnitude<1.4f)
                {
                    closeOffice=true;
                    SetDoor(ref staffOpen,true,staffDoorSound);
                }
                return approach;
            }
            if ((pos.z-5.2f)*(goal.z-5.2f)<0)
            {
                var leaf=doors[Mathf.Abs(pos.x-6.07f)<Mathf.Abs(pos.x+1.32f) ? 2 : 0];
                if (leaf.Open) return PassageGoal(leaf.Box,pos,goal,leaf.Center.x,5.2f);
                var approach=leaf.Center+Vector3.forward*(pos.z>5.2f ? .85f : -.85f);
                if ((pos-approach).sqrMagnitude<1.35f)
                {
                    leaf.StaffOpened=true;
                    SetDoor(ref leaf.Open,true,leaf.Sound);
                }
                return approach;
            }
            return DoorRoute(pos,goal);
        }

        static Vector3 PassageGoal(BoxCollider door,Vector3 pos,Vector3 goal,float x,float z)
        {
            if (Quaternion.Angle(door.transform.parent.rotation,Quaternion.identity)<89) return pos;
            // Clear the hinge before turning down the corridor.
            return new Vector3(x+.06f,0,z+Mathf.Sign(goal.z-z)*.72f);
        }

        bool DoorOccupied(Vector3 center)
        {
            if ((Floor(transform.position)-center).sqrMagnitude<2.56f) return true;
            foreach(var a in Responders)
                if (a.Ready && (a.Pivot.position-center).sqrMagnitude<2.56f) return true;
            foreach(var w in Witnesses)
                if (!w.Gone && !w.Health.Incapacitated && (w.Pivot.position-center).sqrMagnitude<2.56f) return true;
            return false;
        }
        void CloseStaffPassages()
        {
            foreach(var leaf in doors)
                if (leaf.StaffOpened && !DoorOccupied(leaf.Center))
                {
                    leaf.StaffOpened=false;
                    SetDoor(ref leaf.Open,false,leaf.Sound);
                }
            if (closeOffice && !DoorOccupied(new Vector3(6.1f,0,7.2f)))
            {
                closeOffice=false;
                SetDoor(ref staffOpen,false,staffDoorSound);
            }
        }
    }
}
