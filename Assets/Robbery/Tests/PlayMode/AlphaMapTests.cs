#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaMapTests : AlphaVisitTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        static Vector2 Plan(Vector3 p) => new(p.x,-p.z);
        static FieldInfo Field(string name) => typeof(Robbery).GetField(name,Private);

        // Read the actual GPU textures in batch Play Mode, where there may be no
        // Game view to capture. Opt into the walkthrough runner's proof directory.
        static RenderTexture CheckDeck(Robbery.AlphaChart chart,AlphaLevel level,int floor,string id,Vector2 here)
        {
            if (SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
            string directory=System.Environment.GetEnvironmentVariable("RR_WALK_PROOF");
            void Verify(RenderTexture image,string kind)
            {
                RenderTexture.active=image;
                var frame=new Texture2D(image.width,image.height,TextureFormat.RGB24,false);
                try
                {
                    frame.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                    var pixels=frame.GetPixels32();
                    byte min=255,max=0;
                    foreach (var pixel in pixels)
                    {
                        if (pixel.g>max) max=pixel.g;
                        if (pixel.g<min) min=pixel.g;
                    }
                    Assert.Greater(max-min,8,id+" "+floor+" blank "+kind);
                    if (kind=="plan")
                    {
                        // Catch missing landings, inverted axes and cropped outer doors.
                        void CheckPoint(Vector3 p,string name)
                        {
                            if (chart.Floor(p)!=floor) return;
                            var uv=Rect.PointToNormalized(chart.area,chart.Screen(Plan(p)));
                            int x=(int)(uv.x*image.width),y=(int)((1-uv.y)*image.height);
                            for (int j=y-1;j<=y+1;j++)
                            for (int i=x-1;i<=x+1;i++)
                                if (pixels[j*image.width+i].g!=pixels[0].g) return;
                            Assert.Fail(id+" "+name+" maps to empty space at "+p);
                        }
                        foreach (var walk in level.walks)
                            foreach (var p in walk.points) CheckPoint(p,walk.name);
                        foreach (var place in chart.places) CheckPoint(place.at,place.name);
                    }
                    if (string.IsNullOrEmpty(directory)) return;
                    Directory.CreateDirectory(directory);
                    File.WriteAllBytes(Path.Combine(directory,id+"-"+kind+"-"+floor+".png"),frame.EncodeToPNG());
                }
                finally { Object.Destroy(frame); }
            }
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(Mathf.RoundToInt(chart.area.width),Mathf.RoundToInt(chart.area.height),0);
            try
            {
                Graphics.Blit(chart.Map(floor),target);
                Verify(target,"plan");
                var radar=chart.Radar(floor,here,28);
                Verify(radar,"radar");
                return radar;
            }
            finally
            {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        [UnityTest]
        public IEnumerator EveryJobProjectsWalksAndLandmarksAndDropsItsChartOnExit()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            for (int i=0;i<AlphaLevel.Maps.Length;i++)
            {
                var id=AlphaLevel.Maps[i].id;
                Texture2D first=null;
                RenderTexture radar=null;
                try
                {
                    game.EnterAlphaJob(i,1234);
                    var chart=game.alphaChart;
                    Assert.NotNull(chart,id);
                    int count=id switch { "hotel"=>4, "ship"=>3, "train"=>2, _=>1 };
                    Assert.AreEqual(count,chart.Count,id);
                    Assert.AreEqual(id=="ship"?1:0,chart.Floor(game.Visiting.spawn),id);
                    first=chart.Map(0);
                    for (int j=0;j<count;j++)
                    {
                        Assert.IsTrue(chart.Map(j),id);
                        if (j>0) Assert.AreNotSame(chart.Map(j-1),chart.Map(j),id);
                        var probe=game.Visiting.spawn;
                        if (chart.Floor(probe)!=j)
                        {
                            foreach (var link in game.Visiting.links)
                                if (chart.Floor(link.to)==j) probe=link.to;
                            foreach (var place in chart.places)
                                if (chart.Floor(place.at)==j) probe=place.at;
                        }
                        Assert.AreEqual(j,chart.Floor(probe),id+" needs a landing or landmark");
                        var next=CheckDeck(chart,game.Visiting,j,id,Plan(probe));
                        if (j>0) Assert.AreSame(radar,next,"Use a single rotating crop per visit");
                        radar=next;
                    }
                    void VerifyPoint(Vector3 at)
                    {
                        var p=Plan(at);
                        var pixel=chart.Screen(p);
                        Assert.IsTrue(chart.area.Contains(pixel),id+" "+at);
                        Assert.Less(Vector2.Distance(p,chart.Metres(pixel)),.001f,id);
                    }
                    foreach (var walk in game.Visiting.walks)
                        foreach (var at in walk.points) VerifyPoint(at);
                    foreach (var point in chart.places) VerifyPoint(point.at);
                    Assert.AreEqual(Vector2.zero,game.CompassBearing(Plan(game.Visiting.spawn)),id);
                    var job=game.LiveJob;
                    Assert.AreEqual(job.landmarks.Length+1,chart.places.Length,id);
                    CollectionAssert.DoesNotContain(chart.places,job.Arrival);
                    CollectionAssert.Contains(chart.places,job.Extraction);
                    Assert.AreEqual(Vector2.zero,game.CompassBearing(Plan(job.Extraction.at)+Vector2.one),id);
                    foreach (var link in game.Visiting.links)
                    {
                        VerifyPoint(link.at);
                        VerifyPoint(link.to);
                        Assert.AreNotEqual(chart.Floor(link.at-Vector3.up),chart.Floor(link.to),link.label);
                    }
                    if (id=="ship")
                    {
                        Assert.AreEqual(0,chart.Floor(new Vector3(-7,-3.17f,5)));
                        Assert.AreEqual(2,chart.Floor(new Vector3(-22,5.45f,3)));
                    }
                    yield return null;
                }
                finally { game.LeaveAlphaLevel(); }
                yield return null;
                Assert.IsNull(game.alphaChart,id);
                Assert.IsFalse(first,id+" texture leaked");
                Assert.IsFalse(radar,id+" compass leaked");
                Assert.IsNull(Field("waypoint").GetValue(game),id);
            }
        }

        [UnityTest]
        public IEnumerator HotelMouseAndPadChooseAndClearPinsAcrossFloors()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            var background=InputSystem.settings.backgroundBehavior;
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            var pad=InputSystem.AddDevice<Gamepad>();
            var handler=typeof(Robbery).GetMethod("HandleInput",Private);
            object Read(string name) => Field(name).GetValue(game);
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
            void Pointer(Vector2 point,MouseState state=default)
            {
                Field("menuPointer").SetValue(game,point);
                Tick(pointer:state);
            }
            try
            {
                game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="hotel"),1234);
                Field("hasFocus").SetValue(game,true);
                var chart=game.alphaChart;
                Press(Key.M);
                Assert.AreEqual("Map",Read("mode").ToString());
                Assert.AreEqual(0,Time.timeScale);
                Assert.AreEqual(0,Read("alphaMapFloor"));
                Assert.IsNull(Read("waypoint"));
                var left=new MouseState().WithButton(MouseButton.Left);
                var safeRow=new Vector2(-466,-7);
                Pointer(safeRow,left);
                Pointer(chart.area.center);
                Assert.IsNull(Read("waypoint"),"Press and release in different regions must cancel");
                Pointer(safeRow,left);
                Pointer(safeRow);
                var safe=game.LiveJob.landmarks[4].at;
                Assert.AreEqual(Plan(safe),Read("waypoint"));
                var start=Plan(game.Visiting.spawn);
                Assert.AreEqual((Plan(safe)-start).normalized,game.CompassBearing(start));
                Assert.AreEqual(2,Read("alphaMapFloor"));
                Assert.AreEqual(2,Read("alphaWaypointFloor"));
                Press(Key.E);
                Assert.AreEqual(3,Read("alphaMapFloor"));
                Assert.AreEqual(2,Read("alphaWaypointFloor"));
                Pointer(Vector2.zero,new MouseState().WithButton(MouseButton.Right));
                Tick();
                Assert.IsNull(Read("waypoint"));
                Assert.AreEqual(Vector2.zero,game.CompassBearing(start),"Clearing a pin must clear the bearing");
                var custom=new Vector2(-6,-10);
                var pixel=chart.Screen(custom);
                Pointer(pixel,left);
                Pointer(pixel);
                Assert.Less(Vector2.Distance(custom,(Vector2)Read("waypoint")),.001f);
                Assert.AreEqual(3,Read("alphaWaypointFloor"));
                Press(Key.M);
                Assert.AreEqual("Playing",Read("mode").ToString());
                Assert.AreEqual(1,Time.timeScale);
                game.PlaceVisitor(safe,0);
                Button(GamepadButton.Select);
                Assert.AreEqual("Map",Read("mode").ToString());
                Assert.AreEqual(2,Read("alphaMapFloor"));
                Assert.AreEqual(3,Read("alphaWaypointFloor"));
                Button(GamepadButton.RightShoulder);
                Assert.AreEqual(3,Read("alphaMapFloor"));
                Button(GamepadButton.DpadDown);
                Button(GamepadButton.South);
                Assert.AreEqual(Plan(game.LiveJob.landmarks[0].at),Read("waypoint"));
                Assert.AreEqual(0,Read("alphaMapFloor"));
                Button(GamepadButton.RightStick);
                Assert.AreEqual(2,Read("alphaMapFloor"));
                Button(GamepadButton.North);
                Assert.IsNull(Read("waypoint"));
                Button(GamepadButton.DpadUp);
                Button(GamepadButton.South);
                Assert.AreEqual(Plan(game.LiveJob.Extraction.at),Read("waypoint"));
                Button(GamepadButton.East);
                Assert.AreEqual("Playing",Read("mode").ToString());
                Press(Key.M);
                Assert.AreEqual(2,Read("alphaMapFloor"));
                Press(Key.Q);
                Assert.AreEqual(1,Read("alphaMapFloor"));
                Press(Key.Escape);
                Assert.AreEqual("Playing",Read("mode").ToString());
                Assert.AreEqual(1,Time.timeScale);
            }
            finally
            {
                game.LeaveAlphaLevel();
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
            }
            Assert.IsNull(Read("waypoint"));
        }
    }
}
#endif
