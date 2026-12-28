#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public class Rob17Capture : DesktopInputTests
    {
        [UnityEditor.InitializeOnLoadMethod]
        static void Register()
        {
            if(Application.productName=="RobAndRepeatRegression")
                UnityEditor.EditorApplication.update+=UseTestScene;
        }
        static void UseTestScene()
        {
            var start=UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene;
            if(start && start.name=="MainMenu")
                UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=null;
        }

        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        readonly string folder=System.Environment.GetEnvironmentVariable("RR17_OUT");
        readonly bool legacy=System.Environment.GetEnvironmentVariable("RR17_STAGE")=="before";
        Robbery game;
        Keyboard keyboard;
        Mouse mouse;
        StreamWriter trace,seeds;
        object Get(string name)=>typeof(Robbery).GetField(name,Private).GetValue(game);
        void Set(string name,object value)=>typeof(Robbery).GetField(name,Private).SetValue(game,value);
        object Call(string name,params object[] args)=>typeof(Robbery).GetMethod(name,Private).Invoke(game,args);
        void Input(KeyboardState key=default)
        {
            InputSystem.QueueStateEvent(keyboard,key);
            InputSystem.QueueStateEvent(mouse,new MouseState());
            InputSystem.Update();
            Pad.Poll(keyboard,mouse,Get("mode").ToString()!="Playing");
            Call("HandleInput",keyboard,mouse);
        }
        static string Summary(Backpack bag)=>string.Join(",",Enumerable.Range(0,bag.Count).Select(i=>bag.ItemAt(i).definitionId));
        static int Stock(Store store,int seed)
        {
            var r=new System.Random(seed);
            typeof(Store).GetField("cast",Private).SetValue(store,r);
            typeof(Store).GetMethod("StockPockets",Private).Invoke(store,null);
            return r.Next();
        }
        static int FindSeed(Store store,int first,int index,int mode,int cash)
        {
            for(int seed=first;seed<4096;seed++)
            {
                var r=new System.Random(seed);
                bool pick=false;
                int money=0,i=0;
                foreach(var w in store.Witnesses)
                {
                    int dollars=r.Next(2)==0 ? 50 : 100;
                    bool getsPick=!w.Mind.Staff && r.Next(4)==0;
                    if(i++==index) {pick=getsPick;money=dollars;}
                }
                if(mode==0 && pick && money==cash)return seed;
                if(mode==0)continue;
                int key=r.Next(2),card=r.Next(2);
                if(mode==1 && key==index && card==index && money==cash)return seed;
                if(mode==2 && key==0 && card==1)return seed;
            }
            Assert.Fail("Seed search failed");
            return -1;
        }

        void Sweep(Store store,string name)
        {
            int picks=0,same=0;
            for(int seed=0;seed<128;seed++)
            {
                int next=Stock(store,seed);
                int index=0;
                foreach(var w in store.Witnesses)
                {
                    var grid=w.Inventory.Grid;
                    picks+=grid.PickCount;
                    bool key=grid.UnitsOf(ItemDefinition.StaffKey)>0;
                    bool card=grid.UnitsOf(ItemDefinition.StaffCard)>0;
                    if(key && card)same++;
                    seeds.WriteLine($"{name}\t{seed}\t{index++}\t{w.Inventory.Owner}\t{Summary(grid)}\t{grid.PickCount}\t{key}\t{card}\t{next}");
                }
            }
            seeds.Flush();
            Debug.Log($"ROB17 sweep {name}: {picks} picks; {same} same-person visits");
            if(legacy)Assert.Greater(picks,0); else Assert.Zero(picks);
            if(store.Royale)Assert.That(same,Is.InRange(1,127));
        }

        void SaveCheck()
        {
            string path=System.Environment.GetEnvironmentVariable("RR17_FIXTURE");
            var manager=new SaveManager(path);
            if(legacy)
            {
                var data=GameSaveData.NewCareer();
                data.Health=87;
                data.progress.Award(Objective.Till);
                foreach(var grid in new[]{data.inventory.pack,data.inventory.stash,data.inventory.Pockets})
                    for(int n=0;n<3;n++) Assert.True(grid.Receive(ItemInstance.Create(ItemDefinition.Lockpick)));
                Assert.True(manager.TrySave(data));
            }
            string State(GameSaveData d)=>string.Join("\n",JsonUtility.ToJson(d.inventory),JsonUtility.ToJson(d.slot1),
                JsonUtility.ToJson(d.equippedMagazine),JsonUtility.ToJson(d.progress),d.Health.ToString(),d.careerId);
            string initial=File.ReadAllText(Path.Combine(path,"career.json"));
            var loaded=new SaveManager(path).Load(null);
            Assert.AreEqual(initial,File.ReadAllText(Path.Combine(path,"career.json")));
            Assert.True(SaveValidator.Valid(loaded));
            foreach(var grid in new[]{loaded.inventory.pack,loaded.inventory.stash,loaded.inventory.Pockets})
                Assert.AreEqual(3,grid.PickCount);
            Assert.AreEqual(87,loaded.Health);
            string snapshot=Path.Combine(path,"state.txt");
            if(legacy)File.WriteAllText(snapshot,State(loaded));
            else
            {
                Assert.AreEqual(File.ReadAllText(snapshot),State(loaded));
                Assert.True(manager.TrySave(loaded));
                Assert.AreEqual(State(loaded),State(new SaveManager(path).Load(null)));
            }
            Debug.Log("ROB17 verified isolated save "+(legacy?"created":"loaded, resaved and reloaded")+" 3+3+3 lockpicks, stable inventory, equipment, health and progress");
        }

        IEnumerator Shot(GameSession.Job job,string site,string name,int index,int mode,int cash,int start,bool measure)
        {
            Debug.Log("ROB17 start "+name);
            GameSession.Selected=job;
            GameSession.Reattach(GameSaveData.NewCareer());
            Random.InitState(1701);
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            Set("hasFocus",false);
            ((JobTravel)Get("travel")).Release();
            if(job==GameSession.Job.MissionBend)Call("Teleport",site);
            var shop=(Store)Get("store");
            Assert.AreEqual(site,shop.Royale ? "jewelry" : shop.Market ? "market" : "corner");
            Assert.AreEqual(job==GameSession.Job.MissionBend,shop.CityShop);
            if(measure)Sweep(shop,name);
            int seed=FindSeed(shop,start,index,mode,cash);
            var next=Stock(shop,seed);
            var w=shop.Witnesses[index];
            var grid=w.Inventory.Grid;
            Assert.AreEqual(legacy && mode==0 ? 1 : 0,grid.PickCount);
            if(mode==1)Assert.True(grid.UnitsOf(ItemDefinition.StaffKey)==1 && grid.UnitsOf(ItemDefinition.StaffCard)==1);
            if(mode==2)Assert.AreEqual(1,grid.UnitsOf(index==0?ItemDefinition.StaffKey:ItemDefinition.StaffCard));
            var player=(CharacterController)Get("player");
            var mark=new Vector3(0,0,-2.70f);
            w.Pivot.SetPositionAndRotation(mark,Quaternion.Euler(0,180,0));
            player.enabled=false;
            player.transform.SetPositionAndRotation(mark+Vector3.back*1.1f+Vector3.up*.01f,Quaternion.identity);
            player.enabled=true;
            Set("yaw",0f); Set("pitch",20f);
            game.transform.localPosition=Vector3.up*1.62f;
            Set("hasFocus",true);
            Physics.SyncTransforms();
            Input();
            var stash=(StashScreen)Get("stash");
            Assert.False(stash.Open);
            Assert.AreSame(w.Inventory,Get("pocketTarget"),"not targeting "+name);
            Assert.True((bool)Get("stealing"),"not behind "+name);
            var snapshot=JsonUtility.ToJson(grid);
            Input(new KeyboardState(Key.F));
            Assert.True(stash.Open,name);
            Assert.AreSame(grid,typeof(StashScreen).GetField("source",Private).GetValue(stash));
            Set("hasFocus",false);
            int frame=Time.frameCount;
            for(int i=0;i<3;i++)yield return null;
            yield return new WaitForEndOfFrame();
            Assert.Greater(Time.frameCount,frame);
            Assert.True(((MenuBackdrop)Get("backdrop")).Ready);
            Assert.AreEqual("Stash",Get("mode").ToString());
            Assert.AreEqual(1920,Screen.width);
            Assert.AreEqual(1080,Screen.height);
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            try
            {
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
            }
            finally { Object.Destroy(image); }
            var camera=game.GetComponent<Camera>();
            string record=$"{name}\t{job}\t{site}\t{seed}\t{index}\t{w.Inventory.Owner}\t{Summary(grid)}\t{grid.Used}\t{next}\t{Screen.width}x{Screen.height}\t{Time.frameCount-frame}\t{camera.transform.position:F3}\t{camera.transform.eulerAngles:F3}\t{camera.fieldOfView}";
            Debug.Log("ROB17 photo "+record);
            trace.WriteLine(record);
            trace.Flush();
            Set("hasFocus",true);
            Input();
            Input(new KeyboardState(Key.Escape));
            Assert.False(stash.Open);
            Assert.AreEqual("Playing",Get("mode").ToString());
            Assert.AreEqual(snapshot,JsonUtility.ToJson(w.Inventory.Grid));
            Input();
            Input(new KeyboardState(Key.F));
            Assert.True(stash.Open,"reopen "+name);
            Assert.AreSame(grid,typeof(StashScreen).GetField("source",Private).GetValue(stash));
            Assert.AreEqual(snapshot,JsonUtility.ToJson(grid));
            Input();
            Input(new KeyboardState(Key.Escape));
            Assert.False(stash.Open);
            Set("hasFocus",false);
            yield return null;
        }

        [UnityTest] public IEnumerator PocketScreens()
        {
            Assert.AreEqual("RobAndRepeatRegression",Application.productName);
            var previous=GameSession.Selected;
            var random=Random.state;
            var input=InputSystem.settings;
            var behavior=input.backgroundBehavior;
            var focus=input.editorInputBehaviorInPlayMode;
            input.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            trace=new StreamWriter(Path.Combine(folder,"screens.tsv"));
            trace.WriteLine("capture\tjob\tsite\tseed\tindex\trole\titems\tcells\tnext\tresolution\tframes\tposition\trotation\tfov");
            seeds=new StreamWriter(Path.Combine(folder,"pockets.tsv"));
            seeds.WriteLine("source\tseed\tindex\trole\titems\tpicks\tkey\tcard\tnext");
            const BindingFlags any=Private|BindingFlags.Public;
            var editor=typeof(UnityEditor.Editor).Assembly;
            var view=editor.GetType("UnityEditor.GameView");
            var window=UnityEditor.EditorWindow.GetWindow(view);
            var selected=view.GetProperty("selectedSizeIndex",any);
            int original=(int)selected.GetValue(window);
            try
            {
                SaveCheck();
                var sizes=editor.GetType("UnityEditor.GameViewSizes");
                var instance=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance").GetValue(null);
                var method=sizes.GetMethod("GetGroup",any);
                var group=method.Invoke(instance,new object[]{System.Enum.Parse(method.GetParameters()[0].ParameterType,"Standalone")});
                var names=(string[])group.GetType().GetMethod("GetDisplayTexts",any).Invoke(group,null);
                int wide=System.Array.FindIndex(names,s=>s.Contains("1920x1080")||s.Contains("1920 x 1080"));
                Assert.GreaterOrEqual(wide,0);
                selected.SetValue(window,wide);
                window.Repaint();
                for(int i=0;i<8;i++)yield return null;
                foreach(bool district in new[]{false,true})
                {
                    string prefix=district ? "district-" : "single-";
                    GameSession.Job Job(GameSession.Job j)=>district ? GameSession.Job.MissionBend : j;
                    yield return Shot(Job(GameSession.Job.Corner),"corner",prefix+"corner",1,0,district?100:50,17,true);
                    yield return Shot(Job(GameSession.Job.Market),"market",prefix+"market",1,0,district?50:100,31,true);
                    yield return Shot(Job(GameSession.Job.Royale),"jewelry",prefix+"royale",2,0,district?100:50,44,true);
                    yield return Shot(Job(GameSession.Job.Royale),"jewelry",prefix+"both",1,1,district?50:100,17,false);
                }
                yield return Shot(GameSession.Job.MissionBend,"jewelry","district-key",0,2,0,17,false);
                yield return Shot(GameSession.Job.MissionBend,"jewelry","district-card",1,2,0,17,false);
            }
            finally
            {
                trace.Close();seeds.Close();
                selected.SetValue(window,original);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                input.backgroundBehavior=behavior;
                input.editorInputBehaviorInPlayMode=focus;
                GameSession.Selected=previous;
                GameSession.Reattach(null);
                Random.state=random;
                Time.timeScale=1;
            }
        }
    }
}
#endif
