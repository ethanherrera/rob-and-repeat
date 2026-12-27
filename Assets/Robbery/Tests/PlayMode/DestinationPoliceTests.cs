#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed partial class DestinationTests
    {
        static IEnumerator Visit(GameSession.Job job,int seed)
        {
            GameSession.Reattach(GameSaveData.NewCareer());
            GameSession.Selected=job;
            Random.InitState(seed);
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstResponseAndBackupWaitOutsideThenWalkThroughTheOpenDoor()
        {
            foreach (var map in AlphaLevel.Maps)
            for (int side=0;side<2;side++)
            {
                yield return Visit(map.job,168+side);
                var game=Arrive();
                var city=game.GetComponent<MissionBend>();
                var body=game.GetComponentInParent<CharacterController>();
                var job=game.LiveJob;
                Assert.AreSame(job.exits[side],job.Arrival,map.id);
                // Replay the same candidate draws independently of loot and actor rolls.
                var approaches=typeof(MissionBend).GetField("approaches",
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                approaches.SetValue(city,new System.Random(168+side));
                var (feet,entry)=map.job switch
                {
                    GameSession.Job.Airport => (new Vector3(7.53f,.07f,12.84f),2),
                    GameSession.Job.Hotel => (new Vector3(-6.24f,.03f,8.72f),17),
                    GameSession.Job.Train => (new Vector3(-9.61f,.04f,0),0),
                    GameSession.Job.Ship => (new Vector3(-9,.185f,-2.25f),4),
                    GameSession.Job.Museum => (new Vector3(-20.25f,.03f,-3.28f),1),
                    _ => throw new System.ArgumentOutOfRangeException(map.id)
                };
                game.PlaceVisitor(feet,map.job==GameSession.Job.Hotel ? 145 : map.job==GameSession.Job.Train ? -90 : 40);
                Physics.SyncTransforms();
                var level=game.Visiting;
                var door=level.actions[entry];
                string visit=map.id+" "+job.Arrival.name;
                Assert.False(door.Open,visit);
                Assert.False(city.Routes.Exterior(feet),visit);
                if (map.job==GameSession.Job.Airport)
                {
                    // An open, roofed loading bay is connected to the apron.
                    var apron=new Vector3(25,0,15);
                    var bay=new Vector3(25,0,19);
                    Assert.True(city.Routes.Clear(apron,bay));
                    Assert.True(city.Routes.Exterior(apron));
                    Assert.False(city.Routes.Exterior(bay));
                }
                if (map.job==GameSession.Job.Ship)
                {
                    // The mooring bollard is below sea level on this grid, but
                    // crossing its support discontinuity would be a .86 m jump.
                    var pier=new Vector3(-24.75f,-1.99f,-26.25f);
                    var other=new Vector3(-24.75f,-1.99f,-23.4f);
                    Assert.False(city.Routes.Clear(pier,other));
                    Assert.False(city.Routes.Clear(other,pier));
                    Assert.AreNotEqual(pier,city.Routes.Next(pier,other));
                }
                Assert.AreEqual(Crime.None,city.Dispatch.Heat,visit);
                Assert.AreEqual(job.people.Length,game.alphaPeople.Count,visit);
                foreach (var c in city.Roster) Assert.False(c.Ready || c.Pivot.gameObject.activeInHierarchy,visit);
                game.AlphaReport(game.transform.position,alarm:true);
                var report=city.Lead;
                var inward=map.job==GameSession.Job.Ship ? Vector3.right : Vector3.forward;
                var last=new Vector3[city.Roster.Length];
                int spawned=0;
                bool crossed=false;
                for(int tick=1;tick<=1100 && !crossed;tick++)
                {
                    if(tick==100) city.Active.CityReport(Crime.Killing,report);
                    if(tick>=240 && tick%80==0) city.Active.CityReport(Crime.Robbery,report);
                    // Allow powered doors to time out normally between presses.
                    if(tick==211 && map.job==GameSession.Job.Museum) game.TickAlphaLoot(level.actions[3],true);
                    if(tick>=211 && (tick-211)%100==0 && !door.Open) game.TickAlphaLoot(door,true);
                    level.Advance(.05f,body);
                    Physics.SyncTransforms();
                    city.Active.AdvanceVenue(.05f);
                    for(int i=0;i<city.Roster.Length;i++)
                    {
                        var cop=city.Roster[i];
                        if(!cop.Ready) continue;
                        if(i==spawned)
                        {
                            Assert.GreaterOrEqual(tick,60,visit);
                            Assert.True(city.Routes.Exterior(cop.Origin),visit+" slot "+i);
                            Assert.AreEqual(cop.Origin,city.Routes.Next(cop.Origin,report),visit+" sealed");
                            last[i]=cop.Origin;
                            spawned++;
                        }
                        var p=cop.Pivot.position;
                        var step=p-last[i];
                        Assert.LessOrEqual(Mathf.Abs(step.y),.21f,visit);
                        step.y=0;
                        Assert.LessOrEqual(step.magnitude,.27f,visit);
                        if (step.sqrMagnitude>0) Assert.True(city.Routes.CanWalk(last[i],p),visit);
                        if (tick<211) Assert.True(city.Routes.Exterior(p),visit+" sealed");
                        if (Vector3.Dot(last[i]-door.at,inward)<0 && Vector3.Dot(p-door.at,inward)>=0 &&
                            Vector3.Distance(p,door.at)<2)
                        {
                            Assert.True(door.Open || door.Moving,visit);
                            crossed=true;
                        }
                        last[i]=p;
                    }
                    if(tick==210) Assert.AreEqual(4,spawned,visit);
                }
                Assert.True(crossed,visit+" "+door.label);
                foreach(var gate in job.gates) Assert.False(level.actions[gate.action].Open,visit);
            }
        }

        [UnityTest]
        public IEnumerator ClosingTheGalleryRouteSendsTheSameOfficerAroundToLoading()
        {
            yield return Visit(GameSession.Job.Museum,169);
            var game=Arrive();
            var city=game.GetComponent<MissionBend>();
            var level=game.Visiting;
            var body=game.GetComponentInParent<CharacterController>();
            var report=new Vector3(-20.25f,0,-3.28f);
            game.PlaceVisitor(report+Vector3.up*.03f,40);
            level.actions[1].Reset(true);
            level.actions[3].Reset(true);
            Physics.SyncTransforms();
            city.Report(report,true);
            // Replay the West launch approach that stalled at the plaza corner.
            city.Active.SpawnCity(0,new Vector3(24.25f,0,-14.5f),report);
            var cop=city.Roster[0];
            bool loading=false;
            for(int tick=1;tick<=800;tick++)
            {
                if (tick==130)
                {
                    Assert.Less(cop.Pivot.position.x,-5);
                    foreach (int index in new[]{1,19,10,8}) game.TickAlphaLoot(level.actions[index],true);
                }
                level.Advance(.05f,body);
                city.Routes.Refresh();
                var from=cop.Pivot.position;
                cop.CityWalk(city.Active,.05f);
                Assert.LessOrEqual(Vector3.Distance(from,cop.Pivot.position),.27f);
                if (Vector3.Distance(cop.Pivot.position,level.actions[19].at)<1.5f) loading=true;
            }
            Assert.True(loading);
            Assert.False(level.actions[1].Open);
            Assert.Less(Vector3.Distance(report,cop.Pivot.position),1);
        }

        [UnityTest]
        public IEnumerator TrainApproachPassesAPostedOfficerAndFitsThroughEitherSingleCellDoor()
        {
            yield return Visit(GameSession.Job.Train,169);
            var game=Arrive();
            var city=game.GetComponent<MissionBend>();
            var level=game.Visiting;
            var report=new Vector3(-9.61f,0,0);
            game.PlaceVisitor(report+Vector3.up*.04f,-90);
            for (int i=0;i<100;i++) game.TickAlphaPeople(.05f);
            level.actions[0].Reset(true);
            Physics.SyncTransforms();
            city.Routes.Refresh();
            city.Report(report,true);
            // The usual sidestep from this approach points into the carriage.
            var post=new Vector3(-19.3189f,.01f,-2.5015f);
            city.Active.SpawnCity(0,new Vector3(-18.6425f,.01f,-2.6396f),report);
            city.Active.SpawnCity(1,post,report);
            city.Roster[1].Order(Store.Duty.Guard,report);
            var cop=city.Roster[0];
            for (int i=0;i<120;i++)
            {
                cop.CityWalk(city.Active,.05f);
                Assert.GreaterOrEqual(Vector3.Distance(cop.Pivot.position,post),.62f);
            }
            Assert.Less(Vector3.Distance(report,cop.Pivot.position),1);

            // A sub-millimetre offset from the dining doorway is already
            // within the mover's tolerance. Don't keep requesting that centre.
            level.actions[2].Reset(true);
            Physics.SyncTransforms();
            city.Routes.Refresh();
            var line=new Vector3(-6.4992f,.01f,-2.5f);
            Assert.Greater(city.Routes.Next(line,new Vector3(-6.5f,0,0)).z,-2);
        }

        [UnityTest]
        public IEnumerator HotelSliderWaitsForAnOfficerThenClosesAfterTheNormalDelay()
        {
            yield return Visit(GameSession.Job.Hotel,169);
            var game=Arrive();
            var city=game.GetComponent<MissionBend>();
            var level=game.Visiting;
            var door=level.actions[17];
            var body=game.GetComponentInParent<CharacterController>();
            game.PlaceVisitor(new Vector3(-6.24f,.03f,8.72f),145);
            door.Reset(true);
            Physics.SyncTransforms();
            var goal=new Vector3(.55f,0,.54f);
            city.Report(goal,true);
            city.Active.SpawnCity(0,new Vector3(.55f,0,-2.05f),goal);
            var cop=city.Roster[0];
            void Walk(int ticks)
            {
                for(int i=0;i<ticks;i++)
                {
                    level.Advance(.05f,body);
                    city.Routes.Refresh();
                    cop.CityWalk(city.Active,.05f);
                }
            }
            Walk(80);
            Assert.Less(Mathf.Abs(cop.Pivot.position.z-door.at.z),.15f);
            Assert.True(door.Open);
            Assert.False(door.Toggle(body));
            cop.Order(Store.Duty.Investigate,new Vector3(.55f,0,4.25f));
            Walk(35);
            Assert.Greater(cop.Pivot.position.z,2);
            Assert.True(door.Open);
            Walk(25);
            Assert.False(door.Open || door.Moving);
        }
    }
}
#endif
