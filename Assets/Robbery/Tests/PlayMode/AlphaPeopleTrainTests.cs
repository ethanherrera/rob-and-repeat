#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed partial class AlphaPeopleTests
    {
        [Test]
        public void CopperlarkRoutesAndPublicCredentialsClearClosedAndOpenFittings()
        {
            game.EnterAlphaJob(Train,1234);
            var level=game.Visiting;
            var job=game.LiveJob;
            // Ignore the player and active pocket targets when probing the terrain.
            var body=game.GetComponentInParent<CharacterController>();
            body.enabled=false;
            void Clear(Vector3 feet,string name)
            {
                const int layers=Physics.DefaultRaycastLayers;
                const QueryTriggerInteraction solid=QueryTriggerInteraction.Ignore;
                if (!Physics.Raycast(feet+Vector3.up*.15f,Vector3.down,.24f,layers,solid) ||
                    Physics.CheckCapsule(feet+Vector3.up*.385f,feet+Vector3.up*1.425f,.375f,layers,solid))
                    Assert.Fail($"{name} lacks a supported 0.75 m passage at {feet:F3}");
            }
            try
            {
                foreach (bool opened in new[]{false,true})
                {
                    foreach (var action in level.actions) action.Reset(opened);
                    Physics.SyncTransforms();
                    foreach (var person in job.people)
                    {
                        var path=person.route;
                        Clear(path[0],person.name);
                        for (int i=1;i<path.Length;i++)
                        {
                            int steps=Mathf.CeilToInt(Vector3.Distance(path[i-1],path[i])/.1f);
                            for (int n=1;n<=steps;n++)
                                Clear(Vector3.Lerp(path[i-1],path[i],(float)n/steps),person.name);
                        }
                        if (string.IsNullOrEmpty(person.credential)) continue;
                        Assert.True(person.staff && !person.guard);
                        foreach (var point in path)
                        {
                            Assert.That(point.z,Is.InRange(-4.4f,-3.8f),person.name+" must stay on the public platform");
                            Assert.AreEqual(.04f,point.y,.001f);
                        }
                        Clear(path[0]-Quaternion.Euler(0,person.yaw,0)*Vector3.forward*1.15f,person.name+" rear");
                    }
                    foreach (var point in job.landmarks) Clear(point.at,point.name);
                    foreach (var exit in job.exits) Clear(exit.at,exit.name);
                }
            }
            finally { body.enabled=true; }
        }

        [Test]
        public void WestParcelHasAQuietWindowAndAWalkToBellwickWithoutBoarding()
        {
            game.EnterAlphaJob(Train,1234);
            var body=game.GetComponentInParent<CharacterController>();
            var motion=new PlayerMotion();
            void WalkTo(Vector3 goal)
            {
                for (int tick=0;tick<340;tick++)
                {
                    var delta=goal-body.transform.position;
                    if (delta.sqrMagnitude<.009f) return;
                    delta.y=0;
                    motion.Move(body,Vector3.ClampMagnitude(delta*60,PlayerMotion.WalkSpeed),
                        false,1f/60,game,false,false);
                }
                Assert.Fail($"Stalled at {body.transform.position:F2} before {goal:F2}");
            }
            var level=game.Visiting;
            var parcel=System.Array.Find(level.actions,a=>a.parts[0].node=="Parcel19Lid0");
            WalkTo(new Vector3(parcel.at.x,.04f,-4.14f));
            var stand=body.transform.position;
            game.transform.LookAt(parcel.at);
            Physics.SyncTransforms();
            Assert.AreSame(parcel,level.Focus(stand,game.transform));
            Assert.AreEqual(ItemDefinition.Change,game.AlphaContents(parcel).Item.definitionId);
            // Let both the porter and the guard look away before the theft.
            for (int i=0;i<600 && game.AlphaWitnessed(stand);i++) game.TickAlphaPeople(.05f);
            Assert.False(game.AlphaWitnessed(stand),"No unwatched opening in 30 seconds");
            int before=game.AlphaBag.Value;
            game.TickAlphaLoot(parcel,.02f,true,true);
            Assert.True(parcel.Open);
            parcel.Advance(.5f,body);
            Physics.SyncTransforms();
            Assert.False(parcel.Moving);
            game.TickAlphaLoot(parcel,.02f,true,true);
            game.TickAlphaLoot(parcel,1,false,true);
            Assert.AreEqual(before+50,game.AlphaBag.Value);
            Assert.False(game.AlphaAlerted);
            var steps=System.Array.Find(level.walks,w=>w.name=="Dining station steps").points;
            WalkTo(new Vector3(stand.x,.04f,-3));
            for (int i=steps.Length-1;i>=0;i--) WalkTo(steps[i]);
            var bellwick=System.Array.Find(game.LiveJob.exits,e=>e.name=="Bellwick steps");
            Assert.Less(Vector3.Distance(bellwick.at,body.transform.position),.12f);
            foreach (var action in level.actions) if (action.Door) Assert.False(action.Open);
        }
    }
}
#endif
