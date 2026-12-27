using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace RobAndRepeat.Tests
{
    public abstract class DesktopInputTests
    {
        // These tests dispatch simulated desktop input directly to HandleInput.
        // A physical controller connected to the test Mac must not select the pad UI.
        readonly System.Collections.Generic.List<Gamepad> connected=new();
        [OneTimeSetUp] public void DesktopInput()
        {
            if(Application.productName!="RobAndRepeatRegression")return;
            foreach(var pad in Gamepad.all)if(pad.enabled)connected.Add(pad);
            foreach(var pad in connected)InputSystem.DisableDevice(pad,keepSendingEvents:true);
        }
        [OneTimeTearDown] public void RestoreDevices()
        {
            foreach(var pad in connected)if(pad.added)InputSystem.EnableDevice(pad);
            connected.Clear();
        }

    }

    public sealed class JobRegressionTests : DesktopInputTests
    {
        static void FillTestStacks(Backpack pack)
        {
            foreach (var id in new[]{ItemDefinition.Lockpick,ItemDefinition.ZipTie,ItemDefinition.Ibuprofen,ItemDefinition.Adrenaline})
            {
                int index=pack.SmallestStack(id);
                for (int i=index<0 ? 0 : pack.ItemAt(index).Quantity;i<5;i++)
                    Assert.True(pack.Receive(ItemInstance.Create(id)));
            }
        }

        [SetUp] public void FreshCareer()
        {
            if (Application.productName=="RobAndRepeatRegression") GameSession.Reattach(GameSaveData.NewCareer());
        }

        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        static T Read<T>(object owner,string field) =>
            (T)owner.GetType().GetField(field,Private).GetValue(owner);
        static void Invoke(object owner,string method,params object[] args) =>
            owner.GetType().GetMethod(method,Private).Invoke(owner,args);

        [UnityTest]
        public IEnumerator CareerClockIncludesInventoryAndExcludesPause()
        {
            if(Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            var stats=GameSession.Current.progress.statistics;
            var mode=Read<object>(game,"mode").GetType();
            var key=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                Invoke(game,"SetMode",System.Enum.Parse(mode,"Stash"));
                double before=stats.Total;
                Invoke(game,"TrackTime",key,mouse);
                Assert.Greater(stats.inventorySeconds,0);
                Assert.AreEqual(stats.Total-before,stats.inventorySeconds,.001);
                Invoke(game,"SetMode",System.Enum.Parse(mode,"Pause"));
                before=stats.Total;
                Invoke(game,"TrackTime",key,mouse);
                Assert.AreEqual(before,stats.Total);
            }
            finally
            {
                Invoke(game,"SetMode",System.Enum.Parse(mode,"Playing"));
                InputSystem.RemoveDevice(key);
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator NewGameOffersTipsAndSkipWithIdenticalGear()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Current;
            var background=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                foreach (bool skip in new[]{false,true})
                {
                    yield return SceneManager.LoadSceneAsync("MainMenu");
                    yield return null;
                    var game=Object.FindAnyObjectByType<Robbery>();
                    void Press(Key key)
                    {
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                        InputSystem.Update();
                        Invoke(game,"UpdateTitle",keyboard,mouse);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        InputSystem.Update();
                    }
                    Press(Key.Enter);
                    Assert.True(Read<bool>(game,"choosingTips"));
                    Press(Key.Escape);
                    Assert.False(Read<bool>(game,"choosingTips"));
                    Press(Key.Enter);
                    if (skip) Press(Key.RightArrow);
                    Press(Key.Enter);
                    double end=Time.realtimeSinceStartupAsDouble+15;
                    while (SceneManager.GetActiveScene().name!="Garage" && Time.realtimeSinceStartupAsDouble<end)
                        yield return null;
                    Assert.AreEqual("Garage",SceneManager.GetActiveScene().name);
                    yield return null;
                    var home=Object.FindAnyObjectByType<Robbery>();
                    var data=Read<GameSaveData>(home,"career");
                    Assert.AreEqual(!skip,data.tutorialEnabled);
                    Assert.AreEqual(0,data.inventory.pack.PickCount);
                    Assert.AreEqual(-1,data.inventory.pack.ZipTieIndex);
                    foreach (string id in new[]{ItemDefinition.Ibuprofen,ItemDefinition.Adrenaline})
                        Assert.AreEqual(id==ItemDefinition.Ibuprofen ? 3 : 1,data.inventory.pack.ItemAt(data.inventory.pack.SmallestStack(id)).Quantity);
                    Assert.IsTrue(data.inventory.pack.HasDuffle && data.inventory.stash.HasDuffle);
                    Invoke(home,"TickTutorial",keyboard);
                    Assert.AreEqual(skip?Lesson.None:Lesson.Move,Read<Lesson>(home,"currentTip"));
                    Invoke(home,"EnterTutorialScreen",System.Enum.Parse(Read<object>(home,"mode").GetType(),"Stash"));
                    Assert.AreEqual(skip?Lesson.None:Lesson.Stash,Read<Lesson>(home,"menuTip"));
                    Invoke(home,"EnterTutorialScreen",System.Enum.Parse(Read<object>(home,"mode").GetType(),"Stash"));
                    Assert.AreEqual(Lesson.None,Read<Lesson>(home,"menuTip"));
                    var stash=Read<StashScreen>(home,"stash");
                    stash.Show(data.inventory);
                    Invoke(home,"SetMode",System.Enum.Parse(Read<object>(home,"mode").GetType(),"Stash"));
                    void InStash(Key key)
                    {
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                        InputSystem.Update();
                        Invoke(home,"HandleInput",keyboard,mouse);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        InputSystem.Update();
                    }
                    string before=JsonUtility.ToJson(data.inventory);
                    InStash(Key.F1);
                    Assert.IsTrue(Read<bool>(home,"manual"));
                    Assert.AreEqual(GuidePages.Stash,Read<int>(home,"guideIndex"));
                    InStash(Key.Digit5);
                    Assert.AreEqual(4,Read<int>(home,"stashPart"));
                    InStash(Key.Escape);
                    Assert.IsFalse(Read<bool>(home,"manual"));
                    Assert.IsTrue(stash.Open);
                    Assert.AreEqual(before,JsonUtility.ToJson(data.inventory));
                }
            }
            finally
            {
                GameSession.Reattach(previous);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
                Time.timeScale=1;
            }
        }

        [UnityTest]
        public IEnumerator AbandonDuringPursuitCanCancelThenReturnWithStashAndWeapons()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Current;
            var data=GameSaveData.NewCareer();
            data.inventory.stash.Pack();
            GameSession.Reattach(data);
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var mode=Read<object>(game,"mode").GetType();
            var shop=game.GetComponent<Store>();
            game.TakeDamage(25,Vector3.right);
            shop.Dispatch.Report(Crime.Robbery);
            shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            shop.Dispatch.UpdatePursuit(true,true,false,.1f);
            Assert.IsTrue(shop.ExitBlocked);
            Invoke(game,"SetMode",System.Enum.Parse(mode,"Pause"));
            var background=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            void Tick()
            {
                InputSystem.Update();
                Invoke(game,"UpdatePauseMenu",keyboard,mouse);
            }
            void Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                Tick();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Tick();
            }
            void Click(float x,float y)
            {
                typeof(Robbery).GetField("menuPointer",Private).SetValue(game,new Vector2(x,y));
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
                Tick();
                InputSystem.QueueStateEvent(mouse,new MouseState());
                Tick();
            }
            try
            {
                string[] Choices(Robbery owner)
                {
                    var entries=(System.Array)typeof(Robbery).GetProperty("PauseChoices",Private).GetValue(owner);
                    var names=new string[entries.Length];
                    for(int i=0;i<entries.Length;i++) names[i]=entries.GetValue(i).ToString();
                    return names;
                }
                CollectionAssert.AreEqual(new[]{"Resume","Missions","Options","Controls","Abandon"},Choices(game));
                string before=JsonUtility.ToJson(data);
                var duffle=data.inventory.stash.ItemAt(0);
                var first=data.slot1;
                var second=data.slot2;
                Press(Key.DownArrow);
                Press(Key.Enter);
                Assert.True(Read<bool>(game,"journal"));
                Assert.Zero(Time.timeScale);
                Press(Key.RightArrow);
                Assert.AreEqual("Career",Read<object>(game,"section").ToString());
                Press(Key.Escape);
                Assert.False(Read<bool>(game,"journal"));
                Assert.Zero(Time.timeScale);
                Press(Key.DownArrow);
                Press(Key.Enter);
                Assert.True(Read<bool>(game,"settingsMenu"));
                Assert.False(Read<bool>(game,"settingsOpen"));
                Press(Key.Enter);
                Assert.True(Read<bool>(game,"settingsOpen"));
                Assert.False(Read<bool>(game,"graphicsOpen"));
                Press(Key.Escape);
                Press(Key.DownArrow);
                Press(Key.Enter);
                Assert.True(Read<bool>(game,"graphicsOpen"));
                Press(Key.DownArrow);
                var scale=DisplaySettings.Value(1);
                Press(Key.LeftArrow);
                Assert.AreNotEqual(scale,DisplaySettings.Value(1));
                Click(240,-90);
                Assert.AreEqual(scale,DisplaySettings.Value(1));
                Click(0,297);
                Assert.False(Read<bool>(game,"settingsOpen"));
                Assert.False(Read<bool>(game,"graphicsOpen"));
                Assert.True(Read<bool>(game,"settingsMenu"));
                Assert.Zero(Time.timeScale);
                Press(Key.Escape);
                Assert.False(Read<bool>(game,"settingsMenu"));
                Assert.Zero(Time.timeScale);
                Press(Key.DownArrow);
                Press(Key.DownArrow);
                Press(Key.Enter);
                Assert.IsTrue(Read<bool>(game,"confirmingLeave"));
                Press(Key.Escape);
                Assert.IsFalse(Read<bool>(game,"confirmingLeave"));
                Assert.AreEqual(before,JsonUtility.ToJson(data));
                Assert.Zero(Time.timeScale);
                Click(0,190);
                Assert.IsTrue(Read<bool>(game,"confirmingLeave"));
                Click(115,75);
                Assert.AreNotEqual("Results",Read<object>(game,"mode").ToString());
                Assert.IsTrue(Read<JobTravel>(game,"travel").Loading);
                game.EndJob(JobOutcome.Abandoned);
                double deadline=Time.realtimeSinceStartupAsDouble+15;
                while (SceneManager.GetActiveScene().name!="Garage" && Time.realtimeSinceStartupAsDouble<deadline)
                    yield return null;
                Assert.AreEqual("Garage",SceneManager.GetActiveScene().name);
                yield return null;
                var home=Object.FindAnyObjectByType<Robbery>();
                Assert.AreSame(data,Read<GameSaveData>(home,"career"));
                Assert.AreEqual(Robbery.MaxHealth-25,home.Health);
                Assert.Zero(data.inventory.pack.Count);
                Assert.IsNull(data.equippedMagazine);
                Assert.AreSame(first,data.slot1);
                Assert.AreSame(second,data.slot2);
                var stash=data.inventory.stash;
                Assert.AreSame(duffle,stash.ItemAt(0));
                Assert.AreEqual(1,stash.UnitsOf(ItemDefinition.Duffle));
                Assert.AreEqual(4,stash.UnitsOf(ItemDefinition.Ibuprofen));
                Assert.AreEqual(1,stash.UnitsOf(ItemDefinition.Adrenaline));
                Assert.AreEqual(1,stash.UnitsOf(ItemDefinition.Magazine));
                Assert.AreEqual(15,stash.ItemAt(stash.MagazineIndex(true)).Rounds);
                Assert.AreEqual(1,data.progress.raids);
                Assert.AreEqual(1,data.progress.statistics.robberies.Count);
                Assert.AreEqual("Abandoned",data.progress.statistics.robberies[0].outcome);
                CollectionAssert.AreEqual(new[]{"Resume","Missions","Options","Controls","MainMenu"},Choices(home));
                Assert.AreEqual(1,data.progress.abandons);
            }
            finally
            {
                GameSession.Reattach(previous);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
#endif
                Time.timeScale=1;
            }
        }

        [UnityTest]
        public IEnumerator RobmeTradesByKeyboardAndPointer()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Current;
            GameSession.Reattach(GameSaveData.NewCareer());
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var mode=Read<object>(game,"mode").GetType();
            Invoke(game,"SetMode",System.Enum.Parse(mode,"Robme"));
            var background=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            void Tick()
            {
                InputSystem.Update();
                Invoke(game,"UpdateRobme",keyboard,mouse);
            }
            void Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                Tick();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Tick();
            }
            void Click(float x,float y)
            {
                typeof(Robbery).GetField("menuPointer",Private).SetValue(game,new Vector2(x,y));
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
                Tick();
                InputSystem.QueueStateEvent(mouse,new MouseState());
                Tick();
            }
            try
            {
                var data=Read<GameSaveData>(game,"career");
                var inv=data.inventory;
                Assert.True(inv.stash.AddDuffle(1000));
                Assert.True(inv.stash.Receive(ItemInstance.Create(Barter.Ring)));
                Assert.True(inv.stash.Receive(ItemInstance.Create("Ruby")));
                Press(Key.Digit7);
                Assert.AreEqual(6,Read<int>(game,"product"));
                Press(Key.Enter);
                Assert.GreaterOrEqual(inv.stash.SmallestStack(ItemDefinition.Cutters),0);
                string after=JsonUtility.ToJson(inv.stash);
                Click(480,220);
                Assert.AreEqual(after,JsonUtility.ToJson(inv.stash));
                Click(-350,-280);
                Click(-190,215);
                Assert.True(Read<int>(game,"bagChoice")==4);
                Press(Key.Space);
                Click(480,220);
                Assert.AreEqual(after,JsonUtility.ToJson(inv.stash));
                foreach(var id in new[]{"Ruby","Ruby","Emerald","Emerald"})
                    Assert.True(inv.stash.Receive(ItemInstance.Create(id)));
                Click(480,220);
                Assert.AreEqual(1000,inv.stash.Value);
                Assert.Zero(data.progress.spent);
                Assert.GreaterOrEqual(inv.stash.SmallestStack("jewel_roll"),0);
                Assert.AreEqual(0,FenceMarket.Collect(inv.stash,"Ruby").Count);
                foreach(var key in new[]{Key.Digit2,Key.Digit3,Key.Digit5})
                {
                    Press(key);
                    string unchanged=JsonUtility.ToJson(inv.stash);
                    Press(Key.Enter);
                    Assert.AreEqual(unchanged,JsonUtility.ToJson(inv.stash));
                    var recipe=(SupplyRequest)typeof(Robbery).GetProperty("Trade",Private).GetValue(game);
                    foreach(var cost in recipe.costs)
                        for(int i=0;i<cost.count;i++) Assert.True(inv.stash.Receive(ItemInstance.Create(cost.id)));
                    Press(Key.Enter);
                    Assert.GreaterOrEqual(inv.stash.SmallestStack(recipe.product),0);
                    Assert.AreEqual(1000,inv.stash.Value);
                }
                Press(Key.Escape);
            }
            finally
            {
                GameSession.Reattach(previous);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
#endif
                Time.timeScale=1;
            }
        }

        [UnityTest]
        public IEnumerator PeptidesBrowseWithoutPurchasingOrSelling()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var mode=Read<object>(game,"mode").GetType();
            Invoke(game,"SetMode",System.Enum.Parse(mode,"Robme"));
            var background=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            void Tick()
            {
                InputSystem.Update();
                Invoke(game,"UpdateRobme",keyboard,mouse);
            }
            void Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                Tick();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Tick();
            }
            void Click(float x,float y)
            {
                typeof(Robbery).GetField("menuPointer",Private).SetValue(game,new Vector2(x,y));
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
                Tick();
                InputSystem.QueueStateEvent(mouse,new MouseState());
                Tick();
            }
            try
            {
                var data=Read<GameSaveData>(game,"career");
                for (int i=0;i<3;i++) Assert.IsTrue(data.inventory.stash.AddDuffle(1000));
                Assert.GreaterOrEqual(data.inventory.stash.Value,3000);
                string before=JsonUtility.ToJson(data);
                Click(-260,-370);
                Assert.IsTrue(Read<bool>(game,"browsingPeptides"));
                for (int i=0;i<4;i++)
                {
                    Assert.AreEqual(i,Read<int>(game,"peptide"));
                    Click(490,60);
                    Click(490,220);
                    Press(Key.Enter);
                    Press(Key.NumpadEnter);
                    Assert.AreEqual(before,JsonUtility.ToJson(data));
                    Press(Key.RightArrow);
                }
                Assert.AreEqual(0,Read<int>(game,"peptide"));
                Click(-132,230);
                Assert.AreEqual(3,Read<int>(game,"peptide"));
                Press(Key.LeftArrow);
                Assert.AreEqual(2,Read<int>(game,"peptide"));
                Press(Key.Tab);
                Assert.IsFalse(Read<bool>(game,"browsingPeptides"));
                Assert.IsTrue(Read<bool>(game,"browsingGuide"));
                Press(Key.Enter);
                Assert.AreEqual(before,JsonUtility.ToJson(data));
                Press(Key.Tab);
                Assert.IsFalse(Read<bool>(game,"browsingGuide"));
                Assert.IsNull(Read<FenceMarket>(game,"fence"));
                Press(Key.Tab);
                Assert.NotNull(Read<FenceMarket>(game,"fence"));
                Press(Key.Tab);
                Assert.IsTrue(Read<bool>(game,"browsingPeptides"));
                Assert.IsNull(Read<FenceMarket>(game,"fence"));
                Press(Key.Escape);
                Assert.IsNull(game.FullscreenActivity);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
#endif
                Time.timeScale=1;
            }
        }

        [UnityTest]
        public IEnumerator FullscreenActivitiesOwnTheFrameWithoutChangingSimulationRules()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            Assert.IsNull(game.FullscreenActivity);
            foreach (LockPuzzle.Game kind in System.Enum.GetValues(typeof(LockPuzzle.Game)))
            {
                typeof(Robbery).GetField("activeLock",Private).SetValue(game,new LockPuzzle(kind));
                Assert.IsNotNull(game.FullscreenActivity);
                Assert.AreEqual(1f,Time.timeScale);
                int before=game.Health;
                game.TakeDamage(1,Vector3.back);
                Assert.AreEqual(before-1,game.Health);
                Invoke(game,"EndLock");
                Assert.IsNull(game.FullscreenActivity);
            }
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var mode=Read<object>(game,"mode").GetType();
            Invoke(game,"SetMode",System.Enum.Parse(mode,"Robme"));
            var computer=game.FullscreenActivity;
            Assert.IsNotNull(computer);
            Assert.IsFalse(Read<MenuBackdrop>(game,"backdrop").Capturing);
            Assert.AreEqual(0f,Time.timeScale);
            typeof(Robbery).GetField("fence",Private).SetValue(game,
                new FenceMarket(Read<GameSaveData>(game,"career")));
            Assert.AreSame(computer,game.FullscreenActivity);
            Invoke(game,"ResumeGarage");
            Assert.IsNull(game.FullscreenActivity);
            Assert.AreEqual(1f,Time.timeScale);
        }

        [UnityTest]
        public IEnumerator PairSharesFireAndPartnerTakesOverOnDamage()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var shop=game.GetComponent<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            player.enabled=false;
            player.transform.position=new Vector3(-1.35f,0,-10.8f);
            player.enabled=true;
            Invoke(shop,"ReportCrime",Crime.Killing);
            shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            for (int i=0;i<2;i++)
            {
                var cop=shop.patrol[i];
                typeof(Store.Officer).GetField("elapsed",Private).SetValue(cop,4f);
                cop.Pivot.gameObject.SetActive(true);
                cop.Pivot.SetPositionAndRotation(new Vector3(-2.35f+i*2,0,-6.25f),Quaternion.Euler(0,180,0));
                cop.Vision.Confirm(0);
            }
            void Step()
            {
                Physics.SyncTransforms();
                Invoke(shop,"AdvancePolice",.02f);
                Assert.IsFalse(shop.patrol[0].Gun.Tracking && shop.patrol[1].Gun.Tracking);
            }
            Step();
            Assert.IsTrue(shop.patrol[0].Gun.Tracking);
            var support=shop.patrol[1];
            Assert.AreEqual(Store.Duty.Flank,support.Assignment);
            Assert.IsTrue(support.Reserves(support.Destination));
            Assert.IsFalse(shop.patrol[0].Reserves(support.Destination));
            var lane=support.Destination;
            Step();
            Assert.Less(Vector3.Distance(lane,support.Destination),.3f);
            shop.patrol[0].Health.Hit(StrikeKind.Bullet,false,false);
            Step();
            Assert.IsTrue(shop.patrol[1].Gun.Tracking);
            for (int i=0;i<50;i++) Step();
            Assert.Less(shop.patrol[1].Gun.Rounds,15);
            Assert.AreEqual(15,shop.patrol[0].Gun.Rounds);
        }

        [UnityTest]
        public IEnumerator MovingCopPivotsAndFiresAtCrossingPlayer()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var shop=game.GetComponent<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            Invoke(shop,"ReportCrime",Crime.Killing);
            shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            var cop=shop.patrol[0];
            typeof(Store.Officer).GetField("elapsed",Private).SetValue(cop,4f);
            cop.Pivot.gameObject.SetActive(true);
            cop.Vision.Confirm(0);
            var start=new Vector3(-3.5f,0,-6.25f);
            cop.Pivot.SetPositionAndRotation(start,Quaternion.Euler(0,180,0));
            player.enabled=false;
            player.transform.position=new Vector3(-2,0,-10.8f);
            player.enabled=true;
            Physics.SyncTransforms();
            for (int i=0;i<55 && cop.Gun.Rounds==15;i++)
            {
                player.Move(Vector3.right*.05f);
                Physics.SyncTransforms();
                Invoke(shop,"AdvancePolice",.02f);
            }
            Assert.AreEqual(14,cop.Gun.Rounds);
            Assert.IsTrue(cop.Moving);
            Assert.Greater(Vector3.Distance(start,cop.Pivot.position),.3f);
            Assert.Greater(Vector3.Dot(cop.Pivot.forward,(player.transform.position-cop.Pivot.position).normalized),.98f);
            var grip=Read<Transform>(cop,"grip");
            var elbows=Read<Transform[]>(cop,"forearms");
            foreach (var elbow in elbows)
                Assert.Less(Vector3.Distance(elbow.TransformPoint(0,-.315f,.06f),grip.position),.115f);
            var wall=new GameObject("Full cover").AddComponent<BoxCollider>();
            wall.transform.position=(player.transform.position+cop.Pivot.position)*.5f+Vector3.up;
            wall.size=new Vector3(6,3,.1f);
            Physics.SyncTransforms();
            for (int i=0;i<22;i++) Invoke(shop,"AdvancePolice",.02f);
            Assert.AreEqual(14,cop.Gun.Rounds);
            Object.Destroy(wall.gameObject);
        }

        [UnityTest]
        public IEnumerator LethalEscalationStopsArrestsAndRespectsCoverAndMagazineOwnership()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var shop=game.GetComponent<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            var ammo=Read<PistolAmmo>(game,"ammo");
            int loaded=ammo.Loaded;
            player.enabled=false;
            player.transform.position=new Vector3(-1.35f,0,-10.8f);
            player.enabled=true;
            Invoke(shop,"ReportCrime",Crime.Robbery);
            shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            var cop=shop.patrol[0];
            var partner=shop.patrol[1];
            foreach (var c in shop.patrol)
            {
                typeof(Store.Officer).GetField("elapsed",Private).SetValue(c,4f);
                c.Pivot.gameObject.SetActive(true);
                c.Vision.Confirm(0);
            }
            cop.Pivot.SetPositionAndRotation(new Vector3(-1.35f,0,-6.25f),Quaternion.Euler(0,180,0));
            partner.Pivot.SetPositionAndRotation(new Vector3(3,0,-6.25f),Quaternion.identity);
            Physics.SyncTransforms();
            Invoke(shop,"AdvancePolice",.02f);
            Assert.AreEqual(0,shop.Taser.Owner);
            shop.Arrest.Advance(new[]{true,false},.6f);
            Invoke(shop,"ReportCrime",Crime.Assault);
            Assert.AreEqual(Crime.Assault,shop.Dispatch.Heat);
            Assert.AreEqual(-1,shop.Taser.Owner);
            Assert.Zero(shop.Arrest.Progress);
            Assert.True(Read<Transform>(cop,"pistol").gameObject.activeInHierarchy);
            var origin=player.bounds.center;
            Assert.IsTrue(shop.Strike(new Ray(origin,cop.Pivot.position+Vector3.up-origin),StrikeKind.Bullet,out _));
            Assert.AreEqual(Crime.Killing,shop.Dispatch.Heat);
            Assert.AreEqual(-1,shop.Taser.Owner);
            Assert.AreEqual(0,shop.Arrest.Progress);
            Assert.IsFalse(cop.Weapon.gameObject.activeSelf);
            Assert.IsTrue(Read<Transform>(cop,"pistol").gameObject.activeInHierarchy);
            void Step(float dt) => Invoke(shop,"AdvancePistols",dt,true);
            Step(.6f);
            Step(.01f);
            Assert.IsTrue(cop.Gun.Tracking);
            partner.Pivot.position=new Vector3(-1.35f,0,-8);
            Physics.SyncTransforms();
            Step(1.1f);
            Assert.IsFalse(cop.Gun.Tracking);
            Assert.AreEqual(15,cop.Gun.Rounds);
            partner.Pivot.position=new Vector3(3,0,-6.25f);
            Physics.SyncTransforms();
            var random=Random.state;
            try
            {
                Random.InitState(42);
                // Run the first 14 trigger pulls off target, then resolve the final shot in-world.
                for (int i=0;i<600 && cop.Gun.Rounds>1;i++) cop.Gun.Advance(.1f,true);
                Assert.AreEqual(1,cop.Gun.Rounds);
                for (int i=0;i<40 && cop.Gun.Rounds>0;i++) Step(.1f);
                Assert.AreEqual(CopPistol.Phase.Reload,cop.Gun.State);
                Assert.IsTrue(cop.ReloadAudio.isPlaying);
                Assert.AreEqual(1,cop.ReloadAudio.spatialBlend);
                Assert.AreEqual(15,partner.Gun.Rounds);
                int hp=game.Health;
                Step(1.9f);
                Assert.AreEqual(0,cop.Gun.Rounds);
                Assert.AreEqual(hp,game.Health);
                Step(.11f);
                Assert.AreEqual(15,cop.Gun.Rounds);
                Assert.AreEqual(CopPistol.Phase.Aim,cop.Gun.State);
                for (int i=0;i<600 && game.Health>0;i++) Step(.1f);
                Assert.AreEqual(0,game.Health);
                Assert.AreEqual(JobOutcome.Died,Read<JobOutcome>(game,"outcome"));
                Assert.AreEqual(15,partner.Gun.Rounds);
                Assert.AreEqual(loaded,ammo.Loaded);
            }
            finally { Random.state=random; }
        }

        [UnityTest]
        public IEnumerator MedicinesHealBoostAndCanEndAJob()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            void Mode(string value) => Invoke(game,"SetMode",System.Enum.Parse(Read<object>(game,"mode").GetType(),value));
            var pack=new Backpack();
            for (int i=0;i<2;i++)
            {
                pack.Receive(ItemInstance.Create(ItemDefinition.Ibuprofen));
                pack.Receive(ItemInstance.Create(ItemDefinition.Adrenaline));
            }
            Mode("Backpack");
            Assert.False(game.Dose(pack,0));
            Mode("Playing");
            game.TakeDamage(150,Vector3.right);
            game.TickVitals(5);
            Assert.AreEqual(50,game.Health);
            game.TickVitals(1);
            Assert.AreEqual(50,game.Health);
            Mode("Backpack");
            Assert.True(game.Dose(pack,0));
            Assert.AreEqual(150,game.Health);
            Assert.AreEqual(1,pack.ItemAt(0).Quantity);
            var stamina=Read<PlayerStamina>(game,"stamina");
            stamina.Tick(10,true);
            Assert.True(stamina.Exhausted);
            Assert.True(game.Dose(pack,1));
            Assert.False(game.Dose(pack,1));
            Assert.AreEqual(130,game.Health);
            Assert.False(stamina.Exhausted);
            Assert.AreEqual(PlayerMotion.SprintSpeed*1.25f,stamina.SprintSpeed);
            Mode("Playing");
            var blur=Read<Behaviour>(game,"adrenalineBlur");
            Assert.True(blur.enabled);
            Mode("Backpack");
            Assert.False(blur.enabled);
            Mode("Playing");
            Assert.True(blur.enabled);
            stamina.Tick(9,true);
            Assert.AreEqual(PlayerStamina.Capacity,stamina.Seconds);
            Assert.True(stamina.Boosted);
            game.TickVitals(1);
            Assert.False(stamina.Boosted);
            Assert.False(blur.enabled);
            game.TakeDamage(115,Vector3.right);
            Mode("Backpack");
            Assert.True(game.Dose(pack,1));
            Assert.AreEqual(0,game.Health);
            Assert.AreEqual(1,pack.Count);
            Assert.AreEqual(JobOutcome.Died,Read<JobOutcome>(game,"outcome"));
        }

        [UnityTest]
        public IEnumerator InjuriesSurviveExtractionAndGarageTreatmentCarriesIntoNextJob()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            game.TakeDamage(140,Vector3.right);
            game.TickVitals(600);
            Assert.AreEqual(60,game.Health);
            game.EndJob(JobOutcome.Escaped);
            Assert.AreEqual(60,GameSession.Current.Health);
            yield return ReturnHome(game);
            game=Object.FindAnyObjectByType<Robbery>();
            game.TickVitals(600);
            Assert.AreEqual(60,game.Health);
            Read<JobTravel>(game,"travel").Release();
            Invoke(game,"SetMode",System.Enum.Parse(Read<object>(game,"mode").GetType(),"Backpack"));
            var bag=Read<Backpack>(game,"bag");
            Assert.True(game.Dose(bag,bag.SmallestStack(ItemDefinition.Ibuprofen)));
            Assert.AreEqual(160,GameSession.Current.Health);
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            Assert.AreEqual(160,game.Health);
        }

        [UnityTest]
        public IEnumerator DeathEndsTheRunOnceAndReturnsToGarageAtOneHealth()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            var type=Read<object>(game,"mode").GetType();
            // Headless tests have no camera renders to finish the arrival screen.
            game.TakeDamage(25,Vector3.right);
            Assert.AreEqual(Robbery.MaxHealth,game.Health);
            Read<JobTravel>(game,"travel").Release();
            game.TakeDamage(-1,Vector3.zero);
            Assert.AreEqual(Robbery.MaxHealth,game.Health);
            game.TakeDamage(Robbery.MaxHealth-25,Vector3.right);
            Assert.AreEqual(25,game.Health);
            Invoke(game,"SetMode",System.Enum.Parse(type,"Pause"));
            game.TakeDamage(50,Vector3.left);
            Assert.AreEqual(25,game.Health);
            Invoke(game,"SetMode",System.Enum.Parse(type,"Playing"));
            game.TakeDamage(50,Vector3.left);
            Assert.AreEqual(0,game.Health);
            Assert.AreEqual("Results",Read<object>(game,"mode").ToString());
            game.EndJob(JobOutcome.Busted);
            Assert.AreEqual(JobOutcome.Died,Read<JobOutcome>(game,"outcome"));
            yield return ReturnHome(game);
            game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            game.TakeDamage(100,Vector3.left);
            game.TickVitals(600);
            Assert.AreEqual(1,game.Health);
        }

        [UnityTest]
        public IEnumerator PocketDragPersistsAcrossRealArrestAndGarageReturn()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var data=GameSession.Current;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            Invoke(game,"SetMode",System.Enum.Parse(Read<object>(game,"mode").GetType(),"Backpack"));
            var pack=Read<Backpack>(game,"bag");
            var pockets=Read<Backpack>(game,"pockets");
            var index=pack.SmallestStack(ItemDefinition.Ibuprofen);
            var uuid=pack.ItemAt(index).uuid;
            var previous=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var mouse=InputSystem.AddDevice<Mouse>();
            InputSystem.QueueStateEvent(mouse,new MouseState());
            InputSystem.Update();
            try
            {
                void Drag(Rect area,bool down)
                {
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,down));
                    InputSystem.Update();
                    Assert.True(down?mouse.leftButton.wasPressedThisFrame:mouse.leftButton.wasReleasedThisFrame,"Injected mouse state");
                    typeof(Robbery).GetField("menuPointer",Private).SetValue(game,area.center+Vector2.right*Robbery.BackpackOffset);
                    Invoke(game,"HandleDrag",mouse,InventoryCommand.None);
                }
                Drag(Robbery.ScreenSlot(pack[index]),true);
                Assert.AreEqual(index,Read<int>(game,"dragging"));
                Drag(Robbery.PackSlot(pockets,new RectInt(0,0,1,1)),false);
                Assert.AreEqual(1,pockets.Count,Read<string>(game,"inventoryNotice"));
                Assert.AreEqual(uuid,pockets.ItemAt(0).uuid);
                Assert.Zero(data.inventory.Pockets.Count);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=previous;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
            }
            Invoke(game,"SetMode",System.Enum.Parse(Read<object>(game,"mode").GetType(),"Playing"));
            game.EndJob(JobOutcome.Busted);
            yield return ReturnHome(game);
            Assert.AreEqual(uuid,data.inventory.Pockets.ItemAt(0).uuid);
            Assert.AreEqual(1,data.inventory.stash.UnitsOf(ItemDefinition.Ibuprofen));
            Assert.Zero(data.inventory.pack.Count);
        }

        [UnityTest]
        public IEnumerator BustedAlsoReturnsOnlyToGarage()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var data=GameSession.Current;
            data.inventory.stash=Backpack.Stash();
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            game.EndJob(JobOutcome.Busted);
            Assert.AreEqual(JobOutcome.Busted,Read<JobOutcome>(game,"outcome"));
            Assert.AreEqual(5,data.refill.Delivered.Count);
            game.EndJob(JobOutcome.Died);
            Assert.AreEqual(5,data.refill.Delivered.Count,"Results cannot settle twice");
            yield return ReturnHome(game);
            game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            yield return null;
            Assert.IsNull(data.refill);
            Assert.AreEqual("ADDED TO STASH",Read<string>(game,"toastTitle"));
            Assert.AreEqual(5,Read<System.Array>(game,"toastRows").Length);
            Assert.AreEqual(5f,Read<float>(game,"toastSeconds"));
            float expires=Read<float>(game,"toastUntil");
            yield return null;
            Assert.AreEqual(expires,Read<float>(game,"toastUntil"));
        }

        static IEnumerator ReturnHome(Robbery game)
        {
            var travel=Read<JobTravel>(game,"travel");
            var previous=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            bool triangle=Pad.Triangle;
            try
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));
                InputSystem.Update();
                Assert.True(keyboard.rKey.wasPressedThisFrame);
                Pad.Triangle=true;
                Invoke(game,"HandleInput",keyboard,mouse);
                Assert.False(travel.Loading);
                Assert.AreEqual("Results",Read<object>(game,"mode").ToString());
                Pad.Triangle=false;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                InputSystem.Update();
                Invoke(game,"HandleInput",keyboard,mouse);
            }
            finally
            {
                Pad.Triangle=triangle;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=previous;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
            }
            var operation=Read<AsyncOperation>(travel,"load");
            Assert.NotNull(operation);
            travel.Release();
            yield return operation;
            yield return null;
            Assert.AreEqual("Garage",SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator JewelryInspectorSharesBackpackAndStashInputs()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var previous=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                var screen=Read<StashScreen>(game,"stash");
                void Step(Vector2 point,bool down=false,params Key[] keys)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,down));
                    InputSystem.Update();
                    typeof(Robbery).GetField("menuPointer",Private).SetValue(game,point);
                    Invoke(game,"HandleInput",keyboard,mouse);
                }
                void Tap(Vector2 at,Key key) { Step(at,false,key); Step(at); }
                foreach (bool inStash in new[]{false,true})
                {
                    var inv=new GarageInventory();
                    typeof(Robbery).GetField("bag",Private).SetValue(game,inv.pack);
                    var grid=inStash ? inv.stash : inv.pack;
                    var box=ItemInstance.Create("jewel_case");
                    Assert.True(grid.Receive(box));
                    string[] ids={"Emerald","Bangle","Solitaire","Royale","Ruby","Pearls"};
                    for(int i=0;i<29;i++) Assert.True(grid.Receive(ItemInstance.Create(ids[i%6])));
                    Assert.True(grid.Receive(ItemInstance.Create("jewel_roll")));
                    Assert.True(grid.Receive(ItemInstance.Create("jewel_pouch")));
                    var value=grid.LootValue;
                    var saved=box.cashIds[2];
                    Invoke(game,"SetMode",System.Enum.Parse(Read<object>(game,"mode").GetType(),inStash?"Stash":"Backpack"));
                    if(inStash) screen.Show(inv);
                    var point=inStash ? StashScreen.Slot(grid,grid[0]).center : Robbery.ScreenSlot(grid[0]).center+Vector2.right*Robbery.BackpackOffset;
                    Tap(point,Key.E);
                    Assert.AreSame(box,Read<ItemInstance>(game,"jewelBag"));
                    var third=new Vector2(240,-166);
                    Tap(third,Key.E);
                    Assert.AreEqual(saved,grid.ItemAt(3).uuid);
                    var center=new Vector2(-610,-206)+((Vector2)grid[3].position+Vector2.one*.5f)*61;
                    Step(center,true,Key.LeftShift);Step(center);
                    Assert.AreEqual(saved,box.cashIds[28]);
                    Assert.AreEqual(1,Read<int>(game,"jewelPage"));
                    var prev=new Vector2(430,219);
                    Step(prev,true);Step(Vector2.zero);
                    Assert.AreEqual(1,Read<int>(game,"jewelPage"));
                    Step(prev,true);Step(prev);
                    Assert.AreEqual(0,Read<int>(game,"jewelPage"));
                    Step(third,true);Step(new Vector2(690,350));
                    Assert.AreEqual(29,box.Occupied);
                    Step(third,true);Step(center);
                    Assert.AreEqual(28,box.Occupied);
                    Assert.AreEqual(center,new Vector2(-610,-206)+((Vector2)grid[3].position+Vector2.one*.5f)*61);
                    Step(center,true);Step(third);
                    Assert.AreEqual(29,box.Occupied);
                    Tap(Vector2.zero,Key.Digit3);
                    Assert.AreEqual("jewel_pouch",Read<ItemInstance>(game,"jewelBag").definitionId);
                    Tap(Vector2.zero,Key.Digit1);
                    Assert.AreSame(box,Read<ItemInstance>(game,"jewelBag"));
                    Assert.AreEqual(value,grid.LootValue);
                    yield return null;
                    Tap(Vector2.zero,Key.Escape);
                    Assert.IsNull(Read<Backpack>(game,"jewelGrid"));
                    Assert.AreEqual(inStash?"Stash":"Backpack",Read<object>(game,"mode").ToString());
                    if (inStash) screen.Close();
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=previous;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
            }
        }

        [UnityTest]
        public IEnumerator InventoryHoldConsumesOnceAndCancelsOnRelease()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            var hold=Read<Robbery.MedicineHold>(game,"medicine");
            var previous=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                var inventory=GameSaveData.NewCareer().inventory;
                FillTestStacks(inventory.pack);
                typeof(Robbery).GetField("bag",Private).SetValue(game,inventory.pack);
                var screen=Read<StashScreen>(game,"stash");
                void Mode(string value) => Invoke(game,"SetMode",System.Enum.Parse(Read<object>(game,"mode").GetType(),value));
                foreach (bool stash in new[]{false,true})
                {
                    Mode(stash ? "Stash" : "Backpack");
                    int index=inventory.pack.SmallestStack(stash ? ItemDefinition.Ibuprofen : ItemDefinition.Adrenaline);
                    var stack=inventory.pack.ItemAt(index);
                    if (stash)
                    {
                        Assert.True(inventory.pack.QuickTransfer(index,inventory.stash));
                        screen.Show(inventory);
                        var cell=inventory.stash[inventory.stash.SmallestStack(ItemDefinition.Ibuprofen)];
                        screen.Tick(keyboard,mouse,StashScreen.Slot(inventory.stash,cell).center);
                    }
                    else typeof(Robbery).GetField("selectedItem",Private).SetValue(game,index);
                    void Step(bool down,bool elapsed=false)
                    {
                        InputSystem.QueueStateEvent(keyboard,down ? new KeyboardState(Key.F) : new KeyboardState());
                        InputSystem.Update();
                        if (elapsed) typeof(Robbery.MedicineHold).GetField("start",Private).SetValue(hold,Time.unscaledTime-1);
                        typeof(Robbery).GetField("menuPointer",Private).SetValue(game,new Vector2(-680,-350));
                        Invoke(game,"HandleInput",keyboard,mouse);
                    }
                    Step(true); Step(false);
                    Assert.AreEqual(5,stack.Quantity);
                    Step(true);
                    Assert.AreSame(stack,Read<ItemInstance>(hold,"held"),$"Hold did not start in {Read<object>(game,"mode")} at {Read<Vector2>(game,"menuPointer")}, F={keyboard.fKey.isPressed}");
                    yield return null;
                    Step(true,true); Step(true,true); Step(false);
                    Assert.AreEqual(4,stack.Quantity,$"stash={stash} health={game.Health}");
                    Assert.AreEqual(stash ? 200 : 180,game.Health);
                    if (stash) screen.Close();
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=previous;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
            }
        }

        [UnityTest]
        public IEnumerator TapLoadsOrCombinesAndHoldOnlySplits()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            var background=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                var storage=new GarageInventory();
                var last=ItemInstance.Create(ItemDefinition.Lockpick);
                storage.stash.Import(new RectInt(7,11,1,1),last);
                var window=new StashScreen(new InteractionUI(),_=>false,new InventoryActions(_=>{}),()=>{});
                window.Show(storage);
                void ScrollTick(MouseState state)
                {
                    InputSystem.QueueStateEvent(mouse,state);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));
                    InputSystem.Update();
                    window.Tick(keyboard,mouse,StashScreen.Slot(storage.stash,new RectInt(7,7,1,1)).center);
                }
                for(int i=0;i<8;i++) ScrollTick(new MouseState{scroll=new Vector2(0,-120)});
                Assert.AreEqual(4,Read<StashViewport>(window,"scroll").First);
                ScrollTick(new MouseState().WithButton(MouseButton.Left));
                ScrollTick(new MouseState());
                Assert.AreEqual(0,storage.stash.Count);
                Assert.AreEqual(last.uuid,storage.pack.ItemAt(0).uuid);
                window.Close();
                foreach (bool inStash in new[]{ false,true })
                {
                    var data=GameSaveData.NewCareer().inventory;
                    var pack=data.pack;
                    FillTestStacks(pack);
                    var mag=pack.ItemAt(3);
                    var bullets=pack.ItemAt(4);
                    int sounds=0;
                    var actions=new InventoryActions(_=>sounds++);
                    var screen=new StashScreen(new InteractionUI(),_=>false,actions,()=>{});
                    screen.Show(data);
                    var hold=inStash ? Read<Withdrawal>(screen,"withdrawal") : new Withdrawal();
                    Backpack grid=pack;
                    int index=4;
                    Vector2 point=StashScreen.Slot(pack,pack[index]).center;
                    void Tick(bool down,bool elapsed=false,bool shift=false)
                    {
                        InputSystem.QueueStateEvent(keyboard,down ? (shift ? new KeyboardState(Key.LeftShift,Key.E) : new KeyboardState(Key.E)) : new KeyboardState());
                        InputSystem.Update();
                        Assert.AreEqual(down,keyboard.eKey.isPressed,"keyboard state");
                        if (elapsed) typeof(Withdrawal).GetField("start",Private).SetValue(hold,Time.unscaledTime-.41f);
                        if (inStash) screen.Tick(keyboard,mouse,point);
                        else
                        {
                            var command=InventoryInput.Read(keyboard,false);
                            if (hold.Tick(grid,index,ref command,keyboard,mouse,false,actions,message=>Assert.Fail(message))) return;
                            if (command==InventoryCommand.Transfer) actions.Primary(grid,index,out _);
                            if (command==InventoryCommand.Combine) actions.Combine(grid,index,out _);
                        }
                    }
                    Tick(true); Tick(false);
                    Assert.AreEqual(10,bullets.Quantity,"Full magazine must not split a stack.");
                    Assert.AreEqual(0,sounds);
                    mag.extraIds.Clear();
                    Tick(true);
                    Assert.AreEqual(10,bullets.Quantity);
                    Tick(true,true); Tick(true,true); Tick(false);
                    Assert.AreEqual(8,bullets.Quantity,$"stash={inStash} sounds={sounds} rounds={mag.Rounds} selected={Read<int>(screen,"selected")}");
                    Assert.AreEqual(0,mag.Rounds);
                    Assert.AreEqual(2,sounds);
                    // Combine the last single into the largest pile without touching the empty magazine.
                    index=pack.Count-1;
                    point=StashScreen.Slot(pack,pack[index]).center;
                    Tick(true,shift:true); Tick(false);
                    Assert.AreEqual(9,bullets.Quantity);
                    Assert.AreEqual(0,mag.Rounds);
                    Assert.AreEqual(3,sounds);
                    index=4;
                    point=StashScreen.Slot(pack,pack[index]).center;
                    Tick(true); Tick(false);
                    Assert.AreEqual(9,mag.Rounds);
                    Assert.AreEqual(4,sounds);
                    screen.Close();
                    foreach (var tool in new[]{ItemDefinition.Lockpick,ItemDefinition.ZipTie,ItemDefinition.Ibuprofen,ItemDefinition.Adrenaline})
                    {
                        grid=inStash ? data.stash : pack;
                        if (inStash) Assert.IsTrue(pack.QuickTransfer(pack.SmallestStack(tool),grid));
                        index=grid.SmallestStack(tool);
                        Assert.GreaterOrEqual(index,0);
                        var stack=grid.ItemAt(index);
                        screen.Show(data);
                        point=inStash ? StashScreen.Slot(grid,grid[index]).center : Vector2.zero;
                        int before=sounds;
                        Tick(true); Tick(false);
                        Assert.AreEqual(before,sounds);
                        Tick(true); Tick(true,true); Tick(false);
                        Assert.AreEqual(4,stack.Quantity);
                        var destination=grid.ItemAt(grid.Count-1);
                        Assert.AreEqual(1,destination.Quantity);
                        Tick(true); Tick(false);
                        Assert.AreEqual(5,destination.Quantity);
                        Assert.AreSame(destination,grid.ItemAt(grid.Count-1));
                        Assert.AreEqual(before+2,sounds);
                        screen.Close();
                    }
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
            }
        }

        [UnityTest]
        public IEnumerator RoyalePanelDisarmsEveryCaseButLeavesSafeCountdownRunning()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Royale;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                Physics.SyncTransforms();
                var shop=Object.FindAnyObjectByType<Store>();
                var player=shop.GetComponentInParent<CharacterController>();
                var panel=Read<BoxCollider>(shop,"glassPanel");
                var ray=new Ray(panel.bounds.center+Vector3.left,Vector3.right);
                void CheckLights(bool armed)
                {
                    var devices=Read<System.Collections.Generic.List<Transform>>(shop,"glassDevices");
                    Assert.AreEqual(15,devices.Count);
                    foreach (var device in devices)
                    {
                        Assert.AreEqual(armed,device.Find("Armed").GetComponent<Renderer>().enabled);
                        Assert.AreEqual(!armed,device.Find("Disarmed").GetComponent<Renderer>().enabled);
                    }
                }
                Assert.AreEqual(Store.OfficeTarget.GlassPanel,shop.UpdateOffice(ray,true,0,player));
                CheckLights(true);
                Invoke(shop,"TriggerAlarm",Vector3.one);
                Invoke(shop,"AdvanceAlarm",3f);
                shop.UpdateOffice(ray,false,0,player,dangerPressed:true);
                CheckLights(false);
                foreach (float x in new[]{2.48f,-2.48f})
                {
                    var smash=new Ray(new Vector3(x,1.9f,-2.6f),Vector3.down);
                    Assert.AreEqual(Store.OfficeTarget.Glass,shop.UpdateOffice(smash,false,0,player,true));
                }
                Invoke(shop,"AdvanceAlarm",6.9f);
                Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                Assert.IsNull(Read<AudioSource>(shop,"alarmSound"));
                Invoke(shop,"AdvanceAlarm",.2f);
                Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                shop=Object.FindAnyObjectByType<Store>();
                CheckLights(true);
            }
            finally { GameSession.Selected=previous; }
        }

        [UnityTest]
        public IEnumerator RoyaleWorkersHideAndGlassProtectsTheTray()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Royale;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                Assert.IsTrue(shop.Royale && shop.Ready && shop.HasRegister);
                var trays=Read<System.Collections.Generic.Dictionary<Collider,Store.Tray>>(shop,"trays");
                Assert.True(System.Linq.Enumerable.Any(trays.Values,
                    t=>t.Pieces.Exists(p=>p.item.definitionId==Barter.Ring)));
                Assert.AreEqual(5,shop.Witnesses.Length);
                foreach (var i in new[]{0,1})
                {
                    var worker=shop.Witnesses[i];
                    Assert.IsTrue(worker.Actor.JewelryWorker);
                    worker.Surrender(0);
                    Assert.AreEqual(Store.WitnessActivity.Surrendered,worker.Activity);
                }
                Assert.IsFalse(shop.Directed || shop.DrawerOpened);
                Physics.SyncTransforms();
                var player=shop.GetComponentInParent<CharacterController>();
                var ray=new Ray(new Vector3(2.48f,1.9f,-2.6f),Vector3.down);
                Assert.AreEqual(Store.OfficeTarget.Glass,shop.UpdateOffice(ray,false,0,player));
                Assert.AreEqual(Store.OfficeTarget.Glass,shop.UpdateOffice(ray,true,0,player));
                Assert.AreEqual(Store.OfficeTarget.Glass,shop.UpdateOffice(ray,false,0,player,dangerPressed:true));
                Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
                Assert.IsFalse(Read<bool>(shop,"alarmTriggered"));
                Assert.AreEqual("BuildingAlarm",Read<AudioSource>(shop,"alarmSound").clip.name);
                Assert.AreEqual(Store.OfficeTarget.Jewelry,shop.UpdateOffice(ray,false,0,player));
                var tray=shop.TargetTray;
                Assert.IsTrue(tray.Loop.loop && tray.Loop.clip);
                var original=tray.Current;
                int potential=shop.PotentialLoot;
                Assert.AreEqual(Jewelry.Price(tray.Next),tray.Amount);
                var bag=new Backpack();
                var full=new Backpack();
                for (int i=0;i<full.Width*full.Height-1;i++) Assert.IsTrue(full.Pack());
                Assert.True(full.Receive(ItemInstance.Create(ItemDefinition.Lockpick)));
                Assert.IsFalse(tray.Take(full));
                Assert.AreSame(original,tray.Current);
                Assert.IsTrue(tray.Take(bag));
                Assert.IsFalse(tray.Take(bag));
                Assert.AreEqual(original.item.uuid,bag.ItemAt(0).uuid);
                Assert.AreEqual(original.item.Worth,bag.LootValue);
                Assert.False(original.model.gameObject.activeSelf);
                Assert.AreEqual(0,bag.Value);
                Assert.AreEqual(14,trays.Count);
                int actual=original.item.Worth;
                var pieceIds=new System.Collections.Generic.HashSet<string> {original.item.uuid};
                foreach (var pair in trays)
                {
                    var display=pair.Value;
                    foreach (var jewel in display.Pieces)
                    {
                        Assert.IsTrue(pieceIds.Add(jewel.item.uuid));
                        Assert.AreEqual("Display "+jewel.item.definitionId,jewel.model.name);
                        Assert.IsTrue(jewel.model.gameObject.activeInHierarchy);
                        var bounds=jewel.model.GetComponentInChildren<Renderer>().bounds;
                        Assert.Greater(bounds.size.magnitude,.02f);
                        Assert.Less(bounds.size.magnitude,.47f);
                        var area=pair.Key.bounds;
                        Assert.That(bounds.center.x,Is.InRange(area.min.x,area.max.x));
                        Assert.That(bounds.center.z,Is.InRange(area.min.z,area.max.z));
                        display.Aim(new Ray(bounds.center+Vector3.up,Vector3.down));
                        Assert.AreSame(jewel,display.Current);
                        actual+=jewel.item.Worth;
                    }
                }
                Assert.AreEqual(66,pieceIds.Count);
                Assert.AreEqual(potential-2000,actual);
                Assert.IsTrue(bag.Receive(ItemInstance.Create("jewel_case")));
                Assert.IsTrue(bag.MoveToDuffle(0));
                foreach (var t in trays.Values)
                    while (t.Next!=null) Assert.IsTrue(t.Take(bag));
                Assert.AreEqual(1,bag.Count);
                Assert.AreEqual(66,bag.ItemAt(0).contents.Count);
                CollectionAssert.AreEquivalent(pieceIds,bag.ItemAt(0).cashIds);
                Assert.AreEqual(potential-2000,bag.LootValue);
                Assert.IsTrue(bag.Move(0,Vector2Int.zero,false));
                Assert.IsTrue(bag.Receive(ItemInstance.Create("duffle_standard")));
                foreach (var source in new[]{shop.Budget.register,shop.Budget.safe})
                    for (int i=0;i<source.count;i++)
                        Assert.IsTrue(bag.Receive(ItemInstance.Loot(ItemDefinition.Cash,source.ValueAt(i))));
                Assert.AreEqual(potential,shop.PotentialLoot);
                Assert.AreEqual(shop.PotentialLoot,bag.LootValue);
                Assert.AreEqual("S",new JobGrade(bag.LootValue,shop.PotentialLoot).Letter);
                var career=GameSaveData.NewCareer();
                career.CompleteJob(JobOutcome.Escaped,bag,null);
                Assert.AreEqual(0,new FenceMarket(career).Pieces);
                var storage=career.inventory.stash;
                for(int i=0;i<3;i++) Assert.True(storage.Receive(ItemInstance.Create("duffle_standard")));
                Assert.True(bag.QuickTransfer(0,storage));
                var restored=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(career));
                Assert.True(SaveValidator.Valid(restored));
                var quote=new FenceMarket(restored);
                Assert.AreEqual(66,quote.Pieces);
                int soldValue=0,paid=0;
                while(quote.Pieces>0)
                {
                    quote.Select(0,quote.Selected.Count);
                    soldValue+=quote.Value;
                    paid+=quote.Payout;
                    Assert.IsTrue(quote.Sell(restored));
                    quote=new FenceMarket(restored);
                }
                Assert.AreEqual(actual,soldValue);
                Assert.AreEqual(paid,restored.inventory.stash.Value);
                Assert.AreEqual(0,new FenceMarket(restored).Pieces);
                Assert.True(SaveValidator.Valid(restored));
                Assert.AreEqual(2000,restored.inventory.pack.Value);
                Assert.AreEqual(Store.OfficeTarget.PickDoor,shop.UpdateOffice(
                    new Ray(new Vector3(6.07f,1,4.5f),Vector3.forward),false,0,player));
                var staffPuzzle=shop.Puzzle(Store.OfficeTarget.PickDoor);
                Assert.AreEqual(Store.OfficeTarget.PickDoor,shop.UpdateOffice(
                    new Ray(new Vector3(-1.82f,1,4.5f),Vector3.forward),false,0,player));
                Assert.AreNotSame(staffPuzzle,shop.Puzzle(Store.OfficeTarget.PickDoor));
                Assert.AreEqual(Store.OfficeTarget.PickSafe,shop.UpdateOffice(
                    new Ray(new Vector3(7.12f,.76f,9.1f),Vector3.forward),false,0,player));
                // A second case cannot raise a fresh report after the response ends.
                shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
                shop.Dispatch.UpdatePursuit(true,false,false,6);
                Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                var otherCase=new Ray(new Vector3(-2.48f,1.9f,-2.6f),Vector3.down);
                Assert.AreEqual(Store.OfficeTarget.Glass,shop.UpdateOffice(otherCase,false,0,player,true));
                Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                Invoke(shop,"TriggerAlarm",new Vector3(7.12f,1,10));
                Invoke(shop,"AdvanceAlarm",10.1f);
                Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
                shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds-2);
                Invoke(shop,"AdvancePolice",.1f);
                var map=Read<PursuitMap>(shop,"map");
                var goal=new Vector3(6.07f,0,4.4f);
                var point=new Vector3(0,0,-7.8f);
                for (int i=0;i<30 && point!=goal;i++) point=map.Next(point,goal);
                Assert.AreEqual(goal,point);
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var retry=Object.FindAnyObjectByType<Store>();
                Assert.IsTrue(retry.Royale);
                Assert.AreEqual(Crime.None,retry.Dispatch.Heat);
                Physics.SyncTransforms();
                Assert.AreEqual(Store.OfficeTarget.Glass,retry.UpdateOffice(ray,false,0,retry.GetComponentInParent<CharacterController>()));
            }
            finally { GameSession.Selected=previous; }
        }

        [UnityTest]
        public IEnumerator MarketKeepsLootAndRoutesAroundTheLockedOffice()
        {
            if (Application.productName!="RobAndRepeatRegression")
                Assert.Ignore("Use make test-play to isolate career files.");
            bool previous=GameSession.MarketSelected;
            try
            {
                GameSession.MarketSelected=true;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                Assert.IsTrue(shop.Market && shop.Ready && shop.HasRegister);
                Assert.AreEqual(4,shop.Witnesses.Length);
                Assert.AreEqual(2400,shop.PotentialLoot);
                Assert.AreEqual(8,Read<Transform[]>(shop,"safeBundles").Length);
                Physics.SyncTransforms();
                var door=Read<BoxCollider>(shop,"staffDoor");
                var safe=Read<BoxCollider>(shop,"safeDoor");
                var player=shop.GetComponentInParent<CharacterController>();
                Assert.AreEqual(Store.OfficeTarget.PickDoor,shop.UpdateOffice(
                    new Ray(door.bounds.center-Vector3.forward,Vector3.forward),false,0,player));
                Assert.AreEqual(Store.OfficeTarget.PickSafe,shop.UpdateOffice(
                    new Ray(safe.bounds.center-Vector3.forward,Vector3.forward),false,0,player));
                var map=new PursuitMap(new EightTwelveLayout().Grid,Read<Transform>(shop,"root"),
                    door,safe,shop.Witnesses,shop.patrol);
                foreach (var goal in new[]{new Vector3(7.1f,0,6.5f),new Vector3(.42f,0,8.25f),
                    new Vector3(3.8f,0,8.25f),new Vector3(6.35f,0,.3f)})
                {
                    var point=new Vector3(0,0,-7.8f);
                    for (int i=0;i<30 && point!=goal;i++) point=map.Next(point,goal);
                    Assert.AreEqual(goal,point);
                }
            }
            finally { GameSession.MarketSelected=previous; }
        }

        [UnityTest]
        public IEnumerator PatrolContainsBeforeEnteringAfterStandoff()
        {
            if (Application.productName!="RobAndRepeatRegression")
                Assert.Ignore("Use make test-play to isolate career files and input devices.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            var dispatch=Read<PoliceDispatch>(shop,"Dispatch");
            var team=Read<System.Array>(shop,"patrol");
            Transform Pivot(int i)=>Read<Transform>(team.GetValue(i),"Pivot");
            void Move(Vector3 point)
            {
                player.enabled=false;
                player.transform.position=point;
                player.enabled=true;
                Physics.SyncTransforms();
            }
            void Step(int frames)
            {
                for (int i=0;i<frames;i++)
                {
                    Physics.SyncTransforms();
                    Invoke(shop,"AdvancePolice",1f/60);
                }
            }

            Move(new Vector3(-7,.01f,6));
            Invoke(shop,"ReportCrime",Crime.Robbery);
            dispatch.Advance(PoliceDispatch.ResponseSeconds-Store.Officer.ApproachSeconds);
            Step(181);
            var a=Pivot(0).position;
            var b=Pivot(1).position;
            Assert.IsTrue(Pivot(0).gameObject.activeSelf && Pivot(1).gameObject.activeSelf);
            Assert.Greater(Vector3.Distance(a,b),.55f);
            Step(90);
            Assert.Greater(Vector3.Distance(a,Pivot(0).position)+Vector3.Distance(b,Pivot(1).position),.5f);
            // Isolate the doorway test from the randomized entry routes.
            foreach(var officer in shop.patrol) officer.Vision.ResetSight();

            // Recreate a pursuit from the street into the shop with both cops on scene.
            Move(new Vector3(0,.01f,1.4f));
            for(int i=0;i<2;i++)
            {
                Pivot(i).SetPositionAndRotation(new Vector3(i==0?-.25f:1.4f,0,-6.2f),Quaternion.identity);
                Read<ActorVision>(team.GetValue(i),"Vision").Confirm(0);
            }
            Step(165);
            Assert.True(shop.HoldingEntrance);
            for(int i=0;i<2;i++) Assert.False(shop.Inside(Pivot(i).position));
            Step((int)(Store.StandoffSeconds*60));
            Assert.False(shop.HoldingEntrance);
            for(int i=0;i<2;i++)
                Assert.Greater(Pivot(i).position.z,-4.7f,$"Cop {i} failed to enter at {Pivot(i).position}");

            // Solid cop colliders must not obstruct their own arrest ray.
            Step(210);
            Assert.IsTrue(Read<ArrestMeter>(shop,"Arrest").Busted,"Cops must still complete arrests indoors");

            // Exercise CharacterController.Move against every live role on clear pavement.
            void CheckBody(BoxCollider body)
            {
                Assert.IsFalse(body.isTrigger);
                // A glancing approach can slide along the box but must never enter it.
                body.transform.rotation=Quaternion.Euler(0,35,0);
                Physics.SyncTransforms();
                body.transform.position+=new Vector3(0,1,-9)-body.bounds.center;
                Move(new Vector3(0,.01f,-10.7f));
                for(int frame=0;frame<40;frame++)
                {
                    player.Move(Vector3.forward*.09f);
                    var center=player.bounds.center;
                    Assert.Greater(Vector3.Distance(center,body.ClosestPoint(center)),.14f,body.name);
                }
                // Align the broad face with the approach so the controller cannot slide around a corner.
                body.transform.rotation=Quaternion.identity;
                Physics.SyncTransforms();
                body.transform.position+=new Vector3(0,1,-9)-body.bounds.center;
                Move(new Vector3(0,.01f,-10.7f));
                for(int frame=0;frame<40;frame++) player.Move(Vector3.forward*.09f);
                Assert.Less(player.transform.position.z,-9.25f,body.name);
                body.enabled=false;
            }
            foreach(var officer in team) CheckBody(Read<BoxCollider>(officer,"Body"));
            foreach(var witness in Read<System.Array>(shop,"Witnesses")) CheckBody(Read<BoxCollider>(witness,"Body"));
        }

        [UnityTest]
        public IEnumerator DamageAndCoverPreserveContinuousArrestContact()
        {
            if (Application.productName!="RobAndRepeatRegression")
                Assert.Ignore("Use make test-play to isolate career files and input devices.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            var team=Read<System.Array>(shop,"patrol");
            var meter=Read<ArrestMeter>(shop,"Arrest");
            var dispatch=Read<PoliceDispatch>(shop,"Dispatch");
            player.enabled=false;
            player.transform.position=new Vector3(0,.01f,-9);
            player.enabled=true;
            Invoke(shop,"ReportCrime",Crime.Robbery);
            dispatch.Advance(PoliceDispatch.ResponseSeconds);
            Transform Pivot(int i)=>Read<Transform>(team.GetValue(i),"Pivot");
            for(int i=0;i<2;i++)
            {
                var cop=team.GetValue(i);
                cop.GetType().GetField("elapsed",Private).SetValue(cop,4f);
                Pivot(i).gameObject.SetActive(true);
                Pivot(i).SetPositionAndRotation(new Vector3(i==0?-1:1,0,-9),Quaternion.identity);
            }
            void Step()
            {
                Physics.SyncTransforms();
                Invoke(shop,"AdvancePolice",.02f);
            }
            Step();
            Assert.AreEqual(.01f,meter.Progress,.0001f,"Contact works before either cop faces the player");
            for(int i=0;i<25;i++) Step();
            float both=meter.Progress;
            Assert.AreEqual(.26f,both,.001f);
            var origin=player.bounds.center;
            // Isolate contact interruption. A reported attack now escalates the entire team.
            shop.patrol[0].Health.Hit(StrikeKind.Bullet,false,false);
            Assert.AreEqual(both,meter.Progress,.001f);
            Step();
            Assert.AreEqual(both+.01f,meter.Progress,.001f);
            var wall=new GameObject("Contact obstruction").AddComponent<BoxCollider>();
            wall.transform.position=Vector3.Lerp(origin,Pivot(1).position+Vector3.up,.5f);
            wall.size=new Vector3(.05f,3,1);
            Step();
            Assert.AreEqual(both+.02f,meter.Progress,.001f,"Another officer still has contact");
            wall.enabled=false;
            Step();
            var health=(ActorHealth)team.GetValue(0).GetType().GetProperty("Health",Private).GetValue(team.GetValue(0));
            health.Hit(StrikeKind.Stab,true,false);
            Assert.AreEqual(both+.03f,meter.Progress,.001f);
            Object.Destroy(wall.gameObject);
        }

        [UnityTest]
        public IEnumerator TaserChecksCoverDodgeCooldownAndRecovery()
        {
            if (Application.productName!="RobAndRepeatRegression")
                Assert.Ignore("Use make test-play to isolate career files and input devices.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            var team=Read<System.Array>(shop,"patrol");
            var cop=team.GetValue(0);
            var pivot=Read<Transform>(cop,"Pivot");
            var vision=Read<ActorVision>(cop,"Vision");
            var shot=Read<Taser>(shop,"Taser");
            var status=Read<PlayerStatus>(shop,"Status");
            var dispatch=Read<PoliceDispatch>(shop,"Dispatch");
            void Move(float x)
            {
                player.enabled=false;
                player.transform.position=new Vector3(x,.01f,-10.8f);
                player.enabled=true;
                Physics.SyncTransforms();
            }
            void Tick(float dt) => Invoke(shop,"AdvanceTaser",true,dt);
            Move(-1.35f);
            Invoke(shop,"ReportCrime",Crime.Robbery);
            dispatch.Advance(PoliceDispatch.ResponseSeconds);
            cop.GetType().GetField("elapsed",Private).SetValue(cop,4f);
            pivot.gameObject.SetActive(true);
            pivot.SetPositionAndRotation(new Vector3(-1.35f,0,-6.25f),Quaternion.Euler(0,180,0));
            vision.Confirm(0);
            Physics.SyncTransforms();
            Invoke(shop,"AdvancePolice",.02f);
            Assert.AreEqual(0,shot.Owner);
            Tick(.5f);
            var cover=new GameObject("Test cover").AddComponent<BoxCollider>();
            cover.transform.position=new Vector3(-1.35f,1,-8);
            Physics.SyncTransforms();
            Tick(.2f);
            Assert.AreEqual(0,shot.Owner,"Cover must not restart a charge");
            Tick(.51f);
            Assert.IsFalse(status.Stunned);
            Assert.AreEqual(-1,shot.Owner);
            cover.enabled=false;
            for (int i=0;i<60;i++) Tick(1f/60);
            Assert.AreEqual(-1,shot.Owner,"A blocked shot must recharge");
            Tick(4.1f);
            Tick(.9f);
            Assert.IsTrue(shot.Committed);
            Move(-.25f);
            Tick(.32f);
            Assert.IsFalse(status.Stunned);
            Assert.AreEqual(5,Read<float>(cop,"Recharge"));
            Move(-1.35f);
            Tick(4.9f);
            Assert.AreEqual(-1,shot.Owner);
            Tick(.2f);
            Assert.AreEqual(0,shot.Owner);
            Tick(.9f);
            cover.enabled=true;
            Physics.SyncTransforms();
            Tick(.32f);
            Assert.IsFalse(status.Stunned,"Cover must intercept a committed shot");
            cover.enabled=false;
            Tick(5.1f);
            var controller=shop.GetComponent<Robbery>();
            var bag=Read<Backpack>(controller,"bag");
            int picks=bag.PickCount;
            typeof(Robbery).GetField("activeLock",Private).SetValue(controller,LockPuzzle.Roll());
            typeof(Robbery).GetField("elapsed",Private).SetValue(controller,.4f);
            typeof(Robbery).GetField("tieElapsed",Private).SetValue(controller,.8f);
            for (int i=0;i<60;i++) Invoke(controller,"AdvanceEncounter",1f/60);
            Assert.AreEqual(0,shot.Owner);
            Assert.Greater(Read<ArrestMeter>(shop,"Arrest").Progress,0,"The shooter closes into arrest range during windup");
            for (int i=0;i<14;i++) Invoke(controller,"AdvanceEncounter",1f/60);
            Assert.IsTrue(status.Stunned);
            Assert.IsNull(Read<LockPuzzle>(controller,"activeLock"));
            Assert.AreEqual(picks,bag.PickCount);
            Assert.Zero(Read<float>(controller,"elapsed"));
            Assert.Zero(Read<float>(controller,"tieElapsed"));
            var loop=Read<AudioSource>(shop,"crackle");
            Assert.IsTrue(loop.loop);
            Assert.AreEqual(Read<AudioSource>(shop,"charge").volume*.2f,loop.volume,.001f);
            Tick(2.1f);
            Assert.IsFalse(status.Stunned);
            Assert.IsFalse(loop.isPlaying);
            Assert.IsFalse(status.Vulnerable);
            pivot.position=new Vector3(-1.35f,0,-6.25f);
            Physics.SyncTransforms();
            Tick(3);
            Assert.IsTrue(status.Vulnerable);
            Assert.AreEqual(0,shot.Owner);
            var second=team.GetValue(1);
            var partner=Read<Transform>(second,"Pivot");
            second.GetType().GetField("elapsed",Private).SetValue(second,4f);
            partner.gameObject.SetActive(true);
            partner.SetPositionAndRotation(new Vector3(-1.35f,0,-8f),Quaternion.Euler(0,180,0));
            Read<ActorVision>(second,"Vision").Confirm(0);
            Physics.SyncTransforms();
            Tick(.01f);
            Assert.AreEqual(0,shot.Owner,"A partner crossing the firing line must not steal the charge");
            Tick(1.21f);
            Assert.IsFalse(status.Stunned,"The partner blocks the discharge");
            partner.position=new Vector3(-3,0,-6.25f);
            Tick(5.1f);
            Physics.SyncTransforms();
            Invoke(shop,"AdvancePolice",.01f);
            Assert.AreEqual(0,shot.Owner);
            var health=(ActorHealth)cop.GetType().GetProperty("Health",Private).GetValue(cop);
            health.Hit(StrikeKind.Bullet,false,true);
            Tick(.1f);
            Assert.AreEqual(-1,shot.Owner);
            Invoke(shop,"ReportCrime",Crime.Assault);
            Tick(1.6f);
            Invoke(shop,"AdvancePolice",.01f);
            Assert.AreEqual(-1,shot.Owner,"Heat 2 cancels tasers");
            Tick(1.21f);
            Assert.IsFalse(status.Stunned);
            Assert.AreEqual(0,shop.Arrest.Progress);
            Object.Destroy(cover.gameObject);
        }

        [UnityTest]
        public IEnumerator NewCareerReturnsFromInventoryAndHandlesRepeatDispatch()
        {
            if (Application.productName!="RobAndRepeatRegression")
                Assert.Ignore("Use make test-play to isolate career files and input devices.");

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu=Object.FindAnyObjectByType<Robbery>();
            Invoke(menu,"StartCareer",GameSaveData.NewCareer());
            double deadline=Time.realtimeSinceStartupAsDouble+15;
            while (SceneManager.GetActiveScene().name!="Garage" && Time.realtimeSinceStartupAsDouble<deadline)
                yield return null;
            Assert.AreEqual("Garage",SceneManager.GetActiveScene().name);
            yield return null;
            var garage=Object.FindAnyObjectByType<Robbery>();
            var background=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            // The batch Editor has no focused Game view or reliable cursor capture.
            // Exercise the same input path after the focus and rendering gates.
            void Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                InputSystem.Update();
                Assert.IsTrue(keyboard[key].wasPressedThisFrame,"No keyboard event for "+key);
                Invoke(garage,"HandleInput",keyboard,mouse);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.Update();
            }
            try
            {
                Press(Key.Tab);
                Assert.AreEqual("Backpack",Read<object>(garage,"mode").ToString());
                Assert.AreEqual(0,Time.timeScale);
                var view=Read<WeaponView>(garage,"weapons");
                var career=Read<GameSaveData>(garage,"career");
                var original=JsonUtility.ToJson(career.inventory);
                var first=new Vector2(-510,-90);
                var second=new Vector2(-510,170);
                void Pointer(Vector2 position,bool down)
                {
                    typeof(Robbery).GetField("menuPointer",Private).SetValue(garage,position);
                    InputSystem.QueueStateEvent(mouse,down ? new MouseState().WithButton(MouseButton.Left) : new MouseState());
                    InputSystem.Update();
                    Invoke(garage,"HandleInput",keyboard,mouse);
                }
                Pointer(first,true); Pointer(new Vector2(-210,-110),false);
                Assert.AreEqual(ItemDefinition.Knife,career.slot1.definitionId);
                Pointer(second,true); Press(Key.Escape); Pointer(first,false);
                Assert.AreEqual(ItemDefinition.Knife,career.slot1.definitionId);
                Pointer(first,true); Pointer(second,false);
                Assert.AreEqual(ItemDefinition.Pistol,career.slot1.definitionId);
                Assert.AreEqual(WeaponType.Pistol,view.Loadout.Items[0].Type);
                Assert.AreEqual(WeaponType.Fists,view.SelectedSlot);
                Assert.AreEqual(original,JsonUtility.ToJson(career.inventory));
                Pointer(Vector2.zero,false);
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));
                InputSystem.Update();
                Invoke(garage,"HandleInput",keyboard,mouse);
                Assert.AreEqual(-1,Read<int>(garage,"pendingDiscard"));
                InputSystem.QueueStateEvent(mouse,new MouseState());
                InputSystem.Update();
                Press(Key.Q);
                Assert.GreaterOrEqual(Read<int>(garage,"pendingDiscard"),0);
                Press(Key.Escape);
                Assert.AreEqual(-1,Read<int>(garage,"pendingDiscard"));
                Assert.AreEqual("Backpack",Read<object>(garage,"mode").ToString());
                Press(Key.Q);
                Press(Key.Tab);
                Assert.AreEqual(-1,Read<int>(garage,"pendingDiscard"));
                Assert.AreEqual("Playing",Read<object>(garage,"mode").ToString());
                Assert.AreEqual(1,Time.timeScale);
                Press(Key.Digit1);
                Assert.AreEqual(WeaponType.Pistol,view.SelectedSlot);
                Press(Key.Digit2);
                Assert.AreEqual(WeaponType.Knife,view.SelectedSlot);
                Press(Key.Digit3);
                Assert.AreEqual(WeaponType.Fists,view.SelectedSlot);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
#endif
                Time.timeScale=1;
            }

            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            Assert.IsTrue(shop);
            var dispatch=Read<PoliceDispatch>(shop,"Dispatch");
            var team=Read<System.Array>(shop,"patrol");
            Transform Pivot(int index)=>Read<Transform>(team.GetValue(index),"Pivot");
            void Step(int frames)
            {
                for (int i=0;i<frames;i++) Invoke(shop,"AdvancePolice",1f/60);
            }

            // Run fixed steps between rendered frames to isolate cop vision from player input.
            shop.transform.position=new Vector3(0,1.62f,-2.6f);
            Physics.SyncTransforms();
            Invoke(shop,"ReportCrime",Crime.Assault);
            dispatch.Advance(PoliceDispatch.ResponseSeconds-Store.Officer.ApproachSeconds);
            Step(181);
            Pivot(1).SetPositionAndRotation(new Vector3(0,0,-6.2f),Quaternion.identity);
            Physics.SyncTransforms();
            Step(65);
            Assert.True(shop.HoldingEntrance);
            // An exit witnessed by the perimeter team starts the street pursuit.
            shop.transform.position=new Vector3(0,1.62f,-5.25f);
            Pivot(1).SetPositionAndRotation(new Vector3(0,0,-8.4f),Quaternion.identity);
            Physics.SyncTransforms();
            Step(65);
            Assert.False(shop.HoldingEntrance);
            Assert.IsTrue(dispatch.Pursued);
            var fallen=team.GetValue(0);
            var health=(ActorHealth)fallen.GetType().GetProperty("Health",Private).GetValue(fallen);
            health.Hit(StrikeKind.Bullet,false,true);
            Read<BoxCollider>(fallen,"Body").enabled=false;
            shop.transform.position=new Vector3(-7,1.62f,2);
            Physics.SyncTransforms();
            // Let residual gunshot suspicion expire before counting uninterrupted cooling.
            Step(180);
            Invoke(shop,"CoolDown",true,false,false,14f);
            Step(2);
            Assert.AreEqual(Crime.None,dispatch.Heat);
            Assert.AreSame(fallen,team.GetValue(0));
            Assert.IsTrue(Pivot(1).gameObject.activeSelf);
            var survivor=shop.patrol[1];
            Assert.IsFalse(survivor.Vision.Confirmed);
            shop.transform.position=Pivot(1).position+Vector3.up*1.62f+Vector3.right;
            Physics.SyncTransforms();
            Step(90);
            Assert.AreEqual(Crime.None,dispatch.Heat);
            Assert.Zero(shop.Arrest.Progress);
            Assert.AreEqual(-1,shop.Taser.Owner);
            Assert.AreEqual(Store.Duty.Patrol,survivor.Assignment);
            Invoke(shop,"ReportCrime",Crime.Robbery);
            Assert.IsTrue(dispatch.OnScene);
            Assert.AreSame(survivor,shop.patrol[1]);
            Assert.IsTrue(shop.patrol[0].Health.Dead);
        }
    }
}
