using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public class MissionMenuTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        static void Select(Robbery game,string method,string field,string value)
        {
            var type=typeof(Robbery).GetField(field,Private).FieldType;
            typeof(Robbery).GetMethod(method,Private).Invoke(game,new[]{System.Enum.Parse(type,value)});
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
                foreach(string name in new[]{"Missions","Career","Milestones","Collection","Rewards"})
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
