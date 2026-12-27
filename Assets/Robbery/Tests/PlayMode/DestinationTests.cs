#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class DestinationTests : AlphaVisitTests
    {
        GameSession.Job before;
        GameSaveData prior;
        string path;

        [SetUp]
        public void Isolate()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Regression product only");
            prior=GameSession.Current;
            before=GameSession.Selected;
            path=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            if (path==null) yield break;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            GameSession.Selected=before;
            GameSession.Reattach(prior);
            Directory.Delete(path,true);
        }

        static Robbery Arrive()
        {
            // Batch tests have no presentation frames. Complete only the loading
            // curtain that normally releases after the two camera renders.
            var game=Object.FindAnyObjectByType<Robbery>();
            var travel=typeof(Robbery).GetField("travel",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            ((JobTravel)travel.GetValue(game)).Release();
            return game;
        }

        [UnityTest]
        public IEnumerator GarageLoadoutLootSettlementAndSlotRoundTrip()
        {
            var saves=new SaveManager(path);
            var career=GameSaveData.NewCareer();
            Assert.True(saves.TrySave(career));
            for (int i=0;i<AlphaLevel.Maps.Length;i++)
            {
                career=saves.Load(null);
                int raids=career.progress.raids;
                string id=career.careerId;
                var map=AlphaLevel.Maps[i];
                GameSession.Reattach(career);
                GameSession.Selected=map.job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                Assert.AreEqual(map.id,game.LiveJob.id);
                Assert.NotNull(RaidFacts.Active,map.id);
                Assert.AreEqual(career.inventory.pack.Count,game.AlphaBag.Count);
                Assert.AreNotSame(game.AlphaBag,career.inventory.pack);
                var action=System.Array.Find(game.Visiting.actions,a=>game.AlphaContents(a)?.Item?.IsCash==true);
                Assert.NotNull(action);
                var cash=game.AlphaContents(action).Item;
                // Keep the quiet settlement fixture independent of the randomized arrival.
                foreach (var actor in game.alphaPeople)
                {
                    var away=actor.Pivot.position-game.transform.position;
                    away.y=0;
                    if (away.sqrMagnitude>.001f) actor.Pivot.rotation=Quaternion.LookRotation(-away);
                }
                action.Reset(true);
                game.TickAlphaLoot(action,true);
                OpenAlphaStorage(game,action);
                Assert.True(TransferAlphaStorage(game,action));
                Assert.True(InPack(game,cash));
                Assert.AreEqual(raids,career.progress.raids);
                Assert.False(game.GetComponent<Store>().ExitBlocked,map.id);
                TakeCredential(game,ItemDefinition.StaffCard);
                game.EndJob(JobOutcome.Escaped);
                game.EndJob(JobOutcome.Escaped);
                Assert.Less(career.inventory.pack.SmallestStack(ItemDefinition.StaffCard),0);
                Assert.AreEqual(raids+1,career.progress.raids);
                Assert.GreaterOrEqual(RaidFacts.Active.cash,cash.Cash);
                Assert.True(SaveValidator.Valid(career),map.id);
                Assert.AreEqual(raids,saves.Load(null).progress.raids);
                Assert.True(saves.TrySave(career));
                var copy=saves.Load(null);
                Assert.AreEqual(id,copy.careerId);
                var history=copy.progress.statistics.robberies;
                Assert.AreEqual(map.id,history[history.Count-1].destination);
                Assert.AreEqual(raids+1,copy.progress.raids);
                Assert.AreEqual(career.inventory.pack.Value,copy.inventory.pack.Value);
                yield return SceneManager.LoadSceneAsync("Garage");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TrainRoofAndPlatformContainSprintingJumps()
        {
            GameSession.Reattach(GameSaveData.NewCareer());
            GameSession.Selected=GameSession.Job.Train;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Arrive();
            void Jump(Vector3 feet,Vector3 direction,float edge) => TryJump(game,feet,direction,edge);
            Jump(new Vector3(2,3.04f,0),Vector3.forward,.59f);
            Jump(new Vector3(2,3.04f,0),Vector3.back,.59f);
            Jump(new Vector3(-22,3.04f,0),Vector3.left,23.45f);
            Jump(new Vector3(54,3.04f,0),Vector3.right,55.38f);
            Jump(new Vector3(3,.04f,-4),Vector3.back,6.27f);
            Jump(new Vector3(-22,.04f,-4),Vector3.left,24);
            Jump(new Vector3(54,.04f,-4),Vector3.right,56);
            Jump(new Vector3(-2.243f,-.294f,-8.6f),Vector3.back,9.29f);
        }

        [UnityTest]
        public IEnumerator DocksAndOuterWallsContainSprintingJumps()
        {
            foreach (var map in AlphaLevel.Maps)
            {
                if(map.job==GameSession.Job.Train) continue;
                GameSession.Reattach(GameSaveData.NewCareer());
                GameSession.Selected=map.job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                switch (map.job)
                {
                    case GameSession.Job.Hotel: TryJump(game,new Vector3(-14.4f,-.11f,3),Vector3.left,15.7f); break;
                    case GameSession.Job.Museum: TryJump(game,new Vector3(.5f,.03f,-17.7f),Vector3.back,18.97f); break;
                    case GameSession.Job.Airport: TryJump(game,new Vector3(-35.85f,-.09f,24.69f),Vector3.left,36.43f); break;
                    case GameSession.Job.Ship: TryJump(game,new Vector3(-23.3f,-1.96f,-24.6f),Vector3.back,27f); break;
                }
            }
        }

        static void TryJump(Robbery game,Vector3 feet,Vector3 direction,float edge)
        {
            var body=game.GetComponentInParent<CharacterController>();
            game.PlaceVisitor(feet,0);
            var motion=new PlayerMotion();
            const float dt=1f/60f;
            for (int i=-10;i<78;i++)
            {
                motion.Move(body,i<0 ? Vector3.zero : direction*8,i==0,dt,game,false,true);
                var at=body.transform.position;
                Assert.Less(Vector3.Dot(at,direction),edge,feet.ToString());
                Assert.Greater(at.y,feet.y-.3f,"lost floor "+feet);
            }
            Assert.True(body.isGrounded);
        }

        [UnityTest]
        public IEnumerator RespondersUseRegularCombatAndRecordTheRightLocation()
        {
            var career=GameSaveData.NewCareer();
            GameSession.Reattach(career);
            GameSession.Selected=GameSession.Job.Hotel;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Arrive();
            var host=game.GetComponent<Store>();
            game.AlphaReport(game.transform.position,alarm:true);
            for(int i=0;i<100;i++) host.AdvanceVenue(.05f);
            var cop=System.Array.Find(host.patrol,c=>c.Ready);
            Assert.NotNull(cop);
            Physics.SyncTransforms();
            var center=cop.Head.position;
            var ray=new Ray(center+cop.Pivot.forward*.55f,-cop.Pivot.forward);
            Assert.True(host.Strike(ray,StrikeKind.Bullet,out _));
            Assert.True(cop.Health.Dead);
            Assert.True(cop.Inventory.Body);
            game.EndJob(JobOutcome.Died);
            Assert.AreEqual(1,career.Health);
            Assert.AreEqual(1,career.progress.recent.Count);
            Assert.AreEqual(GameSession.JobName,career.progress.recent[0].location);
            Assert.True(SaveValidator.Valid(career));
            var slots=new SaveManager(path);
            Assert.True(slots.TrySave(career));
            Assert.AreEqual("Officer",slots.Load(null).progress.recent[0].actor);
        }

        [UnityTest]
        public IEnumerator AlarmMobilizesRealPatrolAndBlocksExit()
        {
            foreach (var map in AlphaLevel.Maps)
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                GameSession.Selected=map.job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                var host=game.GetComponent<Store>();
                Assert.True(host.Venue);
                game.AlphaReport(game.transform.position,alarm:true);
                Assert.AreEqual(Crime.Robbery,host.Dispatch.Heat);
                Assert.True(host.ExitBlocked);
                game.EndJob(JobOutcome.Escaped);
                Assert.False(RaidFacts.Active.settled);
                for (int i=0;i<130;i++) host.AdvanceVenue(.05f);
                Assert.True(System.Array.Exists(host.patrol,cop=>cop.Ready),map.id+" no patrol");
                game.AlphaReport(game.transform.position,confirmed:true,crime:Crime.Assault);
                Assert.AreEqual(Crime.Assault,host.Dispatch.Heat);
                for(int i=0;i<24;i++) host.AdvanceVenue(.05f);
                // Break contact beyond the connected grid and let the ordinary
                // district search, retirement, and cooling timers run to completion.
                game.PlaceVisitor(new Vector3(150,0,140),0);
                for(int i=0;i<900 && host.ExitBlocked;i++) host.AdvanceVenue(.05f);
                Assert.False(host.ExitBlocked,map.id+" cooldown");
                game.EndJob(JobOutcome.Busted);
                Assert.True(RaidFacts.Active.settled);
                Assert.True(SaveValidator.Valid(GameSession.Current),map.id);
            }
        }
    }
}
#endif
