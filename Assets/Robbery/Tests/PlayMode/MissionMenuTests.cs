using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public class MissionMenuTests : DesktopInputTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        static void Select(Robbery game,string method,string field,string value)
        {
            var type=typeof(Robbery).GetField(field,Private).FieldType;
            typeof(Robbery).GetMethod(method,Private).Invoke(game,new[]{System.Enum.Parse(type,value)});
        }

        [UnityTest]
        public IEnumerator NorthOpensMissionsAndReturnsToPauseFocus()
        {
            if(Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            var previous=GameSession.Current;
            var job=GameSession.Selected;
            var random=Random.state;
            var input=InputSystem.settings;
            var background=input.backgroundBehavior;
            input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editor=input.editorInputBehaviorInPlayMode;
            input.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            Gamepad pad=null;
            try
            {
                foreach(bool garage in new[]{true,false})
                {
                    GameSession.Reattach(GameSaveData.NewCareer());
                    GameSession.Selected=GameSession.Job.MissionBend;
                    yield return SceneManager.LoadSceneAsync(garage?"Garage":"Prototype");
                    yield return null;
                    var game=Object.FindAnyObjectByType<Robbery>();
                    object Read(string field)=>typeof(Robbery).GetField(field,Private).GetValue(game);
                    ((JobTravel)Read("travel")).Release();
                    void Tick(GamepadState state=default)
                    {
                        InputSystem.QueueStateEvent(pad,state);
                        InputSystem.Update();
                        Pad.Poll(keyboard,mouse,true);
                        typeof(Robbery).GetMethod("HandleInput",Private).Invoke(game,new object[]{keyboard,mouse});
                    }
                    void Press(GamepadButton button) { Tick(new GamepadState(button)); Tick(); }
                    foreach(bool sony in new[]{true,false})
                    {
                        pad=sony?InputSystem.AddDevice<DualShockGamepad>():InputSystem.AddDevice<XInputController>();
                        Pad.Begin();
                        Tick();
                        Press(GamepadButton.Start);
                        Press(GamepadButton.DpadDown);
                        Press(GamepadButton.DpadDown);
                        Assert.AreEqual(2,Read("menuIndex"),"Settings focused");
                        var north=new GamepadState(GamepadButton.North);
                        Tick(north);
                        Assert.True((bool)Read("journal"),pad.layout);
                        Assert.AreEqual("Missions",Read("section").ToString());
                        Tick(north);
                        Tick();
                        Assert.AreEqual(0,Read("jobIndex"),"Opening or holding north must not turn the page");
                        Press(GamepadButton.North);
                        Assert.AreEqual(7,Read("jobIndex"),"A fresh press still pages");
                        Press(GamepadButton.East);
                        Assert.False((bool)Read("journal"));
                        Assert.AreEqual("Pause",Read("mode").ToString());
                        Assert.Zero(Time.timeScale);
                        Assert.AreEqual(2,Read("menuIndex"));
                        Press(GamepadButton.South);
                        Press(GamepadButton.North);
                        Assert.True((bool)Read("settingsMenu"));
                        Assert.False((bool)Read("journal"));
                        Press(GamepadButton.East);
                        if(garage)
                        {
                            Press(GamepadButton.North);
                            Press(GamepadButton.LeftShoulder);
                            Press(GamepadButton.LeftShoulder);
                            Press(GamepadButton.West);
                            Assert.AreEqual("Stash",Read("mode").ToString());
                            Press(GamepadButton.East);
                            Assert.AreEqual("Rewards",Read("section").ToString());
                            Press(GamepadButton.East);
                            Assert.AreEqual(2,Read("menuIndex"),"Rewards stash must preserve pause focus");
                        }
                        Press(GamepadButton.East);
                        Assert.AreEqual("Playing",Read("mode").ToString());
                        InputSystem.RemoveDevice(pad);
                    }
                }
            }
            finally
            {
                if(pad!=null && pad.added) InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                Pad.Begin();
                input.backgroundBehavior=background;
#if UNITY_EDITOR
                input.editorInputBehaviorInPlayMode=editor;
#endif
                GameSession.Selected=job;
                GameSession.Reattach(previous);
                Random.state=random;
                Time.timeScale=1;
            }
        }

        [UnityTest]
        public IEnumerator GaragePromptsStayUsableDuringSmallAimAndReachChanges()
        {
            if(Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            var previous=GameSession.Current;
            var random=Random.state;
            GameSession.Reattach(GameSaveData.NewCareer());
            BoxCollider obstruction=null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Garage");
                yield return null;
                obstruction=new GameObject("Interaction test cover").AddComponent<BoxCollider>();
                obstruction.enabled=false;
                var game=Object.FindAnyObjectByType<Robbery>();
                var garage=Object.FindAnyObjectByType<Garage>();
                var camera=game.transform;
                var tick=typeof(Robbery).GetMethod("TickGarage",Private);
                var prompt=typeof(Robbery).GetProperty("garagePrompt",Private);
                var mode=typeof(Robbery).GetField("mode",Private);
                void Tick(bool press=false)
                {
                    Physics.SyncTransforms();
                    tick.Invoke(game,new object[]{press});
                }
                foreach (var (field,away,label,screen) in new[]
                {
                    ("typewriter",Vector3.forward,"Save game","SaveGame"),
                    ("chest",Vector3.right,"Open stash","Stash"),
                    ("cabinet",Vector3.left,"View collection","Pause"),
                })
                {
                    var prop=(BoxCollider)typeof(Garage).GetField(field,Private).GetValue(garage);
                    var center=prop.bounds.center;
                    float depth=Vector3.Dot(prop.bounds.extents,new Vector3(Mathf.Abs(away.x),0,Mathf.Abs(away.z)));
                    camera.SetPositionAndRotation(center+away*(depth+1.45f),Quaternion.LookRotation(-away));
                    obstruction.enabled=false;
                    Tick();
                    Assert.AreEqual(label,prompt.GetValue(game));

                    camera.position=center+away*(depth+2.40f);
                    Tick();
                    Assert.AreEqual(label,prompt.GetValue(game),"Walking slightly past the reach limit");
                    camera.position=center+away*(depth+2.55f);
                    Tick();
                    Assert.IsNull(prompt.GetValue(game),"Walking beyond the retention margin");
                    camera.position=center+away*(depth+2.40f);
                    Tick();
                    Assert.IsNull(prompt.GetValue(game),"Fresh focus uses the normal range");

                    camera.position=center+away*(depth+1.45f);
                    Tick();
                    obstruction.enabled=true;
                    obstruction.size=Vector3.one*.03f;
                    for (int i=0;i<6;i++)
                    {
                        obstruction.transform.position=camera.position+camera.forward*.7f+
                            camera.right*(i%2==0 ? .08f : 0);
                        Tick();
                        Assert.AreEqual(label,prompt.GetValue(game),"The center ray alternates between the prop and a small obstruction");
                    }
                    obstruction.size=Vector3.one*.5f;
                    Tick(true);
                    Assert.IsNull(prompt.GetValue(game));
                    Assert.AreEqual("Playing",mode.GetValue(game).ToString());

                    obstruction.enabled=false;
                    Tick();
                    camera.rotation=Quaternion.LookRotation(away);
                    Tick();
                    Assert.IsNull(prompt.GetValue(game),"Looking away releases focus immediately");

                    camera.rotation=Quaternion.LookRotation(-away);
                    Tick();
                    obstruction.enabled=true;
                    obstruction.size=Vector3.one*.03f;
                    Tick(true);
                    Assert.AreEqual(screen,mode.GetValue(game).ToString(),"E activates the retained prop");
                    Select(game,"SetMode","mode","Playing");
                }
            }
            finally
            {
                if (obstruction) Object.Destroy(obstruction.gameObject);
                GameSession.Reattach(previous);
                Random.state=random;
                Time.timeScale=1;
            }
        }

        [UnityTest]
        public IEnumerator GarageCollectionAndPausedCareerViews()
        {
            if(Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            var random=Random.state;
            var previous=GameSession.Current;
            var data=GameSaveData.NewCareer();
            var c=data.progress;
            c.Award(Objective.Till);c.Award(Objective.Ledger);c.Award(Objective.Clean);
            GameSession.Reattach(data);
            try
            {
                yield return SceneManager.LoadSceneAsync("Garage");
                yield return null;
                var game=Object.FindAnyObjectByType<Robbery>();
                var garage=Object.FindAnyObjectByType<Garage>();
                var wall=GameObject.Find("Trophy wall");
                Assert.IsNotNull(wall);
                Assert.True(garage.IsCabinet(wall.GetComponent<Collider>()));
                Assert.AreEqual(3,wall.GetComponentsInChildren<MeshRenderer>().Length);
                c.displayed.Remove(Objective.Ledger);
                garage.SyncCollection(c);
                Assert.AreEqual(2,wall.GetComponentsInChildren<MeshRenderer>().Length);
                c.displayed.Add(Objective.Ledger);
                garage.SyncCollection(c);
                var input=InputSystem.settings;
                var background=input.backgroundBehavior;
                input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                var editor=input.editorInputBehaviorInPlayMode;
                input.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                var kb=InputSystem.AddDevice<Keyboard>();
                var mouse=InputSystem.AddDevice<Mouse>();
                var camera=game.transform;
                var position=camera.position;
                var rotation=camera.rotation;
                try
                {
                    camera.position=wall.GetComponent<Collider>().bounds.center-Vector3.right*1.5f;
                    camera.forward=Vector3.right;
                    Physics.SyncTransforms();
                    void Tick(KeyboardState keys,MouseState pointer)
                    {
                        InputSystem.QueueStateEvent(kb,keys);
                        InputSystem.QueueStateEvent(mouse,pointer);
                        InputSystem.Update();
                        typeof(Robbery).GetMethod("UpdatePauseMenu",Private).Invoke(game,new object[]{kb,mouse});
                    }
                    foreach(bool click in new[]{false,true})
                    {
                        typeof(Robbery).GetMethod("TickGarage",Private).Invoke(game,new object[]{true});
                        Assert.True((bool)typeof(Robbery).GetField("journal",Private).GetValue(game));
                        Assert.Zero(Time.timeScale);
                        if(click)
                        {
                            typeof(Robbery).GetField("menuPointer",Private).SetValue(game,new Vector2(550,-300));
                            Tick(default,new MouseState().WithButton(MouseButton.Left));
                            Tick(default,default);
                        }
                        else Tick(new KeyboardState(Key.Escape),default);
                        Assert.AreEqual("Playing",typeof(Robbery).GetField("mode",Private).GetValue(game).ToString());
                        Assert.AreEqual(1,Time.timeScale);
                    }
                }
                finally
                {
                    camera.SetPositionAndRotation(position,rotation);
                    InputSystem.RemoveDevice(kb);
                    InputSystem.RemoveDevice(mouse);
                    input.backgroundBehavior=background;
#if UNITY_EDITOR
                    input.editorInputBehaviorInPlayMode=editor;
#endif
                }
                Select(game,"SetMode","mode","Pause");
                var backdrop=(MenuBackdrop)typeof(Robbery).GetField("backdrop",Private).GetValue(game);
                backdrop.Release();
                foreach(string name in new[]{"Missions","Career","Milestones","Collection","Rewards","Requests"})
                {
                    Select(game,"OpenJournal","section",name);
                    Assert.AreEqual(0,Time.timeScale);
                    yield return null;
                    Assert.AreEqual(name,typeof(Robbery).GetField("section",Private).GetValue(game).ToString());
                }
                Select(game,"SetMode","mode","Playing");
            }
            finally { GameSession.Reattach(previous);Random.state=random;Time.timeScale=1; }
        }
    }
}
