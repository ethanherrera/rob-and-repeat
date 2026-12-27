#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaLevelTests : DesktopInputTests
    {
        static void Capture(Camera camera,string file)
        {
            var directory=System.Environment.GetEnvironmentVariable("RR_WALK_PROOF");
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var old=camera.targetTexture;
            var active=RenderTexture.active;
            var target=RenderTexture.GetTemporary(1080,675,24);
            var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;
                camera.Render();
                RenderTexture.active=target;
                frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(directory,file+".jpg"),frame.EncodeToJPG(90));
            }
            finally
            {
                RenderTexture.active=active;
                camera.targetTexture=old;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(frame);
            }
        }

        static bool WalkRoute(Robbery game,CharacterController body,AlphaLevel.Walk path,out string failure)
        {
            game.PlaceVisitor(path.points[0],0);
            Physics.SyncTransforms();
            var motion=new PlayerMotion();
            foreach (var point in path.points)
            {
                var feet=body.transform;
                int frames=30+Mathf.CeilToInt(Vector3.Distance(feet.position,point)*35);
                while (--frames>0)
                {
                    var delta=Vector3.ProjectOnPlane(point-feet.position,Vector3.up);
                    if (delta.magnitude<.05f && Mathf.Abs(point.y-feet.position.y)<.23f) break;
                    motion.Move(body,Vector3.ClampMagnitude(delta*60,PlayerMotion.WalkSpeed),
                        false,1f/60,game,false,false);
                }
                if (frames==0)
                {
                    failure=$"{path.name} stopped at {feet.position:F2} going to {point:F2}";
                    return false;
                }
            }
            failure=null;
            return true;
        }

        // Probe from legal standing positions using the same sight and selection rules as E.
        static bool Reachable(AlphaLevel level, AlphaLevel.Point point, Transform eye)
        {
            for (int ring=0;ring<5;ring++)
            for (int spoke=0;spoke<24;spoke++)
            {
                var start=point.at+Quaternion.Euler(0,15*spoke,0)*Vector3.forward*(.48f+.29f*ring);
                if (!Physics.Raycast(start+Vector3.up*.24f,Vector3.down,out var hit,2.5f) || hit.normal.y<.72f) continue;
                var feet=hit.point+Vector3.up*.03f;
                if (Physics.CheckCapsule(feet+Vector3.up*.29f,feet+Vector3.up*1.52f,.275f)) continue;
                eye.position=feet+Vector3.up*1.62f;
                eye.LookAt(point.at);
                if (level.Focus(feet,eye)==point) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator PickWalkInspectRestartAndReturnWithoutTouchingTheCareer()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            var background=InputSystem.settings.backgroundBehavior;
            float capture=Time.captureDeltaTime;
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            var pad=InputSystem.AddDevice<Gamepad>();
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var handler=typeof(Robbery).GetMethod("HandleInput",flags);
            FieldInfo Field(string name) => typeof(Robbery).GetField(name,flags);
            object Read(string name) => Field(name).GetValue(game);
            var session=typeof(GameSession).GetField("current",BindingFlags.NonPublic|BindingFlags.Static);
            var career=session.GetValue(null);
            void Tick(KeyboardState keys=default,MouseState pointer=default,GamepadState buttons=default)
            {
                InputSystem.QueueStateEvent(keyboard,keys);
                InputSystem.QueueStateEvent(mouse,pointer);
                InputSystem.QueueStateEvent(pad,buttons);
                InputSystem.Update();
                Pad.Poll(keyboard,mouse,false);
                handler.Invoke(game,new object[]{keyboard,mouse});
            }
            void Press(Key key) { Tick(new KeyboardState(key)); Tick(); }
            void Button(GamepadButton button) { Tick(buttons:new GamepadState(button)); Tick(); }
            try
            {
                var choices=(System.Array)Read("titleChoices");
                int at=0;
                while (at<choices.Length && choices.GetValue(at).ToString()!="AlphaLevels") at++;
                Assert.Less(at,choices.Length);
                for (int i=0;i<at;i++) Press(Key.DownArrow);
                Assert.AreEqual(at,Read("menuIndex"));
                Press(Key.Enter);
                Assert.IsTrue((bool)Read("alphaPicker"));
                Field("menuPointer").SetValue(game,new Vector2(-460,-96));
                Tick(pointer:new MouseState().WithButton(MouseButton.Left));
                Assert.IsNull(Read("alphaWorld"));
                Tick();
                var level=(AlphaLevel)Read("alpha");
                Assert.IsNotNull(level);
                var player=game.GetComponentInParent<CharacterController>();
                // The first batch frame after scene activation can have zero elapsed time.
                Time.captureDeltaTime=1f/60;
                yield return null;
                Assert.Greater(Time.deltaTime,0);
                for (int step=0;step<8;step++) Tick(new KeyboardState(Key.W));
                var distance=Vector3.ProjectOnPlane(player.transform.position-level.spawn,Vector3.up);
                Assert.Greater(distance.magnitude,.20f);
                Press(Key.R);
                Assert.Less(Vector3.Distance(level.spawn,player.transform.position),.12f);
                var point=level.inspections[0];
                player.enabled=false;
                var probe=new GameObject("Inspection probe").transform;
                Assert.IsTrue(Reachable(level,point,probe));
                game.PlaceVisitor(probe.position-Vector3.up*1.62f,probe.eulerAngles.y,
                    Mathf.DeltaAngle(0,probe.eulerAngles.x));
                Object.Destroy(probe.gameObject);
                Press(Key.E);
                Assert.AreSame(point,Read("reading"));
                Press(Key.Tab);
                Assert.IsNull(Read("career"));
                Assert.AreSame(career,session.GetValue(null));
                Press(Key.E);
                Assert.IsNull(Read("reading"));
                Press(Key.Escape);
                Assert.IsNull(Read("alphaWorld"));
                Button(GamepadButton.DpadDown);
                Button(GamepadButton.South);
                var hotel=(AlphaLevel)Read("alpha");
                Assert.AreEqual("hotel",AlphaLevel.Maps[(int)Read("alphaSelection")].id);
                Assert.IsNotEmpty(hotel.links);
                var lift=hotel.links[0];
                player=game.GetComponentInParent<CharacterController>();
                player.enabled=false;
                probe=new GameObject("Lift probe").transform;
                Assert.IsTrue(Reachable(hotel,lift,probe));
                game.PlaceVisitor(probe.position-Vector3.up*1.62f,probe.eulerAngles.y,
                    Mathf.DeltaAngle(0,probe.eulerAngles.x));
                Object.Destroy(probe.gameObject);
                Button(GamepadButton.West);
                Assert.Less(Vector3.Distance(lift.to,player.transform.position),.12f);
                Button(GamepadButton.Start);
                Assert.IsNull(Read("alphaWorld"));
                Assert.IsTrue((bool)Read("alphaPicker"));
                Button(GamepadButton.East);
                Assert.IsFalse((bool)Read("alphaPicker"));
                Assert.AreSame(career,session.GetValue(null));
                Assert.IsNull(RaidFacts.Active);
            }
            finally
            {
                game.LeaveAlphaLevel();
                Time.captureDeltaTime=capture;
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                Pad.Poll(Keyboard.current,Mouse.current,false);
            }
        }

        [UnityTest]
        public IEnumerator WalkAllRoutesAndReachEveryFixtureWithoutAJob()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var problems=new List<string>();
            var game=Object.FindAnyObjectByType<Robbery>();
            var eye=new GameObject("Probe").transform;
            var camera=game.GetComponent<Camera>();
            for (int i=0; i<AlphaLevel.Maps.Length;i++)
            {
                var map=AlphaLevel.Maps[i];
                Assert.IsTrue(map.Asset<Texture2D>("Preview.jpg"));
                var level=AlphaLevel.Read(map);
                Assert.NotNull(level,map.id);
                Assert.IsNotEmpty(level.walks);
                Assert.IsNotEmpty(level.inspections);
                game.EnterAlphaLevel(i);
                yield return null;
                var body=game.GetComponentInParent<CharacterController>();
                Assert.IsTrue(body,map.id);
                Assert.IsNull(Object.FindAnyObjectByType<Store>());
                Assert.IsNull(Object.FindAnyObjectByType<MissionBend>());
                Assert.IsNull(Object.FindAnyObjectByType<DroppedItem>());
                Assert.IsNull(Object.FindAnyObjectByType<CashierReactions>());
                Assert.IsNull(RaidFacts.Active);
                int n=0;
                foreach (var view in level.views)
                {
                    game.PlaceVisitor(view.at,view.yaw,view.pitch);
                    Capture(camera,map.id+"-"+n++);
                }
                foreach (var path in level.walks)
                    if (!WalkRoute(game,body,path,out string error)) problems.Add(map.id+" "+error);
                body.enabled=false;
                Physics.SyncTransforms();
                foreach (var p in level.inspections)
                    if (p.Travel || !Reachable(level,p,eye)) problems.Add(map.id+" inspection "+p.label+" "+p.at);
                foreach (var p in level.links)
                {
                    if (!p.Travel || !Reachable(level,p,eye)) problems.Add(map.id+" link "+p.label+" "+p.at);
                    if (Physics.CheckCapsule(p.to+Vector3.up*.29f,p.to+Vector3.up*1.52f,.275f) ||
                        !Physics.Raycast(p.to+Vector3.up*.1f,Vector3.down,.4f))
                        problems.Add(map.id+" landing "+p.label+" "+p.to);
                }
                Debug.Log($"Walked {map.id} {level.walks.Length} routes, {level.inspections.Length} fixtures, {level.links.Length} transitions");
                game.LeaveAlphaLevel();
                yield return null;
                Assert.IsNull(game.GetComponentInParent<CharacterController>());
                Assert.IsNull(Object.FindAnyObjectByType<BoxCollider>());
            }
            Object.Destroy(eye.gameObject);
            Assert.IsEmpty(problems,string.Join("\n",problems));
        }
    }
}
#endif
