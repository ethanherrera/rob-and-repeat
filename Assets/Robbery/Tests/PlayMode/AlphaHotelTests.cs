#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaHotelTests : AlphaVisitTests
    {
        Robbery game;

        [UnitySetUp]
        public IEnumerator StartMaravelle()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="hotel"),1234);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Leave()
        {
            if (game && game.Visiting!=null) game.LeaveAlphaLevel();
        }

        [Test]
        public void StaffAccessAndPatrolPathsFitTheFurnishedRooms()
        {
            void Stand(Vector3 p,string name)
            {
                const int mask=Physics.DefaultRaycastLayers;
                const QueryTriggerInteraction solid=QueryTriggerInteraction.Ignore;
                Assert.IsTrue(Physics.Raycast(p+Vector3.up*.18f,Vector3.down,.28f,mask,solid),
                    name+" has no support at "+p);
                Assert.IsFalse(Physics.CheckCapsule(p+Vector3.up*.4f,p+Vector3.up*1.55f,.37f,mask,solid),
                    name+" obstructed at "+p);
            }
            var job=game.LiveJob;
            // The attendant unlatches the dressing door before crossing it.
            // Check the actual parked leaf, with the rest of the building closed.
            var dressing=System.Array.Find(game.Visiting.actions,a=>a.label=="Dressing door");
            dressing.Reset(true);
            Physics.SyncTransforms();
            foreach (var person in job.people)
            {
                var route=person.route;
                Stand(route[0],person.name);
                for (int i=1;i<route.Length;i++)
                {
                    int steps=Mathf.CeilToInt(Vector3.Distance(route[i-1],route[i])/.15f);
                    for (int s=1;s<=steps;s++)
                        Stand(Vector3.Lerp(route[i-1],route[i],(float)s/steps),person.name);
                }
                if (string.IsNullOrEmpty(person.credential)) continue;
                Assert.AreEqual(0,game.alphaChart.Floor(route[0]),person.name);
                int end=route.Length-1;
                Assert.Greater(end,0);
                Stand(route[0]+(route[0]-route[1]).normalized*1.1f,person.name);
                Stand(route[end]+(route[end]-route[end-1]).normalized*1.1f,person.name);
            }
            foreach (var exit in job.exits) Stand(exit.at,exit.name);
            foreach (var camera in job.cameras)
                Assert.IsTrue(Robbery.AlphaCameraSees(camera,camera.aim),camera.name);
        }

        [Test]
        public void BothPanelsAreReachableAndTheSuiteNeedsCardThenKey()
        {
            var job=game.LiveJob;
            var level=game.Visiting;
            foreach (var panel in job.panels)
            {
                var stance=panel.at-Vector3.up*1.25f+(panel.at.y<2?Vector3.right:Vector3.forward);
                game.PlaceVisitor(stance,0);
                Physics.SyncTransforms();
                var eye=game.transform.position;
                Assert.IsTrue(game.AlphaPanel(new Ray(eye,panel.at-eye),false),panel.name);
            }
            Assert.IsFalse(game.AlphaBypassed);
            foreach (var label in new[]{"Penthouse door","Salon door","Dressing door"})
            {
                var entrance=System.Array.Find(level.actions,a=>a.label==label);
                Assert.NotNull(entrance,label);
                Assert.AreEqual(ItemDefinition.StaffCard,game.AlphaContents(entrance).Gate.requires,label);
                Assert.IsFalse(entrance.Open,label);
            }
            var safe=System.Array.Find(level.actions,a=>a.label=="Penthouse safe");
            var marker=System.Array.Find(job.landmarks,p=>p.name=="Suite safe");
            var aim=Quaternion.LookRotation(safe.at-marker.at-Vector3.up*1.62f).eulerAngles;
            game.PlaceVisitor(marker.at,aim.y,aim.x);
            Physics.SyncTransforms();
            Assert.AreSame(safe,level.Focus(marker.at,game.transform));
            var contents=game.AlphaContents(safe);
            Assert.AreEqual("Royale",contents.Item.definitionId);
            Assert.IsTrue(contents.Gate.alarm);
            void Transfer(string id)
            {
                var staff=game.alphaPeople.Find(person=>person.Spec.credential==id);
                var grid=staff.Inventory.Grid;
                Assert.IsTrue(grid.QuickTransfer(grid.SmallestStack(id),game.AlphaBag));
            }
            Transfer(ItemDefinition.StaffCard);
            game.TickAlphaLoot(safe,true);
            Assert.IsFalse(safe.Open,"A card alone cannot open the suite safe");
            Transfer(ItemDefinition.StaffKey);
            game.TickAlphaLoot(safe,true);
            Assert.IsTrue(safe.Open);
            Assert.IsTrue(game.AlphaAlerted,"The safe should trip active security");
            var watch=contents.Item;
            OpenAlphaStorage(game,safe);
            CloseAlphaStorage(game,safe);
            Assert.False(safe.Open);
            Assert.AreSame(watch,contents.Item);
            game.TickAlphaLoot(safe,true);
            Assert.True(TransferAlphaStorage(game,safe));
            Assert.True(game.HoldingAlphaToken(watch));
            Assert.IsNull(contents.Item);
        }
    }
}
#endif
