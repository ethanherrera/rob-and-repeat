#if UNITY_EDITOR || DEBUG
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace RobAndRepeat.Tests
{
    public sealed class DeveloperConsoleTests
    {
        [UnityTest]
        public IEnumerator ConsoleRunsAcrossDistrictAndProtectsCareer()
        {
            if(Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            var previous=GameSession.Selected;
            var rng=Random.state;
            var old=GameSession.Current;
            var career=GameSaveData.NewCareer();
            try
            {
                GameSession.Reattach(career);
                GameSession.Selected=GameSession.Job.MissionBend;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var city=Object.FindAnyObjectByType<MissionBend>();
                var game=city.GetComponent<Robbery>();
                string Run(string cmd)
                {
                    string result=game.ExecuteDebug(cmd);
                    Assert.False(result.StartsWith("Error") || result.StartsWith("Unknown"),cmd+" "+result);
                    return result;
                }
                var background=InputSystem.settings.backgroundBehavior;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                var keyboard=InputSystem.AddDevice<Keyboard>();
                InputSystem.Update();
                try
                {
                    void Tap(Key key)
                    {
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                        InputSystem.Update();
                        Assert.True(game.ConsoleInput(keyboard),key.ToString());
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        InputSystem.Update();
                    }
                    Tap(Key.Backquote);
                    Assert.AreEqual(0,Time.timeScale);
                    foreach(char c in "hu")
                    {
                        var text=TextEvent.Create(keyboard.deviceId,c);
                        InputSystem.QueueEvent(ref text);
                    }
                    InputSystem.Update();
                    Tap(Key.Tab);
                    Tap(Key.Enter);
                    Assert.True(DebugSettings.Current.HideHud);
                    Tap(Key.UpArrow);
                    Tap(Key.Enter);
                    Assert.False(DebugSettings.Current.HideHud);
                    Tap(Key.Escape);
                    Assert.AreEqual(1,Time.timeScale);
                }
                finally
                {
                    InputSystem.RemoveDevice(keyboard);
                    InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                    InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
                }
                Run("items jewelry");
                StringAssert.StartsWith("Error",game.ExecuteDebug("give jewelry pouch 0"));
                StringAssert.StartsWith("Error",game.ExecuteDebug("give unknown item"));
                Run("help");Run("show fps");Run("hud off");
                StringAssert.StartsWith("Error",game.ExecuteDebug("heat 6"));
                StringAssert.StartsWith("Error",game.ExecuteDebug("speed NaN"));
                Assert.False(career.DebugTainted);
                Run("preset explore");
                Assert.True(career.DebugTainted);
                Assert.False(GameSession.Saves.TrySave(career));
                foreach(string site in new[]{"market","jewelry","corner","bank","vault"})
                {
                    Run("tp "+site);
                    yield return null;
                    var expected=city.DebugPoint(site,out _);
                    var delta=city.transform.parent.position-expected;
                    Assert.Less(new Vector2(delta.x,delta.z).magnitude,.15f,site);
                }
                Run("tp corner");Run("unlock all");Run("noclip on");yield return null;
                Run("noclip off");Run("preset robbery");Run("clear inventory");
                StringAssert.Contains("1/1",Run("give Jewelry Pouch 1"));
                StringAssert.Contains("1/1",Run("give jewel_pouch"));
                StringAssert.Contains("2/2",Run("give gold bangle 2"));
                StringAssert.Contains("1/1",Run("give Bangle"));
                Run("clear inventory");Run("give lockpick 10");
                Run("give cash 500");Run("give all");Run("reset cheats");
                StringAssert.DoesNotContain("Spawned 0",Run("spawn customer 3"));
                StringAssert.DoesNotContain("Spawned 0",Run("spawn cop 5"));
                foreach(string layer in new[]{"states","vision","hearing","paths","colliders","loot"}) Run("show "+layer);
                yield return null;
                Run("preset combat");
                Assert.AreEqual(Crime.Lockdown,city.Active.Dispatch.Heat);
                game.TakeDamage(100,Vector3.zero);
                Assert.AreEqual(Robbery.MaxHealth,game.Health);
                Run("wanted off");
                Assert.False(city.Active.Dispatch.Report(Crime.Robbery));
                Run("time 0.25");Assert.AreEqual(.25f,Time.timeScale);
                Run("reset cheats");Assert.AreEqual(1,Time.timeScale);
                Assert.True(career.DebugTainted);
                yield return null;
            }
            finally
            {
                Random.state=rng;
                GameSession.Selected=previous;
                GameSession.Reattach(old);
                Time.timeScale=1;
            }
        }
    }
}
#endif
