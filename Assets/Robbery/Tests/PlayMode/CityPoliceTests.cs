using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class CityPoliceTests
    {
        GameSession.Job previous;
        GameSaveData career;
        MissionBend city;
        Store[] shops;
        CharacterController player;
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;

        [UnitySetUp]
        public IEnumerator Load()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            previous=GameSession.Selected;
            career=GameSession.Current;
            GameSession.Reattach(GameSaveData.NewCareer());
            GameSession.Selected=GameSession.Job.MissionBend;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            city=Object.FindAnyObjectByType<MissionBend>();
            ((JobTravel)typeof(Robbery).GetField("travel",Private).GetValue(city.GetComponent<Robbery>())).Release();
            player=city.GetComponentInParent<CharacterController>();
            shops=city.GetComponents<Store>();
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Restore()
        {
            GameSession.Selected=previous;
            GameSession.Reattach(career);
            Time.timeScale=1;
        }

        [Test]
        public void BodyGroupSpansShopsWithoutCoveringFutureOrDistantVictims()
        {
            Evidence Place(int shop,float x,bool killed)
            {
                var w=shops[shop].Witnesses[killed ? 1 : 0];
                w.Health.Hit(killed ? StrikeKind.Bullet : StrikeKind.Bash,true,true);
                w.Body.enabled=false;
                w.Pivot.position+=city.WorldPoint(new Vector3(x,1,0))-w.Head.position;
                return shops[shop].RegisterBody(w);
            }
            var first=Place(0,0,false);
            var near=Place(1,39,false);
            var distant=Place(2,41,false);
            var death=Place(1,30,true);
            shops[0].ReportBody(first,first.Point);
            Assert.AreEqual(Crime.Assault,city.Dispatch.Heat);
            Assert.AreSame(first.Incident,near.Incident);
            Assert.False(near.Reportable);
            Assert.True(death.Reportable);
            Assert.Null(distant.Incident);
            var later=Place(0,2,true);
            Assert.Null(later.Incident);
            shops[1].ReportBody(death,death.Point);
            Assert.AreEqual(Crime.Killing,city.Dispatch.Heat);
            Assert.False(city.Dispatch.Pursued);
            Assert.Null(later.Incident);
            city.Dispatch.Advance(11);
            Assert.True(city.Dispatch.UpdatePursuit(false,false,false,60));
            near.Civilian.Pivot.position+=Vector3.right*90;
            foreach(var body in new[]{first,near,death}) shops[1].ReportBody(body,body.Point);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            Assert.True(later.Reportable && distant.Reportable);
            shops[2].ReportBody(distant,distant.Point);
            Assert.AreEqual(Crime.Assault,city.Dispatch.Heat);
            Assert.AreNotSame(first.Incident,distant.Incident);
        }

        [Test]
        public void HeatTwoClearsAtCoverWithoutRedirectingOfficersToThePlayer()
        {
            Move(MissionBend.Garden);
            Alarm(shops[0]);
            city.Dispatch.Report(Crime.Assault);
            Step(170);
            Assert.AreEqual(Crime.Assault,city.Dispatch.Heat);
            Assert.AreEqual(3,Count());
            Assert.AreEqual(city.Address(shops[0]),city.Lead);
            Step(210);
            Assert.AreEqual(Crime.Robbery,city.Dispatch.Heat);
            Step(100);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
        }

        [Test]
        public void ClosestOfficerTakesOverWithoutTeleportingTheOriginal()
        {
            var lead=city.Address(shops[0]);
            city.Report(lead,true);
            city.Dispatch.Report(Crime.Robbery,true);
            var far=city.WorldPoint(lead+Vector3.back*18);
            city.Active.SpawnCity(0,far,city.WorldPoint(lead));
            city.Pursuit.Select(city);
            Assert.AreEqual(0,city.Pursuit.Rank(0));
            city.Active.SpawnCity(1,city.WorldPoint(lead+Vector3.back*7),city.WorldPoint(lead));
            city.Pursuit.Select(city);
            Assert.AreEqual(0,city.Pursuit.Rank(1));
            Assert.AreEqual(-1,city.Pursuit.Rank(0));
            Assert.Less(Vector3.Distance(far,city.Roster[0].Pivot.position),.01f);
            city.Dispatch.Report(Crime.Assault);
            city.Pursuit.Select(city);
            Assert.AreEqual(1,city.Pursuit.Rank(0));
            city.Roster[1].Withdrawing=true;
            city.Pursuit.Select(city);
            Assert.AreEqual(0,city.Pursuit.Rank(0));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void StreetSearchSendsTheNearOfficerToTheReportRegardlessOfSlot(int near)
        {
            Move(MissionBend.Garden);
            var report=city.Address(shops[0])+Vector3.back*10;
            var target=city.WorldPoint(report);
            city.Active.CityReport(Crime.Robbery,report);
            Assert.AreEqual(-1,city.Perimeter);
            city.Active.SpawnCity(near,city.WorldPoint(report+Vector3.right*6),target);
            city.Active.SpawnCity(1-near,city.WorldPoint(report+Vector3.left*18),target);
            Step(1);
            var first=city.Roster[near];
            var other=city.Roster[1-near];
            var nearGoal=first.Destination;
            var otherGoal=other.Destination;
            int ticks=1;
            while (ticks<100 && (first.Pivot.position-target).sqrMagnitude>=2 &&
                   (other.Pivot.position-target).sqrMagnitude>=2)
            {
                Step(1);
                ticks++;
            }
            Debug.Log($"Street report near slot {near}, first arrival {ticks*.05f:F2}s, initial goal offsets {Vector3.Distance(nearGoal,target):F1}m and {Vector3.Distance(otherGoal,target):F1}m");
            Assert.Less(Vector3.Distance(nearGoal,target),.01f);
            Assert.Greater(Vector3.Distance(otherGoal,target),2);
            Assert.Less((first.Pivot.position-target).sqrMagnitude,2);
            Assert.False(city.Dispatch.Pursued);
            Assert.AreEqual(report,city.Lead);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void DistantReportKeepsTheClosestResponderOnFootAndDelaysRelief(int near)
        {
            Move(MissionBend.Garden);
            var first=city.Address(shops[0])+Vector3.back*10;
            var next=city.Address(shops[1])+Vector3.forward*10;
            var closer=first+Vector3.right*6;
            var farther=first+Vector3.left*18;
            city.Active.CityReport(Crime.Robbery,first);
            city.Active.SpawnCity(near,city.WorldPoint(closer),city.WorldPoint(first));
            city.Active.SpawnCity(1-near,city.WorldPoint(farther),city.WorldPoint(first));
            Assert.True(city.CanRetire(closer) && city.CanRetire(farther));
            city.Active.CityReport(Crime.Robbery,next);
            Assert.AreEqual(1,Count());
            Assert.True(city.Roster[near].Ready);
            Assert.Less(Vector3.Distance(city.Roster[near].Pivot.position,city.WorldPoint(closer)),.01f);
            Step(59);
            Assert.AreEqual(1,Count());
            Assert.Greater(Vector3.Distance(city.Roster[near].Pivot.position,city.WorldPoint(closer)),1);
            Step(21);
            Assert.AreEqual(2,Count());
            Assert.AreEqual(Crime.Robbery,city.Dispatch.Heat);
            Assert.False(city.Dispatch.Pursued);
        }

        [Test]
        public void RedirectDoesNotRemoveALoneOfficerOrReplacePoliceNearTheReport()
        {
            Move(MissionBend.Garden);
            var first=city.Address(shops[0])+Vector3.back*10;
            var next=city.Address(shops[1])+Vector3.forward*10;
            city.Active.CityReport(Crime.Robbery,first);
            city.Active.SpawnCity(0,city.WorldPoint(first),city.WorldPoint(next));
            city.Active.CityReport(Crime.Robbery,next);
            Assert.True(city.Roster[0].Ready);
            city.Active.SpawnCity(1,city.WorldPoint(next),city.WorldPoint(first));
            city.Active.CityReport(Crime.Robbery,first);
            Assert.AreEqual(2,Count());
            Assert.AreEqual(first,city.Lead);
        }

        [Test]
        public void FreeRoamScalesPlayerAndEveryShopEqually()
        {
            var game=city.GetComponent<Robbery>();
            Assert.AreEqual(1f,PlayerMotion.SpeedScale(false));
            float scale=PlayerMotion.FreeRoamMultiplier;
            Assert.Greater(scale,1f);
            Assert.AreEqual(PlayerMotion.UnarmedSpeed*scale,game.GroundSpeed(false,false,false));
            Assert.AreEqual(PlayerMotion.SprintSpeed*scale,game.GroundSpeed(false,false,true));
            Assert.AreEqual(1.7f*scale,game.GroundSpeed(false,true,false));
            Assert.AreEqual(1.6f*scale,game.GroundSpeed(true,false,false));
            foreach (var shop in shops)
            {
                Assert.AreEqual(1.44f*scale,shop.TravelDistance(1.44f,1));
                Assert.AreEqual(4.25f*scale,shop.TravelDistance(4.25f,1));
            }
        }

        void Step(int frames)
        {
            for(int i=0;i<frames;i++)
            {
                Physics.SyncTransforms();
                city.TickOtherAlarms(.05f);
                city.Active.ObserveWeapon(WeaponType.Fists,city.transform.position,.05f);
            }
        }

        void Move(Vector3 point)
        {
            player.enabled=false;
            player.transform.position=city.WorldPoint(point)+Vector3.up*.02f;
            player.enabled=true;
            float yaw=0;
            city.Approach(player,ref yaw);
            Physics.SyncTransforms();
        }

        [Test]
        public void LocalSecurityHandsOffOneCallWithoutSharingSightWithPolice()
        {
            Move(MissionBend.BankEntrance+Vector3.back*4);
            var team=System.Array.FindAll(city.Active.Witnesses,w=>w.BankGuard);
            foreach (var w in city.Active.Witnesses)
                if (!w.BankGuard) w.Health.Hit(StrikeKind.Bash,true,false);
            team[0].Alarm(Crime.Assault);
            team[1].Alarm(Crime.Assault);
            Step(15);
            Assert.True(team[0].Dialing);
            Assert.False(team[1].Dialing);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            float progress=city.Active.GuardCall.RingProgress;
            team[0].Health.Hit(StrikeKind.Bash,true,false);
            Step(1);
            Assert.True(team[1].Dialing);
            Assert.Less(city.Active.GuardCall.RingProgress,progress);
            Step(62);
            Assert.AreEqual(Crime.Assault,city.Dispatch.Heat);
            var incident=city.Lead;
            Move(MissionBend.BankEntrance+Vector3.back*8);
            Step(4);
            Assert.AreEqual(incident,city.Lead);
        }

        [Test]
        public void BankIncidentAndUnfinishedWiringSurviveOtherShopVisits()
        {
            Move(MissionBend.BankEntrance+Vector3.back*4);
            var roster=city.Active.Witnesses;
            var relay=city.Stations.Find(s=>s.kind==MissionBend.Fixture.Relay);
            var v=city.Vault;
            v.Tools=true;
            for(int i=0;i<4 && !city.CutLead();i++) v.Move(1);
            city.TripBank(relay);
            Assert.AreEqual(Crime.Robbery,city.Dispatch.Heat);
            Assert.AreEqual(Vector3.Scale(city.CityPoint(relay.Origin),new Vector3(1,0,1)),city.Lead);
            Assert.AreEqual(MissionBend.BankSite,city.Perimeter);
            Assert.True(city.AtReportedShop(MissionBend.BankEntrance+Vector3.back*26));
            for(int i=0;i<MissionBend.Capacity;i++) Assert.True(city.Routes.Open(city.Post(i)));
            Step(85);
            Assert.GreaterOrEqual(Count(),2);
            Move(city.Address(shops[1]));
            Assert.False(city.Active.AtBank);
            Move(MissionBend.BankEntrance+Vector3.back*4);
            Assert.AreSame(roster,city.Active.Witnesses);
            Assert.AreEqual(1,city.Vault.Cuts);
            Assert.True(city.Vault.Tools);
            Step(10);
        }

        void Alarm(Store shop)=>typeof(Store).GetMethod("SoundAlarm",Private).Invoke(shop,new object[]{Vector3.zero});
        int Count()=>System.Array.FindAll(city.Roster,c=>c.Ready && !c.Withdrawing).Length;

        [Test]
        public void ShopsShareOfficersAndRedirectEvenWithoutEscalation()
        {
            Assert.AreEqual(shops[0].PotentialLoot+shops[1].PotentialLoot+shops[2].PotentialLoot+city.BankValue,city.PotentialLoot);
            Move(MissionBend.Garden);
            Alarm(shops[0]);
            Step(85);
            Assert.AreEqual(2,Count());
            var cop=city.Roster[0];
            var start=city.CityPoint(cop.Pivot.position);
            Assert.Greater(Vector3.Distance(start,city.CityPoint(city.Roster[1].Pivot.position)),2);
            Assert.Greater(Vector3.Distance(start,MissionBend.Garden),15);
            Assert.AreSame(shops[0].patrol,shops[2].patrol);
            Move(city.Address(shops[2])+Vector3.back*13);
            Assert.AreSame(shops[2],city.Active);
            Assert.Less(Vector3.Distance(start,city.CityPoint(cop.Pivot.position)),.01f);
            var support=city.CityPoint(city.Roster[1].Pivot.position);
            bool hidden=city.CanRetire(support);
            Alarm(shops[1]);
            bool redeployed=!city.Roster[1].Ready;
            if (!hidden) Assert.False(redeployed);
            Assert.AreEqual(Crime.Robbery,city.Dispatch.Heat);
            Assert.AreEqual(city.Address(shops[1]),city.Lead);
            for(int i=0;i<85;i++)
            {
                var target=city.StreetLead;
                bool waiting=!city.Roster[1].Ready;
                Step(1);
                if (waiting && city.Roster[1].Ready)
                    Assert.That(Vector3.Distance(city.Roster[1].Origin,target),Is.InRange(31.99f,76f));
            }
            Assert.AreEqual(2,Count());
            Assert.Greater(Vector3.Distance(start,city.CityPoint(cop.Pivot.position)),1);
            if (!redeployed)
                Assert.That(Vector3.Distance(city.CityPoint(city.Roster[1].Pivot.position),support),Is.InRange(1f,30f));
        }

        [Test]
        public void FootResponseWalksInsideEveryStoreAndBackOut()
        {
            foreach(var shop in shops)
            {
                var address=city.Address(shop);
                var door=shop.Royale ? Quaternion.Euler(0,-.374f*Mathf.Rad2Deg,0)*Vector3.back :
                    shop.Market ? Vector3.forward : Vector3.back;
                var p=address+door*7;
                var inside=address+door*3;
                Assert.True(city.Routes.Open(p),shop.name+" sidewalk "+address);
                for(int i=0;i<2;i++)
                {
                    var goal=i==0 ? inside : address+door*7;
                    for(int j=0;j<100 && (goal-p).sqrMagnitude>.1f;j++)
                    {
                        var step=city.Routes.Next(p,goal);
                        Assert.True(city.Routes.Clear(p,step));
                        p=Vector3.MoveTowards(p,step,.2f);
                    }
                    Assert.Less(Vector3.Distance(p,goal),.4f,"Door at "+address+" stopped at "+p);
                }
            }
        }

        [Test]
        public void LockdownReinforcesInWavesThenCoolsOneLevelAtATime()
        {
            Move(MissionBend.Garden);
            Alarm(shops[0]);
            city.Dispatch.Report(Crime.Lockdown);
            Step(59);
            Assert.Zero(Count());
            Step(3);
            Assert.AreEqual(1,Count());
            Step(320);
            Assert.AreEqual(8,Count());
            Assert.True(city.Dispatch.Cooling);
            foreach(var heat in new[]{Crime.Manhunt,Crime.Killing,Crime.Assault,Crime.Robbery,Crime.None})
            {
                for(int j=0;j<430 && city.Dispatch.Heat>heat;j++) Step(1);
                Assert.AreEqual(heat,city.Dispatch.Heat);
                Step(1);
                Assert.AreEqual(MissionBend.Strength(heat),Count());
                Assert.AreEqual(heat!=Crime.None,city.Active.ExitBlocked);
            }
        }

        [Test]
        public void UnheardGunshotDoesNotAlertDispatch()
        {
            Move(MissionBend.Garden);
            city.Active.ReactToAttack(true,city.transform.position);
            Step(160);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            Assert.Zero(Count());
        }

        [Test]
        public void HearingAShotRequiresACompletedCallEvenAfterChangingShops()
        {
            var shot=city.Address(shops[0])+Vector3.back*10;
            Move(shot);
            city.Active.ReactToAttack(true,city.transform.position);
            Assert.AreEqual(Crime.Assault,shops[0].Witnesses[0].Call.Known);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            Move(city.Address(shops[1])+Vector3.forward*9);
            Step(55);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            Step(70);
            Assert.AreEqual(Crime.Assault,city.Dispatch.Heat);
            Assert.Less(Vector3.Distance(shot,city.Lead),.1f);
            Assert.False(city.AtReportedShop(city.Address(shops[0])));
        }

        [Test]
        public void InterruptedGunshotCallsDoNotReachDispatch()
        {
            Move(city.Address(shops[0])+Vector3.back*10);
            city.Active.ReactToAttack(true,city.transform.position);
            foreach(var witness in shops[0].Witnesses) witness.Call.Threaten(30);
            Move(city.Address(shops[1])+Vector3.forward*9);
            Step(150);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            Assert.AreEqual(0,Count());
        }

        [Test]
        public void DirectOfficerSightReportsGunfireImmediately()
        {
            var point=city.Address(shops[0])+Vector3.back*9;
            Move(point);
            city.Active.SpawnCity(0,city.WorldPoint(point+Vector3.back*4),city.WorldPoint(point));
            Physics.SyncTransforms();
            city.Active.ReactToAttack(true,city.transform.position);
            Assert.AreEqual(Crime.Assault,city.Dispatch.Heat);
            Assert.True(city.Dispatch.Pursued);
        }

        [Test]
        public void StreetReportDelaysTheWaveAndNeverSpawnsAnOfficerInView()
        {
            var here=city.transform.position;
            city.Report(city.CityPoint(here),true);
            city.Dispatch.Report(Crime.Assault,true);
            Step(59);
            Assert.Zero(Count());
            Assert.AreEqual(Crime.Assault,city.Dispatch.Heat);
            Assert.Less(Vector3.Distance(city.Lead,city.Spawn),.3f);
            var camera=city.GetComponent<Camera>();
            for(int i=0;i<120 && Count()<3;i++)
            {
                int prior=Count();
                Step(1);
                if (Count()<=prior) continue;
                var cop=city.Roster[prior];
                Assert.Greater(Vector3.Distance(here,cop.Pivot.position),MissionBend.SpawnClearance-.5f);
                var screen=camera.WorldToViewportPoint(cop.Eyes);
                if (screen.z>0 && screen.x>0 && screen.x<1 && screen.y>0 && screen.y<1)
                {
                    Assert.True(Physics.Linecast(here,cop.Eyes,out var hit));
                    Assert.AreNotSame(cop.Body,hit.collider);
                }
            }
            Assert.AreEqual(3,Count());
        }

        [Test]
        public void RemoteCallBringsOfficersToTheFrontWithoutEntering()
        {
            var caller=shops[0].Witnesses[1];
            caller.Alarm();
            Move(MissionBend.Garden);
            Step(125);
            Assert.AreEqual(Crime.Robbery,city.Dispatch.Heat);
            Assert.AreEqual(city.Address(shops[0]),city.Lead);
            bool arrived=false;
            for(int i=0;i<240;i++)
            {
                Step(1);
                foreach(var c in city.Roster)
                {
                    if (!c.Ready) continue;
                    var p=city.CityPoint(c.Pivot.position);
                    Assert.AreEqual(-1,city.Interior(p));
                    arrived|=Vector3.Distance(p,city.PerimeterFocus)<12;
                }
            }
            Assert.True(arrived);
        }

        [Test]
        public void ReportedSitesHoldHeatEvenBehindCoverAndReleaseOnLeaving()
        {
            var centre=city.Address(shops[0]);
            Move(centre+Vector3.forward*15);
            Alarm(shops[0]);
            Assert.True(city.AtReportedShop(centre+Vector3.right*18));
            Assert.False(city.AtReportedShop(centre+Vector3.right*18.1f));
            Assert.False(city.AtReportedShop(city.Address(shops[1])));
            Step(260);
            Assert.AreEqual(Crime.Robbery,city.Dispatch.Heat);
            Assert.False(city.Dispatch.Cooling);
            Assert.False(city.Arrest.Busted);
            Move(MissionBend.Garden);
            Step(20);
            Assert.True(city.Dispatch.Cooling);
            Move(centre+Vector3.forward*15);
            Step(1);
            Assert.False(city.Dispatch.Cooling);
            Move(MissionBend.Garden);
            Step(110);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            Assert.False(city.AtReportedShop(centre));
        }

        [Test]
        public void TwoReportsKeepBothZonesUntilHeatClears()
        {
            Move(MissionBend.Garden);
            Alarm(shops[0]);
            Alarm(shops[1]);
            Assert.True(city.AtReportedShop(city.Address(shops[0])));
            Assert.True(city.AtReportedShop(city.Address(shops[1])));
            Assert.False(city.AtReportedShop(city.Address(shops[2])));
            Step(355);
            Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            Assert.False(city.AtReportedShop(city.Address(shops[0])));
            Assert.False(city.AtReportedShop(city.Address(shops[1])));
        }

        [Test]
        public void StreetReportDoesNotInventAStore()
        {
            city.Report(city.Spawn,true);
            Assert.AreEqual(-1,city.Perimeter);
            foreach(var shop in shops) Assert.False(city.AtReportedShop(city.Address(shop)));
            var centre=city.Address(shops[0]);
            city.Report(centre,false);
            city.Dispatch.Report(Crime.Killing,true);
            Assert.AreEqual(0,city.Perimeter);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DistrictPoliceHoldOutsideEachStore(int site)
        {
            var centre=city.Address(shops[site]);
            Move(centre);
            Alarm(shops[site]);
            Step(260);
            Assert.AreEqual(site,city.Perimeter);
            Assert.False(city.Dispatch.Cooling);
            Assert.AreEqual(2,Count());
            Assert.Zero(city.Arrest.Progress);
            Assert.False(city.Status.Stunned);
            for(int i=0;i<MissionBend.Capacity;i++)
            {
                Assert.True(city.Routes.Open(city.Post(i)),"Blocked post "+i);
                if(city.Roster[i].Ready)
                    Assert.AreEqual(-1,city.Interior(city.CityPoint(city.Roster[i].Pivot.position)));
            }
        }

        [Test]
        public void ArmedOfficerShootsFromThePerimeterWithoutEntering()
        {
            var centre=city.Address(shops[0]);
            Move(centre+new Vector3(-2,0,-4));
            Alarm(shops[0]);
            city.Dispatch.Report(Crime.Killing);
            city.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            var post=city.WorldPoint(centre+new Vector3(-2,0,-10));
            city.Active.SpawnCity(0,post,player.transform.position);
            var officer=city.Roster[0];
            officer.Vision.Confirm(0);
            var rounds=officer.Gun.Rounds;
            for (int i=0;i<55 && officer.Gun.Rounds==rounds;i++)
            {
                officer.Pivot.SetPositionAndRotation(post,Quaternion.identity);
                Step(1);
            }
            Assert.Less(officer.Gun.Rounds,rounds);
            Assert.AreEqual(Store.Duty.Contain,officer.Assignment);
            Assert.False(city.Active.Inside(officer.Pivot.position));
        }

        [Test]
        public void WindowAllowsImmediateFireAboveSolidBase()
        {
            var centre=city.Address(shops[0]);
            Move(centre+new Vector3(-2,0,-4));
            Alarm(shops[0]);
            city.Dispatch.Report(Crime.Killing);
            var post=city.WorldPoint(centre+new Vector3(-2,0,-10));
            city.Active.SpawnCity(0,post,player.transform.position);
            var officer=city.Roster[0];
            Assert.True(ActorVision.CanSee(post+Vector3.up*1.5f,Vector3.forward,player.transform.position+Vector3.up*1.5f,officer.Body,null,16));
            Assert.False(ActorVision.CanSee(post+Vector3.up*.4f,Vector3.forward,player.transform.position+Vector3.up*.4f,officer.Body,null,16));
            var ray=new Ray(post+Vector3.up*1.5f,Vector3.forward);
            Assert.True(Physics.Raycast(ray,out var wall,6f));
            Assert.True(GlassPane.Passes(wall,out var pane));
            Assert.True(pane.Surface.enabled);
            city.Active.FirstSurface(ray,StrikeKind.Bullet,out _,out _,out var impact,officer);
            Assert.AreNotSame(wall.collider,impact.collider);
            Assert.True(pane.Surface.enabled,"Checking aim must leave the pane intact");
            var barrier=new GameObject("Solid cover");
            try
            {
                barrier.transform.position=ray.GetPoint(3);
                barrier.AddComponent<BoxCollider>();
                Physics.SyncTransforms();
                city.Active.Strike(new Ray(ray.GetPoint(1),ray.direction),StrikeKind.Bullet,out _);
                Assert.True(pane.Surface.enabled,"Solid cover stops the shot before the glass");
            }
            finally { Object.DestroyImmediate(barrier); }
            city.Active.Strike(new Ray(ray.GetPoint(1),ray.direction),StrikeKind.Bullet,out _);
            Assert.False(pane.Surface.enabled);
            Assert.True(wall.collider.enabled);
            Assert.AreEqual(0,city.Perimeter);
        }

        [Test]
        public void CloseContactArrestUsesTheJobLossRules()
        {
            Move(new Vector3(0,0,-8));
            Alarm(shops[0]);
            Step(63);
            var cop=city.Roster[0];
            cop.Pivot.SetPositionAndRotation(new Vector3(0,0,-7),Quaternion.Euler(0,180,0));
            Step(46);
            Assert.True(city.Arrest.Busted);
            var game=city.GetComponent<Robbery>();
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            typeof(Robbery).GetMethod("LateUpdate",Private).Invoke(game,null);
            Assert.AreEqual(JobOutcome.Busted,typeof(Robbery).GetField("outcome",Private).GetValue(game));
            Assert.AreEqual(0,GameSession.Current.inventory.pack.Count);
            Assert.IsNull(GameSession.Current.equippedMagazine);
        }

        [Test]
        public void DeathWhileWantedLosesThePackAndStopsBothTracks()
        {
            var game=city.GetComponent<Robbery>();
            var mix=(SceneMusic.AlternatingLoops)typeof(Robbery).GetField("districtMusic",Private).GetValue(game);
            mix.Advance(125);
            Alarm(shops[0]);
            mix.Advance(0,true);
            game.TakeDamage(Robbery.MaxHealth,Vector3.zero);
            Assert.AreEqual(JobOutcome.Died,typeof(Robbery).GetField("outcome",Private).GetValue(game));
            Assert.AreEqual(0,GameSession.Current.inventory.pack.Count);
            foreach(var audio in game.GetComponents<AudioSource>())
                if (audio.clip==Cue.MissionBendSolo.Clip() || audio.clip==Cue.ExitWithCash.Clip() || audio.clip==Cue.CornerStoreMusic.Clip())
                    Assert.False(audio.isPlaying);
        }

        [Test]
        public void OfficerLossReplacesTheSlotWithoutMovingThePartner()
        {
            Move(MissionBend.Garden);
            Alarm(shops[0]);
            Step(85);
            var first=city.Roster[0];
            var second=city.Roster[1];
            first.Health.Hit(StrikeKind.Bullet,true,true);
            city.Dispatch.OfficerDown();
            Step(84);
            Assert.AreNotSame(first,city.Roster[0]);
            Assert.AreSame(second,city.Roster[1]);
            Assert.AreSame(city.Roster[0],shops[2].patrol[0]);
            Assert.AreEqual(Crime.Killing,city.Dispatch.Heat);
        }

        [Test]
        public void SearchSharesClearedGroundAndDoesNotFollowHiddenMovement()
        {
            var lead=city.Address(shops[0])+Vector3.back*10;
            var from=lead+Vector3.back*28;
            for(int slot=0;slot<4;slot++)
                city.Active.SpawnCity(slot,city.WorldPoint(from+Vector3.right*slot),city.WorldPoint(lead));
            city.Report(lead,true);
            city.Observe(false,.05f);
            Assert.AreEqual(lead,city.Goal(0,0,from));
            var one=city.Goal(1,1,from);
            var two=city.Goal(2,2,from);
            Assert.True(city.Routes.Open(one) && city.Routes.Open(two));
            Assert.GreaterOrEqual(Vector3.Distance(one,two),4);
            Move(MissionBend.Parking);
            city.Observe(false,1);
            Assert.AreEqual(one,city.Goal(1,1,from));
            Move(MissionBend.Garden);
            Assert.AreEqual(two,city.Goal(2,2,from));
            var next=city.Goal(1,1,one);
            Assert.True(Vector3.Distance(next,one)>=2.5f || !city.Routes.Clear(one,next));
            var replacement=city.Goal(3,3,from);
            Assert.True(Vector3.Distance(replacement,one)>=2.5f || !city.Routes.Clear(one,replacement));
            var street=city.Address(shops[1])+Vector3.forward*10;
            city.Noise(city.WorldPoint(street));
            city.Observe(false,.05f);
            Assert.AreEqual(street,city.Goal(0,0,from));
        }

        [Test]
        public void SearchUsesConnectedPathsEvenAfterLongRangeSpawnSampling()
        {
            var lead=city.Address(shops[0]);
            city.Routes.Focus(lead);
            Assert.True(city.Routes.Candidate(new System.Random(1),24,65,out _));
            var points=new Vector3[DistrictSearch.Samples];
            var distances=new float[points.Length];
            int count=city.Routes.SearchPoints(lead,points,distances);
            Assert.Greater(count,12);
            bool aroundCorner=false;
            for(int i=0;i<count;i++)
            {
                Assert.True(city.Routes.Open(points[i]));
                Assert.LessOrEqual(distances[i],20);
                aroundCorner|=!city.Routes.Clear(lead,points[i]);
            }
            Assert.True(aroundCorner);
        }

        [Test]
        public void SightLossFreezesTheFixAndReacquisitionResetsCooling()
        {
            Move(MissionBend.Garden);
            Alarm(shops[0]);
            Move(new Vector3(0,0,-8));
            Step(63);
            var cop=city.Roster[0];
            cop.Pivot.SetPositionAndRotation(new Vector3(0,0,-5.7f),Quaternion.Euler(0,180,0));
            Step(20);
            Assert.True(city.Dispatch.Pursued);
            var observed=city.Lead;
            Move(MissionBend.Parking);
            Step(50);
            Assert.True(city.Dispatch.Cooling);
            Assert.AreEqual(observed,city.Lead);
            Assert.True(city.Active.ExitBlocked);
            Move(new Vector3(0,0,-8));
            cop.Pivot.SetPositionAndRotation(new Vector3(0,0,-5.7f),Quaternion.Euler(0,180,0));
            Step(1);
            Assert.False(city.Dispatch.Cooling);
            Move(MissionBend.Parking);
            Step(90);
            Assert.AreEqual(Crime.Robbery,city.Dispatch.Heat);
        }
    }
}
