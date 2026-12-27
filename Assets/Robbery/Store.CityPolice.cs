using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        Crime reportedHere;
        Crime LocalReports => CityShop && reportedHere<Dispatch.Heat ? reportedHere : Dispatch.Heat;

        // Venue residents use authored paths rather than shop navigation. They
        // still belong to this site's reporting team, including radio handoff.
        Witness[] residents;
        Witness[] Reporters => residents ?? Witnesses;

        internal void BindResidents(Witness[] people)
        {
            residents=people;
            dial=SpatialSound.Attach(gameObject,Cue.PhoneDial);
            foreach(var person in residents)
            {
                person.home=this;
                if(person.BankGuard) guards.Register(person);
            }
        }

        internal void AdvanceVenue(float dt,WeaponType equipped=WeaponType.Fists)
        {
            recentShot=Mathf.Max(0,recentShot-dt);
            foreach (var w in residents)
            {
                if (w.BankGuard || w.Health.Incapacitated) continue;
                if (!w.Call.Panicked && !w.Actor.Recovering) continue;
                w.ObserveDanger(transform,dt);
                w.ObservePressure(this,CanIntimidate(w,equipped),dt);
            }
            AdvancePhoneCalls(dt);
            AdvancePolice(dt); // advances the shared radio exactly once
            bool calling=GuardCalling;
            foreach (var w in residents)
            {
                if (w.BankGuard) continue;
                calling|=w.Dialing;
                w.PosePhone();
            }
            UpdateDial(calling);
        }

        internal void CityColliders(HashSet<BoxCollider> actors,List<BoxCollider> moving)
        {
            foreach(var w in Witnesses) actors.Add(w.Body);
            if (Security!=null) actors.Add(Security.Body);
            foreach(var officer in patrol) actors.Add(officer.Body);
            moving.Add(staffDoor);
            moving.Add(safeDoor);
            foreach(var leaf in doors) moving.Add(leaf.Box);
        }

        internal void CityReport(Crime crime,Vector3 point,bool alarm=false,bool fromCaller=false)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current is { } d && (d.NoHeat || d.Silent)) return;
