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
        // target ray, E press and physical opening. Station changes use the same
        // feet as the separate walking suite rather than simulating a play time.
        void Tick(bool press=false,bool search=false) =>
            game.TickAlphaJob(.02f,press,search,false,false);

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
            Assert.AreEqual(actor.Spec.name,item.AlphaOwner);
            Assert.AreEqual(id==ItemDefinition.StaffCard ? "Staff keycard" : "Staff key",item.AccessName);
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
            if (action.Door) Tick();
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

            // The first E opens the store grid. Looking inside must leave the
            // physical item and its identity intact if the player closes it.
            OpenAlphaStorage(game,action);
            var stash=Read<StashScreen>(game,"stash");
            Assert.True(stash.Open,node);
            var grid=Read<Backpack>(stash,"source");
            Assert.AreEqual(1,grid.Count,node);
            Assert.AreSame(item,grid.ItemAt(0),node);
            Assert.AreEqual(0,game.AlphaBag.UnitsOf(id));
            CloseAlphaStorage(game,action);
            Assert.False(stash.Open,node);
            Assert.False(action.Open,node);
            Assert.AreSame(item,stock.Item,node);

            Open(node,feet);
            Assert.True(TransferAlphaStorage(game,action),node);
            Assert.False(stash.Open,node);
            Assert.False(action.Open,node);
            Assert.IsNull(stock.Item,node+" "+Read<string>(game,"alphaHintText"));
            Assert.AreSame(item,game.AlphaBag.ItemAt(game.AlphaBag.SmallestStack(id)),id);
        }

        [Test]
        public void OneVisitTransfersTheGoldBarSealedParcelAndRoyaleWatchThroughStorage()
        {
            var panel=game.LiveJob.panels[0].at;
            Aim(new Vector3(-25.2f,.03f,-6.75f),panel);
            Tick(press:true);
            Assert.True(game.AlphaBypassed);
            Face(3,"a1");
            Tick(press:true);
            Assert.AreEqual("STAFF KEYCARD",Read<string>(game,"toastTitle"));
            Assert.AreEqual(game.alphaPeople[3].Spec.name,Read<string>(game,"toastDetail"));
            var clerkCard=Search(3,ItemDefinition.StaffCard);
            Face(1,"a2");
            Search(1,ItemDefinition.StaffKey);
            Assert.AreEqual("STAFF KEY",Read<string>(game,"toastTitle"));
            Assert.AreEqual(game.alphaPeople[1].Spec.name,Read<string>(game,"toastDetail"));
            Open("D9Left",new Vector3(12.1f,.03f,3.25f));
            Take("D9Lid",new Vector3(18.459f,.185f,3.25f),"GoldBar","a3");

            Face(4,"b1");
            Tick(press:true);
            Assert.AreEqual("H2 RADIO CHECK",Read<string>(game,"toastTitle"));
            game.TickShipRoutes(35);
            Open("H2Left",new Vector3(-7.36f,-3.17f,5.31f),"b2");
            Take("ProduceBin",new Vector3(-4.1f,-3.015f,5.46f),"parcel","b3");

            Face(0,"c1");
            var gangwayCard=Search(0,ItemDefinition.StaffCard);
            Assert.AreNotEqual(clerkCard.uuid,gangwayCard.uuid);
            game.TickAlphaSecurity(5);
            Open("BridgeLeft",new Vector3(-22.86f,5.45f,3.2f),"c2");
            Assert.AreEqual("ROYALE WATCH",Read<string>(game,"toastTitle"));
            Take("HelmUpper",new Vector3(-27.45f,5.45f,-2.87f),"Royale","c3");
            foreach (var id in new[]{"GoldBar","parcel","Royale"})
                Assert.AreEqual(1,game.AlphaBag.UnitsOf(id),id);
            Assert.AreEqual(-1,game.AlphaBag.SmallestStack(ItemDefinition.Cutters));
            Assert.AreEqual(2,game.LiveJob.exits.Length);
            Assert.AreEqual(100,game.AlphaContents(Fixture("A1Tray1")).Item.Cash);
        }

        [Test]
        public void MissedCallBlockedDoorsAndExpiredWindowCanAllBeRetried()
        {
            var cold=Fixture("H2Left");
            var pack=game.AlphaBag;
            game.TickShipRoutes(10);
            Face(4);
            Tick(press:true);
            StringAssert.StartsWith("Next radio call",Read<string>(game,"alphaHintText"));
            game.TickAlphaLoot(cold,true);
            Assert.False(cold.Open);
            game.TickShipRoutes(14);
            Tick(press:true);
            game.TickShipRoutes(61);
            game.TickAlphaLoot(cold,true);
            Assert.False(cold.Open);
            Assert.False(game.AlphaContents(cold).Released);
            game.TickShipRoutes(11);
            Face(4);
            Tick(press:true);
            game.PlaceVisitor(new Vector3(-6.28f,-3.17f,4.55f),90);
            game.TickAlphaLoot(cold,true);
            Assert.True(cold.NeedsSpace);
            Assert.False(cold.Open);
            Assert.AreEqual(1,pack.UnitsOf(ItemDefinition.Cutters));
            Open("H2Left",new Vector3(-7.36f,-3.17f,5.31f));
            Assert.True(game.AlphaContents(cold).Released);
            Assert.AreEqual(0,pack.UnitsOf(ItemDefinition.Cutters));
            game.TickShipRoutes(75);
            game.TickAlphaLoot(cold,true);
            cold.Advance(.8f,body);
            Assert.False(cold.Open);
            game.TickAlphaLoot(cold,true);
            Assert.True(cold.Open,"Released H2 doors must allow reentry");
        }

        [Test]
        public void SpecialTokensNeverReplaceStaffAccessAndDispatchResetsOnReentry()
        {
            var bondedKey=Transfer(game,1,ItemDefinition.StaffKey);
            var gangwayCard=Transfer(game,0,ItemDefinition.StaffCard);
            Assert.False(game.AlphaHas(ItemDefinition.StaffKey));
            Assert.False(game.AlphaHas(ItemDefinition.StaffCard));
            var u3=Fixture("U3Left");
            game.PlaceVisitor(new Vector3(1,5.27f,-2.25f),90);
            game.TickAlphaLoot(u3,true);
            Assert.False(u3.Open);
            Transfer(game,4,ItemDefinition.StaffCard);
            Open("U3Left",new Vector3(1,5.27f,-2.25f));
            game.TickAlphaLoot(Fixture("D9Left"),true);
            Assert.False(Fixture("D9Left").Open,"Neither the gangway watch nor the bow deckhand can authorize D9");
            Face(4);
            Tick(press:true);
            game.LeaveAlphaLevel();
            Enter();
            Assert.False(game.HoldingAlphaToken(bondedKey));
            Assert.False(game.HoldingAlphaToken(gangwayCard));
            Transfer(game,4,ItemDefinition.StaffCard);
            Transfer(game,3,ItemDefinition.StaffCard);
            game.TickAlphaLoot(Fixture("BridgeLeft"),true);
            Assert.False(Fixture("BridgeLeft").Open,"Only the gangway watch’s staff keycard opens the bridge");
            game.TickAlphaLoot(Fixture("H2Left"),true);
            Assert.False(Fixture("H2Left").Open,"The last visit's call ended");
            Transfer(game,0,ItemDefinition.StaffCard);
            game.AlphaReport(game.transform.position,"Alarm",true);
            game.TickAlphaLoot(Fixture("BridgeLeft"),true);
            Assert.False(Fixture("BridgeLeft").Open);
            game.TickAlphaSecurity(5);
            Open("BridgeLeft",new Vector3(-22.86f,5.45f,3.2f));
        }
    }
}
#endif
