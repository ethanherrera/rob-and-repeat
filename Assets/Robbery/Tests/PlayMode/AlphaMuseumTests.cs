#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaMuseumTests : AlphaVisitTests
    {
        const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
        readonly MethodInfo Advance=typeof(Robbery).GetMethod("AdvanceAlphaJob",Hidden);
        readonly MethodInfo Close=typeof(Robbery).GetMethod("FinishStash",Hidden);
        readonly Vector3 Latch=Floor(-7.48f,16.5f), Till=Floor(10.97f,-6.14f),
            Crate=Floor(-21.12f,14.65f), Locker=Floor(-18.9f,-9.115f),
            Charts=Floor(9.52f,8.04f), Clock=Floor(8.11f,.3f);
        Robbery game;
        CharacterController body;
        static Vector3 Floor(float x,float z) => new(x,.03f,z);
        T Read<T>(string name) => (T)typeof(Robbery).GetField(name,Hidden).GetValue(game);
        string Hint => Read<string>("alphaHintText");
        Robbery.AlphaActor Person(string name) => game.alphaPeople.Find(a=>a.Spec.name==name);
        AlphaLevel.Mechanism Fixture(string node) =>
            System.Array.Find(game.Visiting.actions,a=>a.parts[0].node==node);

        [UnitySetUp]
        public IEnumerator StartFromTitle()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            Enter();
        }

        void Enter()
        {
            game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="museum"),1234);
            Assert.AreEqual("museum",game.LiveJob.id);
            typeof(Robbery).GetField("hasFocus",Hidden).SetValue(game,true);
            body=game.GetComponentInParent<CharacterController>();
            var hands=Read<WeaponView>("weapons");
            hands.Select(WeaponType.Fists);
            for (int i=0;i<35 && !hands.HandsFree;i++) hands.AdvancePose(.02f);
            Assert.True(hands.Unarmed && hands.HandsFree);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Leave()
        {
            if (game && game.Visiting!=null) game.LeaveAlphaLevel();
        }

        void Aim(Vector3 feet,Vector3 target)
        {
            game.PlaceVisitor(feet,0);
            game.transform.LookAt(target);
            Physics.SyncTransforms();
        }

        void Capture(int id) => AlphaLevelTests.Capture(game.GetComponent<Camera>(),
            "verified-museum-"+id.ToString("00"),warm:true);

        // Exercise the same focus ordering as normal play. Travel between
        // stations is by placement. Staff still traverse their real routes.
        void Tick(bool press=false,bool search=false,float dt=.02f) =>
            game.TickAlphaJob(dt,press,search,false,false);

        void IsolatePanels()
        {
            Aim(Floor(-25.35f,12),game.LiveJob.panels[0].at);
            Tick(press:true);
            Assert.True(game.AlphaBypassed,Hint);
        }

        void Face(string name,int frame)
        {
            var actor=Person(name);
            var target=actor.Pivot.position+Vector3.up*1.3f;
            // The ticket desk and café counter occupy the direct head-on views.
            var feet=name switch
            {
                "Ticket clerk"=>Floor(3.05f,-4.88f),
                "Café attendant"=>Floor(-11.1f,-8.58f),
                _=>actor.Pivot.position+actor.Facing*1.82f
            };
            Aim(feet,target);
            if (frame!=0) Capture(frame);
        }

        ItemInstance Search(string name,string id)
        {
            var person=Person(name);
            var token=person.Inventory.Grid.ItemAt(person.Inventory.Grid.SmallestStack(id));
            Assert.AreEqual(id==ItemDefinition.StaffCard ? "Staff keycard" : "Staff key",token.AccessName);
            Aim(person.Pivot.position-person.Facing*1.05f,person.Body.bounds.center);
            Tick();
            Assert.AreEqual("Pickpocket",Hint,name);
            Assert.AreEqual("Knock out",Read<string>("alphaSecondary"),name);
            Tick(search:true);
            var stash=Read<StashScreen>("stash");
            Assert.True(stash.Open,name);
            var grid=person.Inventory.Grid;
            Assert.AreSame(grid,typeof(StashScreen).GetField("source",Hidden).GetValue(stash));
            Assert.True(Read<InventoryActions>("inventoryActions").Quick(grid,grid.SmallestStack(id),game.AlphaBag));
            stash.Close();
            Close.Invoke(game,null);
            Assert.True(InPack(game,token),name);
            Assert.AreEqual(-1,grid.SmallestStack(id));
            return token;
        }

        void Approach(string node,Vector3 feet)
        {
            var action=Fixture(node);
            Aim(feet,action.at);
            Assert.AreSame(action,game.Visiting.Focus(body.transform.position,game.transform),node);
        }

        void Denied(string node,Vector3 feet,string reason)
        {
            Approach(node,feet);
            Tick(press:true);
            Assert.False(Fixture(node).Open,node);
            Assert.False(game.AlphaContents(Fixture(node)).Released,node);
            StringAssert.Contains(reason,Hint,node);
        }

        void Open(string node,Vector3 feet)
        {
            var action=Fixture(node);
            Approach(node,feet);
            if (game.AlphaContents(action)?.Gate is AlphaJob.Cache {glass:true})
            {
                Tick(press:true);
                Assert.False(action.Open,node);
                Assert.AreEqual("Smash glass",Hint);
                Tick(search:true);
            }
            else Tick(press:true);
            Assert.True(action.Open,node+" "+Hint);
            game.Visiting.Advance(.6f,body);
            Assert.False(action.Moving,node);
            if (action.Door) Tick();
            else Assert.False(Read<StashScreen>("stash").Open,"Capture before browsing");
        }

        ItemInstance Take(string node,Vector3 feet,string id,int frame)
        {
            int before=game.AlphaBag.LootValue;
            Open(node,feet);
            var action=Fixture(node);
            var stock=game.AlphaContents(action);
            var item=stock.Item;
            Assert.AreEqual(id,item.definitionId,node);
            Assert.True(stock.Model && stock.Model.gameObject.activeInHierarchy,node);
            if (node=="Crate39")
            {
                // Open at arm's length, then actually walk up to the packing.
                var walk=new PlayerMotion();
                for (int i=0;i<20;i++)
                    walk.Move(body,Vector3.forward*PlayerMotion.WalkSpeed,false,1f/60,game,false,false);
                Physics.SyncTransforms();
            }
            game.transform.LookAt(stock.Model);
            if (frame!=0) Capture(frame);
            game.transform.LookAt(action.at);
            if (stock.Gate is AlphaJob.Cache {glass:true}) Tick(press:true);
            OpenAlphaStorage(game,action);
            var stash=Read<StashScreen>("stash");
            Assert.True(stash.Open,node);
            Assert.AreSame(stock.Container.Grid,typeof(StashScreen).GetField("source",Hidden).GetValue(stash));
            Assert.AreSame(item,stock.Container.Grid.ItemAt(0));
            Assert.AreEqual(before,game.AlphaBag.LootValue,node+" granted loot on open");
            Assert.True(TransferAlphaStorage(game,action),node);
            Assert.False(stash.Open,node);
            Assert.IsNull(stock.Item,node);
            Assert.Zero(stock.Container.Grid.Count,node);
            // A duffle stores each cash UUID separately from its own identity.
            bool received=InPack(game,item);
            Assert.True(received,node+" missing UUID");
            Assert.AreEqual(before+item.Worth,game.AlphaBag.LootValue,node+" haul");
            return item;
        }

        void Extract(int index)
        {
            game.PlaceVisitor(game.LiveJob.exits[index].at,0);
            Physics.SyncTransforms();
            Tick(press:true);
            Advance.Invoke(game,new object[]{.02f});
            Assert.AreEqual("Results",Read<object>("mode").ToString(),Hint);
            Assert.AreEqual(JobOutcome.Escaped,Read<JobOutcome>("outcome"));
            Assert.IsNull(RaidFacts.Active);
        }

        [Test]
        public void TicketTillShowsTheCashThatIsInTheGrid()
        {
            var tray=Fixture("CashDrawer");
            Open("CashDrawer",Floor(2.98f,-6.81f));
            var stock=game.AlphaContents(tray);
            Assert.True(stock.Item.IsCash);
            Assert.True(stock.Model.gameObject.activeInHierarchy);
            Capture(64);
            Aim(Floor(2.98f,-7.12f),tray.at);
            Capture(65);
            Tick();
            Assert.True(Read<StashScreen>("stash").Open);
            Assert.True(TransferAlphaStorage(game,tray));
            Assert.IsNull(stock.Item);
            Assert.False(stock.Model);
        }

        [Test]
        public void TwoStandardCredentialsAndTheCutterKitOpenAllThreeRoutes()
        {
            IsolatePanels();
            Denied("TravelDoor",Latch,"Staff key required");
            Face("Ticket clerk",1);
            Search("Ticket clerk",ItemDefinition.StaffCard);
            Open("Portal12L",Floor(-4.5f,8.85f));
            Denied("TravelDoor",Latch,"Staff key required");
            Face("Café attendant",7);
            Search("Café attendant",ItemDefinition.StaffKey);
            Open("Portal15L",Floor(-7.5f,11.85f));
            Approach("TravelDoor",Latch);
            Capture(2);
            Take("TravelDoor",Latch,"Royale",3);
            Approach("Tray15P0",Till);
            Capture(8);
            Take("Tray15P0",Till,ItemDefinition.Cash,9);
            Approach("Portal20L",Floor(-25.18f,13.5f));
            Capture(4);
            Open("Portal20L",Floor(-25.18f,13.5f));
            Approach("Crate39",Crate);
            Capture(5);
            Take("Crate39",Crate,"Emerald",6);
            Extract(1);
        }

        [Test]
        public void NoTourConversationOrTimerRequiredForStock()
        {
            Take("Locker18P0",Locker,"Bangle",12);
            Take("Tray20P0",Charts,"Solitaire",15);
            Take("Glass9",Clock,"Royale",18);
        }
    }
}
#endif
