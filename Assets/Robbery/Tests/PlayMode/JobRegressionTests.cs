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
    public sealed class JobRegressionTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        static T Read<T>(object owner,string field) =>
            (T)owner.GetType().GetField(field,Private).GetValue(owner);
        static void Invoke(object owner,string method,params object[] args) =>
            owner.GetType().GetMethod(method,Private).Invoke(owner,args);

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
                Press(Key.Q);
                Assert.GreaterOrEqual(Read<int>(garage,"pendingDiscard"),0);
                Press(Key.Escape);
                Assert.AreEqual(-1,Read<int>(garage,"pendingDiscard"));
                Press(Key.Tab);
                Assert.AreEqual("Playing",Read<object>(garage,"mode").ToString());
                Assert.AreEqual(1,Time.timeScale);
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
            dispatch.Advance(5);
            Step(245);
            Assert.IsTrue(dispatch.Pursued);
            var fallen=team.GetValue(0);
            var health=(ActorHealth)fallen.GetType().GetProperty("Health",Private).GetValue(fallen);
            health.Hit(StrikeKind.Bullet,false,true);
            Read<BoxCollider>(fallen,"Body").enabled=false;
            shop.transform.position=new Vector3(-7,1.62f,2);
            Physics.SyncTransforms();
            Step(190);
            Assert.AreEqual(Crime.None,dispatch.Heat);
            Assert.AreNotSame(fallen,team.GetValue(0));
            Assert.IsFalse(Pivot(1).gameObject.activeSelf);
            Invoke(shop,"ReportCrime",Crime.Robbery);
            Step(490);
            Assert.AreEqual(1,dispatch.Requested);
            Assert.IsTrue(Pivot(0).gameObject.activeSelf);
            Assert.IsFalse(Pivot(1).gameObject.activeSelf);
        }
    }
}