#endif
            bool first=Dispatch.Heat==Crime.None;
            bool lethal=Lethal;
            city.Report(point,first);
            bool raised=Dispatch.Report(crime,true);
            if (crime>reportedHere && (alarm || fromCaller || city.InsideSite(this,point)))
                reportedHere=crime;
            if (Lethal && !lethal) city.Active.ArmPatrol();
            if (raised && !alarm) city.Active.Announce(first?"HEAT "+(int)crime:"HEAT INCREASED",city.Active.heatSiren);
            foreach(var witness in Reporters) witness.Call.Acknowledge(LocalReports);
        }

        internal void AdvanceRemote(float dt)
        {
            AdvanceAlarm(dt);
            NoticeRemaining=Mathf.Max(0,NoticeRemaining-dt);
            AdvancePhoneCalls(dt);
            AdvanceGuardReport(dt);
        }

        // Both off-screen shops and destination residents have independent
        // movement. Calls belong to their witnesses, even after losing sight.
        void AdvancePhoneCalls(float dt)
        {
            foreach(var w in Reporters)
                if (!w.BankGuard && !w.Health.Incapacitated && (w.Call.Pending || w.Call.Compliance>0)
                    && w.AdvanceCall(this,dt))
                    CompleteReport(w);
        }

        internal void EndCityIncident(Crime peak)
        {
            reportedHere=Crime.None;
            foreach(var w in Witnesses) w.EndIncident(peak);
            if (residents!=null)
                foreach(var w in residents) w.Call.EndIncident();
            ResetTactics();
            NoticeRemaining=0;
        }

        internal void SpawnCity(int slot,Vector3 point,Vector3 target)
        {
            var cop=patrol[slot];
            if (cop.Health.Incapacitated)
            {
                foreach(var part in cop.Parts) part.SetPropertyBlock(null);
                fallen.Enqueue(cop);
                if (fallen.Count>8) Destroy(fallen.Dequeue().Pivot.gameObject);
                var replacement=new Officer(cop.Pivot.parent,cop.Female,slot,Arrest);
                for(int j=0;j<replacement.Parts.Length;j++)
                    replacement.Parts[j].sharedMaterials=cop.Parts[j].sharedMaterials;
                patrol[slot]=cop=replacement;
                foreach(var shop in GetComponents<Store>()) shop.RefreshResponders();
            }
            cop.Withdrawing=false;
            cop.EquipPistol(Lethal);
            cop.Spawn(point,true);
            cop.Pivot.rotation=Quaternion.LookRotation(Floor(target-point));
            cop.Origin=city.CityPoint(point);
            cop.Order(Duty.Investigate,target);
        }

        internal void OrderSurrender() => Announce("POLICE! COME OUT",radio,2.5f);

        void AdvanceCity(float dt,System.Span<bool> contact)
        {
            NoticeRemaining=Mathf.Max(0,NoticeRemaining-dt);
            city.Routes.Refresh();
            city.Reinforce(dt);
            bool visible=false,suspicious=false,confirmed=Dispatch.Pursued;
            var player=transform.parent.position;
            foreach(var cop in patrol)
            {
                if (!cop.Ready) continue;
                if (cop.Withdrawing || Dispatch.Heat==Crime.None)
                {
                    if (city.CanRetire(city.CityPoint(cop.Pivot.position))) cop.EndPursuit();
                    else
                    {
                        cop.Order(Duty.Patrol,city.WorldPoint(cop.Origin));
                        cop.CityWalk(this,dt);
                    }
                    continue;
                }
                cop.Observe(this,dt,transform.position,Dispatch.Pursued);
                bool close=cop.InArrestRadius(player);
                visible|=cop.SeesPlayer || close;
                confirmed|=cop.Vision.Confirmed || close;
                suspicious|=cop.InView || cop.Vision.Suspicion>0;
            }

            if (Dispatch.Heat!=Crime.None)
            {
                city.Observe(confirmed && visible,dt);
                city.TickPerimeter(dt);
                city.Pursuit.Select(city);
                for(int slot=0;slot<patrol.Length;slot++)
                {
                    var cop=patrol[slot];
                    if (!cop.Ready || cop.Withdrawing) continue;
                    var pos=cop.Pivot.position;
                    if(city.Perimeter>=0)
                    {
                        cop.Order(Duty.Contain,city.WorldPoint(city.Post(slot)));
                        continue;
                    }
                    int rank=city.Pursuit.Rank(slot);
                    bool chasing=confirmed && visible;
                    bool support=chasing && rank<0;
                    var dest=city.WorldPoint(support ? city.Lead : city.Goal(slot,rank,city.CityPoint(pos)));
                    if (!confirmed && cop.SeesPlayer) cop.Order(Duty.Hold,pos);
                    else cop.Order(support ? Duty.Guard : chasing ? Duty.Chase : Duty.Search,dest);
                }
                if (Lethal) AdvancePistols(dt,confirmed);
            }
            if (!Lethal || Royale) AdvanceTaser(confirmed,dt);
            for(int i=0;i<patrol.Length;i++)
            {
                var cop=patrol[i];
                if (!cop.Ready || cop.Withdrawing || Dispatch.Heat==Crime.None) continue;
                cop.Advance(dt,this,Partner(i),confirmed);
                contact[i]=!Lethal && cop.InArrestRadius(player);
            }
            Arrest.Advance(contact,dt);
            if (Dispatch.Heat!=Crime.None && !city.Responding)
                CoolDown(confirmed,visible,suspicious,dt);
        }

        internal sealed partial class Officer
        {
            internal bool Withdrawing;
            internal Vector3 Origin;

            internal void CityWalk(Store shop,float dt)
            {
                elapsed+=dt;
                Pose(CityMove(shop,dt));
                AimWeapon(false,default,0);
            }

            float CityMove(Store shop,float dt)
            {
                if (Assignment==Duty.Hold) return 0;
                var city=shop.city;
                var grid=city.Routes;
                var pos=city.CityPoint(Pivot.position);
                var goal=Floor(city.CityPoint(Destination));
                float stop=shop.Lethal && SeesPlayer && Assignment==Duty.Chase ? 4 : .85f;
                if (Assignment==Duty.Guard && (pos-city.Lead).sqrMagnitude<=11*11 ||
                    Assignment==Duty.Contain && (pos-goal).sqrMagnitude<=stop*stop)
                {
                    var facing=Floor(city.WorldPoint(Assignment==Duty.Contain ? city.PerimeterFocus : city.Lead)-Pivot.position);
                    if (facing.sqrMagnitude>.01f) Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(facing),230*dt);
                    return 0;
                }
                if ((pos-goal).sqrMagnitude<=stop*stop && grid.Clear(pos,goal))
                {
                    if (Assignment==Duty.Search || Withdrawing) Pivot.rotation*=Quaternion.Euler(0,side*105*dt,0);
                    return 0;
                }
                repath-=dt;
                if (repath<=0 || routeVersion!=grid.Version || Floor(pos-waypoint).sqrMagnitude<.015f)
                {
                    routeVersion=grid.Version;
                    waypoint=grid.Next(pos,goal);
                    repath=.35f;
                }
                var direction=Floor(city.WorldPoint(waypoint)-Pivot.position);
                if (direction.sqrMagnitude<CityRoutes.MinMoveSquared) return 0;
                if (!shop.Lethal || !FacingTarget)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(direction),650*dt);
                float speed=Withdrawing ? 2 : city.Responding ? 4.25f : Assignment is Duty.Search or Duty.Guard ? Profile.searchSpeed*.86f : Profile.Speed;
                var delta=Vector3.ClampMagnitude(direction,shop.TravelDistance(speed,dt,Health));
                foreach(var peer in shop.Responders)
                {
                    if (peer==this || !peer.Ready) continue;
                    var gap=peer.Pivot.position-Pivot.position;
                    if ((gap-delta).sqrMagnitude>=.62f*.62f || Vector3.Dot(delta,gap)<=0) continue;
                    var slide=Vector3.Cross(Vector3.up,gap.normalized)*delta.magnitude;
                    // Passing a posted officer on the way in, the usual sidestep
                    // can run straight into the outer wall on every retry.
                    if (shop.Venue && peer.Assignment==Duty.Guard && grid.Exterior(pos) &&
                        !grid.Exterior(goal) && Vector3.Dot(slide,delta)<0) slide=-slide;
                    delta=slide;
                }
                delta=AvoidPlayer(Pivot.position,delta,Floor(shop.transform.position));
                var to=city.CityPoint(Pivot.position+delta);
                if (city.Interior(to)>=0 || !grid.CanWalk(pos,to)) { repath=0; return 0; }
                Pivot.position=city.WorldPoint(grid.Supported(to));
                steps.Advance(Pivot,delta,.97f,true);
                return delta.sqrMagnitude>CityRoutes.MinMoveSquared ? 1 : 0;
            }
        }
    }
}
