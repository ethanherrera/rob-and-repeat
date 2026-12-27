#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed partial class DestinationTests : AlphaVisitTests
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

        static readonly Vector3 TestFloor=new(185,0,170);

        // Isolate the observer from patrols, while retaining the destination's
        // real actors, stock, store, dispatch and police controller.
        static Robbery.AlphaActor Observer(Robbery game,bool guard)
        {
            var actor=game.alphaPeople.Find(a=>a.Spec.guard==guard);
            game.PlaceVisitor(TestFloor,0);
            actor.Pivot.SetPositionAndRotation(TestFloor+Vector3.forward*2,Quaternion.identity);
            Physics.SyncTransforms();
            Assert.True(game.AlphaWitnessed(TestFloor));
            return actor;
        }

        [UnityTest]
        public IEnumerator WindowsBreakAtTheHitAndKeepTheirFramesOnEveryMap()
        {
            foreach(var map in AlphaLevel.Maps)
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                GameSession.Selected=map.job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                var host=game.GetComponent<Store>();
                Physics.SyncTransforms();
                int windows=0,passages=0;
                bool hitFrame=false;
                var panes=System.Array.FindAll(game.AlphaRoot.GetComponentsInChildren<MeshRenderer>(),
                    surface=>surface.name==GlassPane.WindowName);
                foreach(var pane in panes)
                {
                    var b=pane.bounds;
                    var normal=b.size.x<b.size.z ? Vector3.right : Vector3.forward;
                    var ray=new Ray(b.center-normal*.32f,normal);
                    bool found=false;
                    foreach(var hit in Physics.RaycastAll(ray,.64f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                    {
                        int index=0;
                        while(GlassPane.Next(hit,ref index,out var panel))
                        {
                            if (panel.Surface!=pane) continue;
                            found=true;
                            if (hit.collider.isTrigger) continue;
                            passages++;
                            // The solid strip just above or below a glazed opening
                            // should stop the same shot that crosses its middle.
                            if (hitFrame) continue;
                            foreach (int side in new[]{-1,1})
                            {
                                var frame=new Ray(ray.origin+Vector3.up*(side*(b.extents.y+.055f)),normal);
                                if (!hit.collider.Raycast(frame,out var edge,.64f) || GlassPane.Passes(edge,out _)) continue;
                                host.FirstSurface(frame,StrikeKind.Bullet,out bool stopped,out _,out var impact);
                                Assert.True(stopped && impact.distance<=edge.distance+.001f,map.id+" frame");
                                hitFrame=true;
                                break;
                            }
                        }
                    }
                    Assert.True(found,"No aperture "+map.id+" "+pane.transform.parent.name+" "+b);
                    if (!pane.enabled) continue; // a previous shot went through both layers
                    var stop=host.FirstSurface(ray,StrikeKind.Bullet,out _,out _,out _);
                    if (stop<.5f) continue;
                    if (windows==0)
                    {
                        host.Strike(ray,StrikeKind.Bullet,out _);
                        Assert.Greater(host.FirstSurface(ray,StrikeKind.Bullet,out _,out _,out _),.48f,map.id);
                    }
                    else host.ShatterAlong(ray,.5f);
                    Assert.False(pane.enabled,map.id+" fired "+b);
                    Assert.True(pane.transform.parent.gameObject.activeInHierarchy);
                    windows++;
                }
                Debug.Log("GLAZING "+map.id+" windows "+panes.Length+" shots "+windows);
                Assert.Greater(windows,0,map.id);
                Assert.Greater(passages,0,map.id);
                Assert.True(hitFrame,map.id+" solid frame");
            }
        }

        [UnityTest]
        public IEnumerator RealExhibitsUseRoyaleGlassAndReportOnlyLiveContacts()
        {
            foreach(bool bypass in new[]{false,true})
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                GameSession.Selected=GameSession.Job.Museum;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                var host=game.GetComponent<Store>();
                if(bypass)
                {
                    Assert.True(game.AlphaBag.Receive(ItemInstance.Create(ItemDefinition.Cutters)));
                    var panel=game.LiveJob.panels[0].at;
                    var eye=new Vector3(-25.35f,1.65f,12);
                    Assert.True(game.AlphaPanel(new Ray(eye,panel-eye),true));
                    Assert.True(game.AlphaBypassed);
                }
                int count=0;
                foreach(var a in game.Visiting.actions)
                {
                    if (game.AlphaContents(a)?.Gate is not AlphaJob.Cache {glass:true}) continue;
                    var stock=game.AlphaContents(a);
                    var item=stock.Item;
                    var center=a.parts[0].Solid.bounds.center;
                    game.PlaceVisitor(new Vector3(center.x,.03f,center.z-.91f),0);
                    game.transform.LookAt(center);
                    Physics.SyncTransforms();
                    var ray=new Ray(game.transform.position,game.transform.forward);
                    Assert.True(stock.Model && a.Cover.enabled,a.label);
                    game.TickAlphaLoot(a,true);
                    Assert.False(a.Open);
                    if (count==0) AlphaLevelTests.Capture(game.GetComponent<Camera>(),"intact",warm:true);
                    if (count%3==0) game.TickAlphaLoot(a,false,true);
                    else host.Strike(ray,count%3==1 ? StrikeKind.Bullet : StrikeKind.Swing,out _);
                    Assert.True(a.Open && !a.parts[0].Solid.enabled && !a.Cover.gameObject.activeSelf,a.parts[0].node);
                    if (count==0) AlphaLevelTests.Capture(game.GetComponent<Camera>(),"shattered");
                    Assert.AreEqual(bypass ? Crime.None : Crime.Robbery,host.Dispatch.Heat);
                    game.TickAlphaLoot(a,true);
                    CloseAlphaStorage(game,a);
                    Assert.True(a.Open);
                    Assert.AreSame(item,stock.Item);
                    count++;
                }
                Assert.AreEqual(7,count);
            }
        }

        [UnityTest]
        public IEnumerator ObservedAccessStartsTheCallBeforeTransferOnEveryMap()
        {
            foreach(var map in AlphaLevel.Maps)
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                GameSession.Selected=map.job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                var host=game.GetComponent<Store>();
                var actor=Observer(game,false);
                var item=System.Array.Find(game.Visiting.actions,a=>game.AlphaContents(a)?.Item?.IsCash==true);
                item.Reset(true);
                game.TickAlphaLoot(item,true);
                OpenAlphaStorage(game,item);
                Assert.True(actor.Rig.Call.Pending,map.id+" opening");
                var stock=game.AlphaContents(item);
                Assert.True(stock.Container.IllegalSearch);
                Assert.False(stock.Container.IllegalTake);
                Assert.True(TransferAlphaStorage(game,item));
                Assert.True(stock.WarnOnSearch,map.id+" private even when empty");
                Assert.AreEqual(Crime.None,host.Dispatch.Heat,map.id+" immediate");
                Assert.True(actor.Rig.Dialing,map.id);
                host.AdvanceVenue(1f);
                Assert.Greater(actor.Rig.Call.RingProgress,0);
                var phone=actor.Pivot.Find("Witness phone").GetComponent<Renderer>();
                Assert.True(phone.gameObject.activeSelf);
                Assert.AreSame(actor.Rig.Head.GetComponent<Renderer>().sharedMaterial,phone.sharedMaterial);
                Assert.AreEqual("Universal Render Pipeline/Lit",phone.sharedMaterial.shader.name);
                game.AlphaThreaten(actor);
                Assert.False(phone.gameObject.activeSelf);
                Assert.False(actor.Rig.Dialing);
                Assert.Zero(actor.Rig.Call.RingProgress);
                actor.Rig.Health.Hit(StrikeKind.Bash,true,false);
                for (int i=0;i<150;i++) host.AdvanceVenue(.05f);
                Assert.AreEqual(Crime.None,host.Dispatch.Heat,map.id+" interrupted");
                Assert.False(host.ExitBlocked);

                var next=game.alphaPeople.Find(a=>a!=actor && !a.Spec.guard);
                next.Pivot.SetPositionAndRotation(TestFloor+Vector3.forward*3,Quaternion.identity);
                Physics.SyncTransforms();
                game.AlphaReport(TestFloor);
                Assert.True(next.Rig.Dialing);
                host.AdvanceVenue(next.Rig.Call.Duration-.05f);
                Assert.AreEqual(Crime.None,host.Dispatch.Heat,map.id+" early");
                host.AdvanceVenue(.06f);
                Assert.AreEqual(Crime.Robbery,host.Dispatch.Heat,map.id);
                Assert.False(next.Rig.Dialing);
                Assert.True(host.ExitBlocked);
            }
        }

        [UnityTest]
        public IEnumerator ADeadCallerCannotFinishOrPassAReportToAnUnawareGuard()
        {
            foreach (var map in AlphaLevel.Maps)
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                GameSession.Selected=map.job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                var host=game.GetComponent<Store>();
                var guard=Observer(game,true);
                game.AlphaReport(TestFloor);
                host.AdvanceVenue(1);
                Assert.True(guard.Rig.Dialing,map.id);
                guard.Rig.Health.Apply(StrikeKind.Bullet,false,HitZone.Head);
                host.AdvanceVenue(.05f);
                Assert.False(host.GuardCalling,map.id+" another guard inherited an unseen offense");
                Assert.False(guard.Rig.Call.Calling,map.id);

                var civilian=Observer(game,false);
                game.AlphaReport(TestFloor);
                host.AdvanceVenue(civilian.Rig.Call.Duration-.05f);
                Assert.True(civilian.Rig.Dialing,map.id);
                civilian.Rig.Health.Apply(StrikeKind.Bullet,false,HitZone.Head);
                Assert.False(civilian.Rig.Call.Calling,map.id);
                Assert.False(civilian.Pivot.Find("Witness phone").gameObject.activeSelf,map.id);
                for(int i=0;i<120;i++) host.AdvanceVenue(.05f);
                Assert.AreEqual(Crime.None,host.Dispatch.Heat,map.id);
                Assert.False(host.ExitBlocked,map.id);
            }
        }

        [UnityTest]
        public IEnumerator GuardRadioHasARealCallerAndCanBeInterrupted()
        {
            GameSession.Reattach(GameSaveData.NewCareer());
            GameSession.Selected=GameSession.Job.Hotel;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Arrive();
            var host=game.GetComponent<Store>();
            var guard=Observer(game,true);
            var peer=game.alphaPeople.Find(a=>a.Spec.guard && a!=guard);
            game.AlphaReport(TestFloor);
            host.WitnessOffense(peer.Rig,Crime.Robbery,TestFloor);
            Assert.AreEqual(Crime.None,host.Dispatch.Heat);
            Assert.True(host.GuardCalling && guard.Rig.Dialing);
            host.AdvanceVenue(1);
            Assert.Greater(host.GuardCall.Progress,0);
            guard.Rig.Health.Hit(StrikeKind.Bash,true,false);
            host.AdvanceVenue(.05f);
            Assert.True(host.GuardCalling && peer.Rig.Dialing);
            Assert.Less(host.GuardCall.RingProgress,.1f);
            foreach (var actor in game.alphaPeople)
                if(actor.Spec.guard) actor.Rig.Health.Hit(StrikeKind.Bash,true,false);
            host.AdvanceVenue(5);
            Assert.False(host.GuardCalling);
            Assert.AreEqual(Crime.None,host.Dispatch.Heat);
        }

        [UnityTest]
        public IEnumerator SolidFurnishingsLowerCrouchAndIllegalPromptsAreRed()
        {
            foreach(var map in AlphaLevel.Maps)
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                GameSession.Selected=map.job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                var point=map.job switch
                {
                    GameSession.Job.Hotel=>new Vector3(-9.7f,.03f,3.09f),
                    GameSession.Job.Airport=>new Vector3(11,.03f,4.91f),
                    GameSession.Job.Train=>new Vector3(4.82f,.04f,-.27f),
                    GameSession.Job.Museum=>new Vector3(-22.82f,.03f,15.02f),
                    _=>new Vector3(-31,.03f,-5.02f)
                };
                Assert.Less(CoverSurface.CrouchHeight(game.gameObject.scene,point,1.2f,1.2f),1.2f,map.id);
                var danger=typeof(Robbery).GetField("alphaDanger",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                foreach(var action in game.Visiting.actions)
                {
                    var stock=game.AlphaContents(action);
                    if (stock?.Container==null) continue;
                    action.Reset(false);
                    game.TickAlphaLoot(action,false);
                    Assert.True((bool)danger.GetValue(game),map.id+" closed "+action.label);
                    action.Reset(true);
                    game.TickAlphaLoot(action,false);
                    Assert.True((bool)danger.GetValue(game),map.id+" open "+action.label);
                }
            }
        }

        [UnityTest]
        public IEnumerator CrouchingByTheAirportCounterConcealsOnlyTheCoveredAngle()
        {
            GameSession.Reattach(GameSaveData.NewCareer());
            GameSession.Selected=GameSession.Job.Airport;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Arrive();
            var guard=game.alphaPeople.Find(a=>a.Spec.guard);
            var body=game.GetComponentInParent<CharacterController>();
            var feet=new Vector3(11,.03f,4.91f);
            game.PlaceVisitor(feet,0);
            guard.Pivot.SetPositionAndRotation(feet+Vector3.forward*3.6f,Quaternion.identity);
            Physics.SyncTransforms();
            bool Seen() => guard.Sees(feet+Vector3.up*(body.height*.72f),body);
            Assert.True(Seen(),"standing");
            typeof(Robbery).GetMethod("SetCrouch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .Invoke(game,new object[]{true});
            Physics.SyncTransforms();
            Assert.Less(body.height,1.2f);
            Assert.False(Seen(),"counter");
            guard.Pivot.SetPositionAndRotation(feet+Vector3.right*2,Quaternion.Euler(0,90,0));
            Physics.SyncTransforms();
            Assert.True(Seen(),"exposed flank");
        }

        [UnityTest]
        public IEnumerator NearbyGunfireInterruptsDialingWithoutReportingThroughWalls()
        {
            GameSession.Reattach(GameSaveData.NewCareer());
            GameSession.Selected=GameSession.Job.Train;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Arrive();
            var host=game.GetComponent<Store>();
            var caller=Observer(game,false);
            game.AlphaReport(TestFloor);
            host.AdvanceVenue(1);
            Assert.True(caller.Rig.Dialing);
            caller.Pivot.rotation=Quaternion.Euler(0,180,0);
            Physics.SyncTransforms();
            Assert.False(game.AlphaWitnessed(TestFloor));
            game.AlphaStrike(new Ray(game.transform.position,Vector3.up),StrikeKind.Bullet);
            Assert.True(caller.Rig.Call.Pending);
            Assert.False(caller.Rig.Dialing);
            Assert.AreEqual(Crime.Assault,caller.Rig.Call.Known);
            Assert.AreEqual(Crime.None,host.Dispatch.Heat);
            Assert.False(host.GuardCalling,"No guard could hear the shot");
            caller.Rig.Health.Hit(StrikeKind.Bash,true,false);
            host.AdvanceVenue(7);
            Assert.AreEqual(Crime.None,host.Dispatch.Heat);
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
        public IEnumerator ReservePoliceStayOffTheMapUntilDispatched()
        {
            var failures=new System.Collections.Generic.List<string>();
            for (int i=-1;i<AlphaLevel.Maps.Length;i++)
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                var job=i<0 ? GameSession.Job.MissionBend : AlphaLevel.Maps[i].job;
                GameSession.Selected=job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Arrive();
                var host=game.GetComponent<Store>();
                if (host.Venue)
                {
                    Assert.True(game.alphaPeople.Exists(a=>a.Spec.guard && a.Pivot.gameObject.activeInHierarchy),job+" guard");
                    for (int step=0;step<100;step++) host.AdvanceVenue(.05f);
                }
                Assert.AreEqual(Crime.None,host.Dispatch.Heat,job.ToString());
                if (job==GameSession.Job.Airport)
                {
                    game.PlaceVisitor(new Vector3(0,.13f,2.75f),180,12);
                    AlphaLevelTests.Capture(game.GetComponent<Camera>(),"airport-curb",warm:true);
                }
                Physics.SyncTransforms();
                int active=0,solid=0;
                foreach(var cop in host.patrol)
                {
                    if (cop.Pivot.gameObject.activeInHierarchy) active++;
                    if (cop.Body.bounds.size.sqrMagnitude>0) solid++;
                }
                // Unassigned officers used to stand at the origin, with live
                // colliders and hittable meshes despite every Ready flag being false.
                var first=host.patrol[0];
                var aim=new Ray(first.Head.position+first.Pivot.forward*.55f,-first.Pivot.forward);
                float distance=1;
                bool target=host.NearestOfficer(aim,ref distance,out _)!=null;
                string report=$"{job} before dispatch: {active} active, {solid} physical, target={target}";
                Debug.Log(report);
                if (active!=0 || solid!=0 || target) failures.Add(report);
            }
            CollectionAssert.IsEmpty(failures,string.Join("\n",failures));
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
                int deployed=0;
                foreach (var cop in host.patrol)
                {
                    Assert.AreEqual(cop.Ready,cop.Pivot.gameObject.activeInHierarchy,map.id+" reserve");
                    if (!cop.Ready) continue;
                    Assert.Greater(cop.Body.bounds.size.sqrMagnitude,0,map.id);
                    deployed++;
                }
                Assert.That(deployed,Is.InRange(1,MissionBend.Strength(Crime.Robbery)),map.id+" "+game.LiveJob.Arrival.name+" "+game.transform.position);
                var witness=Observer(game,false);
                game.AlphaReport(TestFloor,witness:witness,crime:Crime.Assault);
                Assert.AreEqual(Crime.Robbery,host.Dispatch.Heat);
                for(int i=0;i<130 && host.Dispatch.Heat!=Crime.Assault;i++) host.AdvanceVenue(.05f);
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
