#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaJobTests : AlphaVisitTests
    {
        const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
        readonly MethodInfo Handle=typeof(Robbery).GetMethod("HandleInput",Hidden);
        Robbery game;
        Keyboard keyboard;
        Mouse mouse;
        float previousStep;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        FieldInfo Field(string name) => typeof(Robbery).GetField(name,Hidden);
        object Read(string name) => Field(name).GetValue(game);
        void Mode(string name) => Assert.AreEqual(name,Read("mode").ToString(),game.LiveJob?.id);

        [UnitySetUp]
        public IEnumerator FromTitle()
        {
            if(Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            background=InputSystem.settings.backgroundBehavior;
            editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            previousStep=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/60;
            yield return null;
            Field("hasFocus").SetValue(game,true);
        }

        [TearDown]
        public void Release()
        {
            if(keyboard==null) return;
            if(game && game.Visiting!=null) game.LeaveAlphaLevel();
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior=background;
            InputSystem.settings.editorInputBehaviorInPlayMode=editor;
            Time.captureDeltaTime=previousStep;
        }

        void Tick(Key key=Key.None)
        {
            InputSystem.QueueStateEvent(keyboard,key==Key.None?default(KeyboardState):new KeyboardState(key));
            InputSystem.QueueStateEvent(mouse,new MouseState());
            InputSystem.Update();
            Pad.Poll(keyboard,mouse,false);
            Handle.Invoke(game,new object[]{keyboard,mouse});
        }

        void Press(Key key) { Tick(key); Tick(); }

        [Test]
        public void EquippedWeaponsUseTheRegularCameraOnEveryMap()
        {
            var camera=game.GetComponent<Camera>();
            float titleClip=camera.nearClipPlane;
            var clips=new float[AlphaLevel.Maps.Length];
            for (int i=0;i<clips.Length;i++)
            {
                game.EnterAlphaJob(i,1234);
                var weapon=game.GetComponentInChildren<WeaponView>();
                Assert.True(weapon);
                foreach (var slot in new[]{WeaponType.Pistol,WeaponType.Knife})
                {
                    Press(slot==WeaponType.Pistol ? Key.Digit2 : Key.Digit1);
                    for (int frame=0;frame<36;frame++) weapon.AdvancePose(1f/60);
                    Assert.AreEqual(slot,weapon.ThreatWeapon,game.LiveJob.id);
                    Assert.True(weapon.transform.Find("Wrist pivot").gameObject.activeInHierarchy);
                    AlphaLevelTests.Capture(camera,game.LiveJob.id+"-"+slot,warm:true);
                }
                clips[i]=camera.nearClipPlane;
                game.LeaveAlphaLevel();
                Assert.AreEqual(titleClip,camera.nearClipPlane);
            }
            Assert.That(clips,Is.All.EqualTo(.03f));
        }

        void AimAt(AlphaLevel.Mechanism action)
        {
            var body=game.GetComponentInParent<CharacterController>();
            body.enabled=false;
            var eye=new GameObject("Handle probe").transform;
            try
            {
                Assert.True(AlphaLevelTests.Reachable(game.Visiting,action,eye,body),action.label);
                action.Reset(false);
                game.PlaceVisitor(eye.position-Vector3.up*1.62f,eye.eulerAngles.y,Mathf.DeltaAngle(0,eye.eulerAngles.x));
                Physics.SyncTransforms();
            }
            finally { Object.Destroy(eye.gameObject); }
        }

        [UnityTest]
        public IEnumerator OnlyTheOppositeEndIsShownAndAcceptsExitInBothDirections()
        {
            for (int i=0;i<AlphaLevel.Maps.Length;i++)
            for (int side=0;side<2;side++)
            {
                game.EnterAlphaJob(i,1234+side);
                var job=game.LiveJob;
                var entry=job.exits[side];
                var exit=job.exits[1-side];
                var chart=game.alphaChart;
                Assert.AreEqual(job.landmarks.Length+1,chart.places.Length,job.id);
                Assert.AreSame(exit,chart.places[chart.exitStart]);
                CollectionAssert.DoesNotContain(chart.places,entry);
                var feet=game.GetComponentInParent<CharacterController>().transform.position;
                Assert.Less(Vector3.Distance(feet,entry.at),Vector3.Distance(feet,exit.at),job.id);
                Assert.True(Physics.Raycast(feet+Vector3.up*.12f,Vector3.down,.25f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),entry.name);
                Tick();
                foreach (var p in new[]{entry,exit})
                {
                    game.PlaceVisitor(p.at,p.outward==Vector3.zero ? 0 : Quaternion.LookRotation(p.outward).eulerAngles.y);
                    Physics.SyncTransforms();
                    Tick();
                    Assert.AreEqual(p==exit,(string)Read("alphaHintText")=="Extract at "+p.name,p.name);
                    Tick(Key.E);
                    typeof(Robbery).GetMethod("AdvanceAlphaJob",Hidden).Invoke(game,new object[]{.016f});
                    Tick();
                    Mode(p==entry ? "Playing" : "Results");
                }
                Assert.AreEqual(JobOutcome.Escaped,Read("outcome"));
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        // Exercise the live input order. The empty walkthrough does not have exits.
        [TestCase("Main entrance",0)]
        [TestCase("Service entrance",1)]
        public void WalkIntoHotelThenReturnToCurb(string label,int end)
        {
            game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="hotel"),1234);
            var door=System.Array.Find(game.Visiting.actions,a=>a.label==label);
            var exit=game.LiveJob.exits[end];
            var body=game.GetComponentInParent<CharacterController>();
            var advance=typeof(Robbery).GetMethod("AdvanceAlphaJob",Hidden);
            void Step(Key key=Key.None)
            {
                Tick(key);
                advance.Invoke(game,new object[]{Time.deltaTime});
            }
            void Walk(Key key,System.Func<bool> reached)
            {
                for(int i=0;i<300 && !reached();i++) Step(key);
                Assert.True(reached(),label+" stopped at "+body.transform.position);
            }

            Step();
            if(end==1) Walk(Key.D,()=>body.transform.position.x>=door.at.x);
            // At the near edge of the curb the door is still out of reach.
            Walk(Key.W,()=>body.transform.position.z>=exit.at.z-1f);
            Step(Key.E);
            Mode("Playing");
            Assert.False(door.Open);
            Walk(Key.W,()=>body.transform.position.z>=exit.at.z);
            Step();
            Assert.AreSame(door,game.Visiting.Focus(body.transform.position,game.transform));
            Assert.AreEqual(door.Prompt,Read("alphaHintText"),label);
            Step(Key.E);
            Mode("Playing");
            Assert.True(door.Open,label);
            for(int i=0;i<40;i++) Step();
            AlphaLevelTests.Capture(game.GetComponent<Camera>(),"entry-hotel-"+end,warm:true);
            Walk(Key.W,()=>body.transform.position.z>1.2f);
            Mode("Playing");

            // Turn in place and go back through the same doorway to the street.
            game.PlaceVisitor(body.transform.position,180);
            Walk(Key.W,()=>body.transform.position.z<=exit.at.z);
            Step();
            if (end==0)
            {
                Assert.AreSame(game.LiveJob.Arrival,exit);
                Step(Key.E);
                Mode("Playing");
                Step();
                exit=game.LiveJob.Extraction;
                // Walk past the canopy post and palms on the street side.
                Walk(Key.W,()=>body.transform.position.z<=-4.4f);
                Walk(Key.A,()=>body.transform.position.x>=exit.at.x-.2f);
                Walk(Key.S,()=>body.transform.position.z>=exit.at.z-.2f);
                Step();
            }
            Assert.AreEqual("Extract at "+exit.name,Read("alphaHintText"));
            Step(Key.E);
            Mode("Results");
            Assert.AreEqual(JobOutcome.Escaped,Read("outcome"));
        }

        [Test]
        public void HotelExitStillWarnsForGearDroppedByThePlayer()
        {
            game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="hotel"),1234);
            var bag=game.AlphaBag;
            int index=bag.SmallestStack(ItemDefinition.Lockpick);
            var tool=bag.ItemAt(index);
            Tick();
            Assert.True((bool)typeof(Robbery).GetMethod("Drop",Hidden).Invoke(game,new object[]{tool}));
            bag.Discard(index);
            game.PlaceVisitor(game.LiveJob.Extraction.at,180);
            Physics.SyncTransforms();
            Tick(Key.E);
            typeof(Robbery).GetMethod("AdvanceAlphaJob",Hidden).Invoke(game,new object[]{.016f});
            Mode("ConfirmExit");
            var drops=(DroppedItem[])Read("exitDrops");
            Assert.AreEqual(1,drops.Length);
            Assert.AreSame(tool,drops[0].Content);
            Press(Key.Escape);
            Mode("Playing");
        }

        [UnityTest]
        public IEnumerator EachPickerRowCanLootUseTheMapAndLeaveAtTheAssignedExit()
        {
            var current=typeof(GameSession).GetField("current",BindingFlags.NonPublic|BindingFlags.Static);
            var before=current.GetValue(null);
            var choices=(System.Array)Read("titleChoices");
            int entry=0;
            while(entry<choices.Length && choices.GetValue(entry).ToString()!="AlphaLevels") entry++;
            Assert.Less(entry,choices.Length);
            for(int i=0;i<entry;i++) Press(Key.DownArrow);
            Press(Key.Enter);
            foreach(var map in AlphaLevel.Maps)
            {
                for(int end=0;end<2;end++)
                {
                    Assert.True((bool)Read("alphaPicker"),map.id);
                    Press(Key.Enter);
                    var job=game.LiveJob;
                    Assert.AreEqual(map.id,job.id);
                    Assert.IsNull(Read("store"));
                    Assert.IsNull(Read("district"));
                    Assert.AreSame(before,current.GetValue(null));
                    Assert.IsNull(RaidFacts.Active);
                    Assert.Zero(game.AlphaBag.LootValue);
                    Assert.AreEqual(0,game.AlphaRoot.GetComponentsInChildren<MissionBend>().Length);
                    Assert.AreEqual(0,game.AlphaRoot.GetComponentsInChildren<Store>().Length);
                    Press(Key.Tab);
                    Mode("Backpack");
                    Press(Key.Tab);
                    Press(Key.M);
                    Mode("Map");
                    Press(Key.M);
                    Press(Key.Escape);
                    Mode("Pause");
                    Press(Key.Escape);
                    Mode("Playing");
                    // Drive real input at known stations. The route suite independently
                    // traverses these maps with the walking controller.
                    if(end==0)
                    {
                        var camera=game.GetComponent<Camera>();
                        int index=job.id switch {"hotel"=>37,"airport"=>31,"museum"=>54,"ship"=>7,_=>20};
                        var action=game.Visiting.actions[index];
                        var stock=game.AlphaContents(action);
                        int amount=stock.Item.Cash;
                        Assert.Greater(amount,0,action.label);
                        if(map.id=="airport")
                        {
                            var feet=new Vector3(11.2f,.07f,11.95f);
                            var facing=Quaternion.LookRotation(action.at-(feet+Vector3.up*1.62f)).eulerAngles;
                            game.PlaceVisitor(feet,facing.y,Mathf.DeltaAngle(0,facing.x));
                            Physics.SyncTransforms();
                        }
                        else AimAt(action);
                        Tick();
                        Press(Key.E);
                        Assert.True(action.Open,map.id+" "+action.label+" "+Read("alphaHintText"));
                        game.Visiting.Advance(.65f,game.GetComponentInParent<CharacterController>());
                        Physics.SyncTransforms();
                        AlphaLevelTests.Capture(camera,"live-"+map.id+"-take",warm:true);
                        Tick();
                        Mode("Stash");
                        var original=stock.Item;
                        Press(Key.Escape);
                        Mode("Playing");
                        Assert.Zero(game.AlphaBag.LootValue,"Browsing must not take");
                        Assert.AreSame(original,stock.Item);
                        game.Visiting.Advance(.65f,game.GetComponentInParent<CharacterController>());
                        Physics.SyncTransforms();
                        Tick();
                        Press(Key.E);
                        game.Visiting.Advance(.65f,game.GetComponentInParent<CharacterController>());
                        Tick();
                        Mode("Stash");
                        var stash=(StashScreen)Read("stash");
                        var grid=stock.Container.Grid;
                        var cell=StashScreen.Slot(grid,grid[0]).center;
                        foreach(var state in new[]{new MouseState().WithButton(MouseButton.Left),new MouseState()})
                        {
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));
                            InputSystem.QueueStateEvent(mouse,state);
                            InputSystem.Update();
                            stash.Tick(keyboard,mouse,cell);
                        }
                        Press(Key.Escape);
                        Mode("Playing");
                        Assert.AreEqual(amount,game.AlphaBag.Value,map.id+" "+action.label+" "+Read("alphaHintText"));
                        Assert.Null(stock.Item);
                    }
                    var exit=job.Extraction;
                    game.PlaceVisitor(exit.at,exit.outward==Vector3.zero ? 0 : Quaternion.LookRotation(exit.outward).eulerAngles.y);
                    Physics.SyncTransforms();
                    Tick();
                    Tick(Key.E);
                    typeof(Robbery).GetMethod("AdvanceAlphaJob",Hidden).Invoke(game,new object[]{.016f});
                    Tick();
                    Mode("Results");
                    Assert.AreEqual(JobOutcome.Escaped,Read("outcome"),exit.name);
                    Assert.AreSame(before,current.GetValue(null));
                    Press(Key.Enter);
                    Assert.IsNull(game.Visiting);
                    Assert.IsNull(game.LiveJob);
                    Assert.IsNull(Read("career"));
                    Assert.IsNull(RaidFacts.Active);
                    Assert.AreSame(before,current.GetValue(null));
                    Assert.AreEqual(1f,Time.timeScale);
                    yield return null;
                }
                Press(Key.DownArrow);
            }
        }

        [UnityTest]
        public IEnumerator PopulationsAreVisibleInTheLiveScenes()
        {
            string proof=System.Environment.GetEnvironmentVariable("RR_WALK_PROOF");
            if(string.IsNullOrEmpty(proof)) yield break;
            for(int level=0;level<AlphaLevel.Maps.Length;level++)
            {
                game.EnterAlphaJob(level,1234);
                var camera=game.GetComponent<Camera>();
                var job=game.LiveJob;
                // Disable the player capsule while surveying a stationary live scene.
                var body=game.GetComponentInParent<CharacterController>();
                body.enabled=false;
                var start=camera.transform.position;
                var heading=camera.transform.rotation;
                for(int i=0;i<game.alphaPeople.Count;i++)
                {
                    var actor=game.alphaPeople[i];
                    var at=actor.Pivot.position+Vector3.up*1.15f;
                    var face=Vector3.ProjectOnPlane(actor.Facing,Vector3.up).normalized;
                    Vector3 best=Vector3.zero;
                    float score=0;
                    foreach(int angle in new[]{0,25,-25,50,-50,80,-80,105,-105,150,-150,180})
                    {
                        var dir=Quaternion.AngleAxis(angle,Vector3.up)*face;
                        var eye=at+dir*2.32f+Vector3.up*.4f;
                        if(Physics.CheckSphere(eye,.15f) || Physics.Linecast(eye,at,out var hit) && hit.collider!=actor.Body) continue;
                        float value=2+Vector3.Dot(dir,face);
                        if(value<=score) continue;
                        best=eye;
                        score=value;
                    }
                    if(score==0) best=at+face*1.12f+Vector3.up*.4f;
                    camera.transform.SetPositionAndRotation(best,Quaternion.LookRotation(at-best));
                    var prefix="live-"+job.id+"-";
                    AlphaLevelTests.Capture(camera,prefix+i);
                    string alias=actor.Spec.credential==ItemDefinition.StaffCard?"card":
                        actor.Spec.credential==ItemDefinition.StaffKey?"staff":
                        actor.Spec.name=="Housekeeper"?"attendant":
                        actor.Spec.guard && game.alphaPeople.Find(a=>a.Spec.guard)==actor?"guard":null;
                    if(alias!=null) System.IO.File.Copy(System.IO.Path.Combine(proof,prefix+i+".jpg"),
                        System.IO.Path.Combine(proof,prefix+alias+".jpg"),true);
                }
                camera.transform.SetPositionAndRotation(start,heading);
                body.enabled=true;
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator FailedAndAbandonedVisitsDiscardTheirState()
        {
            game.EnterAlphaJob(1,5);
            game.TakeDamage(Robbery.MaxHealth,Vector3.zero);
            Mode("Results");
            Assert.AreEqual(JobOutcome.Died,Read("outcome"));
            Press(Key.Enter);
            yield return null;
            game.EnterAlphaJob(1,6);
            Assert.AreEqual(Robbery.MaxHealth,game.Health);
            Assert.False(game.AlphaBypassed);
            game.EndJob(JobOutcome.Abandoned);
            Assert.IsNull(game.LiveJob);
            Assert.IsNull(Read("career"));
            Assert.True((bool)Read("alphaPicker"));
            Assert.AreEqual(1f,Time.timeScale);
        }
    }
}
#endif
