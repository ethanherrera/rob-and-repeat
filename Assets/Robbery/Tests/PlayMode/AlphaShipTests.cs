#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaShipTests : AlphaVisitTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        readonly MethodInfo jobTick=typeof(Robbery).GetMethod("TickAlphaJob",Private);
        static T Read<T>(object owner,string name) => (T)owner.GetType().GetField(name,Private).GetValue(owner);
        Robbery game;
        CharacterController body;
        AlphaLevel.Mechanism Fixture(string node) =>
            System.Array.Find(game.Visiting.actions,a=>a.parts[0].node==node);

        [UnitySetUp]
        public IEnumerator FromTitle()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            Enter();
        }

        void Enter()
        {
            game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="ship"),1234);
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            body=game.GetComponentInParent<CharacterController>();
            Physics.SyncTransforms();
            Assert.AreEqual("ship",game.LiveJob.id);
        }

        [TearDown]
        public void Leave()
        {
            if (game && game.Visiting!=null) game.LeaveAlphaLevel();
        }

        internal static ItemInstance Transfer(Robbery game,int person,string id)
        {
            var actor=game.alphaPeople[person];
            var grid=actor.Inventory.Grid;
            var token=Robbery.AlphaToken(actor,id);
            Assert.True(Read<InventoryActions>(game,"inventoryActions").Quick(grid,grid.SmallestStack(id),game.AlphaBag),
                actor.Spec.name+" "+id);
            Assert.True(game.HoldingAlphaToken(token));
            Assert.AreEqual(-1,grid.SmallestStack(id));
            return token;
        }

        // Run the live interaction priority, including the actual rear search,
        // target ray, E press, door sweep and hold. Station changes use the same
        // feet as the separate walking suite rather than simulating a play time.
        void Tick(bool press=false,bool hold=false,bool search=false,float dt=.02f) =>
            jobTick.Invoke(game,new object[]{dt,press,press||hold,search,false,false});

        void Aim(Vector3 feet,Vector3 at)
        {
            game.PlaceVisitor(feet,0);
            game.transform.LookAt(at);
            Physics.SyncTransforms();
        }

        void Frame(string id) => AlphaLevelTests.Capture(game.GetComponent<Camera>(),"verified-ship-"+id);

        void Face(int index,string id=null)
        {
            var actor=game.alphaPeople[index];
            Aim(actor.Pivot.position+actor.Facing*1.85f,actor.Body.bounds.center+Vector3.up*.32f);
            Assert.AreSame(actor,game.AlphaTarget(new Ray(game.transform.position,game.transform.forward),2));
            if (id!=null) Frame(id);
        }

        ItemInstance Search(int index,string id)
        {
            var actor=game.alphaPeople[index];
            Aim(actor.Pivot.position-actor.Facing*1.06f,actor.Body.bounds.center);
            Tick(search:true);
            var stash=Read<StashScreen>(game,"stash");
            Assert.True(stash.Open,actor.Spec.name);
            Assert.AreSame(actor.Inventory.Grid,Read<Backpack>(stash,"source"));
            var item=Transfer(game,index,id);
            stash.Close();
            typeof(Robbery).GetMethod("FinishStash",Private).Invoke(game,null);
            return item;
        }

        void Open(string node,Vector3 feet,string frame=null)
        {
            var action=Fixture(node);
            Aim(feet,action.at);
            Assert.AreSame(action,game.Visiting.Focus(feet,game.transform),node);
            if (frame!=null) Frame(frame);
            Tick(press:true);
            Assert.True(action.Open,node+" "+Read<string>(game,"alphaHintText"));
            game.Visiting.Advance(.8f,body);
            Physics.SyncTransforms();
            Assert.False(action.Moving,node);
            Tick();
        }

        void Take(string node,Vector3 feet,string id,string frame)
        {
            Open(node,feet);
            var action=Fixture(node);
            var stock=game.AlphaContents(action);
            var item=stock.Item;
            Assert.AreEqual(id,item.definitionId);
            Assert.True(stock.Model && stock.Model.gameObject.activeInHierarchy);
            game.transform.LookAt(stock.Model);
            Frame(frame);
            game.transform.LookAt(action.at);
            Tick(press:true);
            Tick(hold:true,dt:.25f);
            Tick(hold:true);
            Assert.Greater(Read<float>(game,"alphaProgress"),0,node);
            game.transform.LookAt(game.transform.position+Vector3.up);
            Tick(hold:true);
            game.transform.LookAt(action.at);
            Tick(hold:true,dt:1);
            Assert.AreSame(item,stock.Item,"Broken focus should cancel "+id);
            Tick();
            Tick(press:true);
            for(int i=0;i<9;i++) Tick(hold:true,dt:.1f);
            Tick();
            Assert.IsNull(stock.Item,node+" "+Read<string>(game,"alphaHintText"));
            Assert.AreSame(item,game.AlphaBag.ItemAt(game.AlphaBag.SmallestStack(id)),id);
        }

        [Test]
        public void OneVisitEarnsBullionParcelAndWatchFromTheThreeRealSources()
        {
            var panel=game.LiveJob.panels[0].at;
            Aim(new Vector3(-25.2f,.03f,-6.75f),panel);
            Tick(press:true);
            Assert.True(game.AlphaBypassed);
            Face(3,"a1");
            Tick(press:true);
            Assert.AreEqual("I keep the manifest",Read<string>(game,"toastDetail"));
            Search(3,"records");
            Face(1,"a2");
            Assert.AreEqual("No. 09 key",Search(1,ItemDefinition.StaffKey).AccessName);
            Open("D9Left",new Vector3(12.1f,.03f,3.25f));
            Take("D9Lid",new Vector3(18.459f,.185f,3.25f),"GoldBar","a3");

            Face(4,"b1");
            Tick(press:true);
            Assert.AreEqual("H2 RADIO CHECK",Read<string>(game,"toastTitle"));
            game.TickShipRoutes(35);
            Open("H2Left",new Vector3(-7.36f,-3.17f,5.31f),"b2");
            Take("ProduceBin",new Vector3(-4.1f,-3.015f,5.46f),"parcel","b3");

            Face(0,"c1");
            Assert.AreEqual("Bridge pass",Search(0,ItemDefinition.StaffCard).AccessName);
            game.TickAlphaSecurity(5);
            Open("BridgeLeft",new Vector3(-22.86f,5.45f,3.2f),"c2");
            Assert.AreEqual("PASS ACCEPTED",Read<string>(game,"toastTitle"));
            Take("HelmUpper",new Vector3(-27.45f,5.45f,-2.87f),"Royale","c3");
            foreach (var id in new[]{"GoldBar","parcel","Royale"})
                Assert.AreEqual(1,game.AlphaBag.UnitsOf(id),id);
            Assert.AreEqual(-1,game.AlphaBag.SmallestStack(ItemDefinition.Cutters));
            Assert.AreEqual(2,game.LiveJob.exits.Length);
            Assert.AreEqual(100,game.AlphaContents(Fixture("A1Tray1")).Item.Cash);
        }

        [Test]
        public void MissedCallBlockedSealAndExpiredWindowCanAllBeRetried()
        {
            var seal=Fixture("H2Left");
            var pack=game.AlphaBag;
            game.TickShipRoutes(10);
            Face(4);
            Tick(press:true);
            StringAssert.StartsWith("Next radio call",Read<string>(game,"alphaHintText"));
            game.TickAlphaLoot(seal,.02f,true,true);
            Assert.False(seal.Open);
            game.TickShipRoutes(14);
            Tick(press:true);
            game.TickShipRoutes(61);
            game.TickAlphaLoot(seal,.02f,true,true);
            Assert.False(seal.Open);
            Assert.False(game.AlphaContents(seal).Released);
            game.TickShipRoutes(11);
            Face(4);
            Tick(press:true);
            game.PlaceVisitor(new Vector3(-6.28f,-3.17f,4.55f),90);
            game.TickAlphaLoot(seal,.02f,true,true);
            Assert.True(seal.NeedsSpace);
            Assert.False(seal.Open);
            Assert.AreEqual(1,pack.UnitsOf(ItemDefinition.Cutters));
            Open("H2Left",new Vector3(-7.36f,-3.17f,5.31f));
            Assert.True(game.AlphaContents(seal).Released);
            Assert.AreEqual(0,pack.UnitsOf(ItemDefinition.Cutters));
            game.TickShipRoutes(75);
            game.TickAlphaLoot(seal,.02f,true,true);
            seal.Advance(.8f,body);
            Assert.False(seal.Open);
            game.TickAlphaLoot(seal,.02f,true,true);
            Assert.True(seal.Open,"A cut seal cannot strand someone");
        }

        [Test]
        public void SpecialTokensNeverReplaceStaffAccessAndDispatchResetsOnReentry()
        {
            var numbered=Transfer(game,1,ItemDefinition.StaffKey);
            var pass=Transfer(game,0,ItemDefinition.StaffCard);
            Assert.False(game.AlphaHas(ItemDefinition.StaffKey));
            Assert.False(game.AlphaHas(ItemDefinition.StaffCard));
            var u3=Fixture("U3Left");
            game.PlaceVisitor(new Vector3(1,5.27f,-2.25f),90);
            game.TickAlphaLoot(u3,.02f,true,true);
            Assert.False(u3.Open);
            Transfer(game,4,ItemDefinition.StaffCard);
            Open("U3Left",new Vector3(1,5.27f,-2.25f));
            Assert.True(game.AlphaBag.Receive(ItemInstance.Create("records")));
            game.TickAlphaLoot(Fixture("D9Left"),.02f,true,true);
            Assert.False(Fixture("D9Left").Open,"Unrelated records are not the manifest");
            Face(4);
            Tick(press:true);
            game.LeaveAlphaLevel();
            Enter();
            Assert.False(game.HoldingAlphaToken(numbered));
            Assert.False(game.HoldingAlphaToken(pass));
            Transfer(game,4,ItemDefinition.StaffCard);
            game.TickAlphaLoot(Fixture("BridgeLeft"),.02f,true,true);
            Assert.False(Fixture("BridgeLeft").Open,"The deckhand's card is not a bridge pass");
            game.TickAlphaLoot(Fixture("H2Left"),.02f,true,true);
            Assert.False(Fixture("H2Left").Open,"The last visit's call ended");
            Transfer(game,0,ItemDefinition.StaffCard);
            game.AlphaReport(game.transform.position,"Alarm",true);
            game.TickAlphaLoot(Fixture("BridgeLeft"),.02f,true,true);
            Assert.False(Fixture("BridgeLeft").Open);
            game.TickAlphaSecurity(5);
            Open("BridgeLeft",new Vector3(-22.86f,5.45f,3.2f));
        }
    }
}
#endif
