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
        float inspectLead,guardQuiet,nod,reportDelay,roundPause,roundTime;
        Crime guardReport;
        Evidence guardSource;
        Vector3 guardReportPoint;
        void FinishGuardReport()
        {
            if (Security.Ready && guardReport>LocalReports)
            {
                if (guardSource!=null)
                    ReportBody(guardSource,CityShop ? city.WorldPoint(guardReportPoint) : guardReportPoint);
                else if (CityShop && guardReport==Crime.Assault)
                    CityReport(guardReport,guardReportPoint,fromCaller:true);
                else ReportCrime(guardReport);
                if (!CityShop || city.Active==this) radio.Play();
            }
            guardSource=null;
            guardReport=Crime.None;
        }
        internal bool GuardHostile => Security!=null && Security.Ready && Security.Vision.Confirmed;
        bool GuardWatching => GuardHostile && Security.SeesPlayer;
        internal bool Warning => Security!=null && Security.Ready && !GuardHostile &&
            Security.Vision.Suspicion>0 && Restricted(transform.position);

        void SetUpSecurity()
        {
            Security=new Officer(root,RollFemale(),SecuritySlot,Arrest);
            Security.Pivot.name="Royale security";
            Security.EquipPistol(false);
            Security.Spawn(new Vector3(3.65f,0,-3.25f),true);
            RefreshResponders();
        }

        internal void ComplimentSecurity()
        {
            if (!GuardHostile && Security.Ready && Security.Vision.Suspicion==0) nod=1.1f;
        }
        internal void ThreatenSecurity()
        {
            if (!Security.Ready) return;
            AlertSecurity(transform.position,Crime.Robbery);
            WitnessEvent(Security.Head.position,Crime.Robbery,Security.Body);
        }
        bool GuardSees(Vector3 point,Collider subject=null) => Security!=null && Security.Ready &&
            ActorVision.CanSee(Security.Eyes,Security.Head.forward,point,Security.Body,subject);

        void AlertSecurity(Vector3 point,Crime crime)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Silent==true) return;
#endif
            if (Security==null || !Security.Ready) return;
            Security.Vision.Confirm(Security.Profile.alertSeconds);
            guardQuiet=inspectLead=nod=0;
            guardLead=Floor(point);
            if (crime<=LocalReports || crime<=guardReport) return;
            if (guardReport==Crime.None) reportDelay=1.5f;
            guardSource=null;
            guardReportPoint=CityShop ? city.CityPoint(point) : point;
            guardReport=crime;
        }

        void SecuritySound(SoundEvent sound,Vector3 point,float reach)
        {
            if (Security==null || !Security.Ready || sound==SoundEvent.CopGunshot ||
                (Security.Pivot.position-point).sqrMagnitude>reach*reach) return;
            if (sound==SoundEvent.Gunshot) AlertSecurity(point,Crime.Assault);
            else if (!GuardHostile)
            {
                guardLead=Floor(point);
                inspectLead=5;
                nod=0;
            }
        }

        void ObserveSecurity(WeaponType weapon,Vector3 point,bool picking,float dt)
        {
            var g=Security;
            if (g==null || !g.Ready) return;
            bool visible=GuardSees(transform.position);
            bool armed=CanThreatenAt(g.Pivot.position,weapon) && GuardSees(point);
            bool warning=visible && Restricted(transform.position) && !armed && !picking;
            g.SeeSuspect(visible);
            if (g.Vision.Advance(armed || visible && picking || warning,dt,warning ? 3f : g.Profile.noticeSeconds,g.Profile.alertSeconds))
                AlertSecurity(transform.position,Crime.Robbery);
            if (GuardHostile) return;
            if (armed || visible && (warning || picking))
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
            if (guardReport!=Crime.None && (reportDelay-=dt)<=0)
            {
                FinishGuardReport();
            }
            if (GuardHostile)
            {
                if (g.SeesPlayer)
                {
                    guardLead=Floor(transform.position);
                    guardQuiet=0;
                }
                else if ((guardQuiet+=dt)>6) g.StandDown();
            }
            if (GuardHostile)
            {
                if (g.SeesPlayer) g.Order(Duty.Chase,guardLead);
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

        internal sealed partial class Officer
        {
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
