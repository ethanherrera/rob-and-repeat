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

        void WaitUntil(System.Func<bool> ready,string what)
        {
            for (int i=0;i<900;i++)
            {
                Tick(dt:.05f);
                if (ready()) return;
                Advance.Invoke(game,new object[]{.05f});
                Physics.SyncTransforms();
            }
            Assert.Fail(what+" did not recur. Last prompt: "+Hint);
        }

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
            var token=Robbery.AlphaToken(person,id);
            Assert.AreEqual(name,token.AlphaOwner);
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
            Assert.True(game.HoldingAlphaToken(token),name);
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
            Tick(press:true);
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
            bool received=game.HoldingAlphaToken(item);
            for (int i=0;!received && i<game.AlphaBag.Count;i++)
                received=game.AlphaBag.ItemAt(i).cashIds.Contains(item.uuid);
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
        public void TicketConservatorMothAndCafePayOutTogetherOnOneVisit()
        {
            IsolatePanels();
            Denied("TravelDoor",Latch,"ticket clerk");
            Face("Ticket clerk",1);
            var card=Search("Ticket clerk",ItemDefinition.StaffCard);
            Open("Portal12L",Floor(-4.5f,8.85f));
            Open("Portal15L",Floor(-7.5f,11.85f));
            Denied("TravelDoor",Latch,"conservator");
            Face("Café attendant",7);
            var cafe=Search("Café attendant",ItemDefinition.StaffKey);
            Denied("TravelDoor",Latch,"conservator");
            Denied("Tray15P0",Till,"shop guard");
            Aim(Till,Person("Shop guard").Pivot.position+Vector3.up*1.2f);
            Capture(8);
            Face("Conservator",2);
            var key=Search("Conservator",ItemDefinition.StaffKey);
            Assert.AreNotEqual(cafe.uuid,key.uuid);
            var watch=Take("TravelDoor",Latch,"Royale",3);
            Assert.AreEqual("Royale watch",watch.UnitName);

            Approach("Tray15P0",Till);
            WaitUntil(()=>Hint=="Unlock the shop till" && !game.AlphaWitnessed(Till),"Guard looking away");
            var till=Take("Tray15P0",Till,ItemDefinition.Cash,9);
            var porter=Person("Freight porter");
            Approach("Portal20L",Floor(-25.18f,13.5f));
            WaitUntil(()=>Hint=="Enter during changeover","Loading access");
            Open("Portal20L",Floor(-25.18f,13.5f));
            Aim(Floor(-20.3f,13.42f),porter.Pivot.position+Vector3.up*1.21f);
            Capture(4);
            Approach("Crate39",Crate);
            WaitUntil(()=>Hint=="Cut the crate seal","Moth seal");
            Capture(5);
            var emerald=Take("Crate39",Crate,"Emerald",6);
            Assert.AreEqual("Emerald pendant",emerald.UnitName);
            Assert.True(game.HoldingAlphaToken(card) && game.HoldingAlphaToken(key) && game.HoldingAlphaToken(cafe));
            Assert.AreEqual(watch.Worth+emerald.Worth+till.Worth,game.AlphaBag.LootValue);
            Assert.AreEqual(0,game.AlphaBag.UnitsOf(ItemDefinition.Cutters));
            Extract(1);
        }

        [Test]
        public void SealRequiresTheActualKitAndAnotherHandoffAfterMissingTheFirst()
        {
            var pack=game.AlphaBag;
            var spare=new Backpack();
            Assert.True(pack.QuickTransfer(pack.SmallestStack(ItemDefinition.Cutters),spare));
            Denied("Crate39",Crate,"cutters");
            Assert.False(game.AlphaAlerted);
            Assert.True(spare.QuickTransfer(0,pack));
            game.TickMuseumRoutes(10);
            Denied("Crate39",Crate,"porter");
            Assert.AreEqual(1,pack.UnitsOf(ItemDefinition.Cutters));
            WaitUntil(()=>Hint=="Cut the crate seal","Second loading handoff");
            Open("Crate39",Crate);
            Assert.True(game.AlphaAlerted,"Live crate contact");
            Assert.AreEqual(0,pack.UnitsOf(ItemDefinition.Cutters));
            Assert.True(game.AlphaHas(ItemDefinition.Cutters));
            var crate=Fixture("Crate39");
            var stock=game.AlphaContents(crate);
            var emerald=stock.Item;
            CloseAlphaStorage(game,crate);
            Assert.AreSame(emerald,stock.Item);
            Assert.False(crate.Open);
            game.TickMuseumRoutes(10);
            Assert.AreSame(emerald,Take("Crate39",Crate,"Emerald",0),"A cut seal stays released");
        }

        [Test]
        public void BelljawVisitorCarriesAStaffKeycardAndTheLockerSurvivesAFullPack()
        {
            Denied("Locker18P0",Locker,"visiting parent");
            var visitor=Person("Visiting parent");
            var card=Robbery.AlphaToken(visitor,ItemDefinition.StaffCard);
            Aim(visitor.Pivot.position-visitor.Facing,visitor.Body.bounds.center);
            Assert.False(game.TryMuseumRoute(new Ray(game.transform.position,game.transform.forward),true),
                "Never obscure the rear search");
            game.PlaceVisitor(Floor(-20.25f,-3.28f),34,-14);
            Capture(10);
            Face("Visiting parent",11);
            Tick(press:true);
            Assert.AreEqual("Join the Belljaw tour",Hint);
            var spot=visitor.Pivot.position;
            Aim(spot-Vector3.forward*.82f,spot);
            WaitUntil(()=>(visitor.Pivot.position-spot).sqrMagnitude>1,"Tour moving");
            Assert.AreSame(card,Search("Visiting parent",ItemDefinition.StaffCard));
            Assert.False(game.AlphaHas(ItemDefinition.StaffCard),"One locker does not grant staff access");
            Denied("Portal12L",Floor(-4.5f,8.85f),"staff keycard");

            var locker=Fixture("Locker18P0");
            var prize=game.AlphaContents(locker).Item;
            int used=game.AlphaBag.Count;
            while (game.AlphaBag.Receive(ItemInstance.Create("parcel"))) {}
            Open("Locker18P0",Locker);
            Assert.False(TransferAlphaStorage(game,locker),"Full bag");
            Assert.AreSame(prize,game.AlphaContents(locker).Item);
            while (game.AlphaBag.Count>used) game.AlphaBag.Discard(game.AlphaBag.Count-1);
            Assert.AreSame(prize,Take("Locker18P0",Locker,"Bangle",12));
            Assert.AreEqual("Gold bangle",prize.UnitName);
            Assert.True(game.HoldingAlphaToken(card));
            Open("Locker18P0",Locker);
            OpenAlphaStorage(game,locker);
            Assert.Zero(game.AlphaContents(locker).Container.Grid.Count,"No refill on reopening");
            CloseAlphaStorage(game,locker);
            Extract(0);
        }

        [Test]
        public void RegistrarAcceptsTheShopParcelAndReleasesTheDiamondRingInTheChartRoom()
        {
            IsolatePanels();
            Denied("Tray20P0",Charts,"compass rose");
            var registrar=Person("Registrar");
            var front=Floor(18.97f,16.55f);
            void Ask()
            {
                Aim(front,registrar.Body.bounds.center+Vector3.up*.36f);
                Tick(press:true);
            }
            Ask();
            Assert.AreEqual("Find the compass rose",Hint);
            game.PlaceVisitor(Floor(-7.9f,8),-90,3);
            Capture(13);
            Aim(Floor(-22,8),new Vector3(-23.78f,1.91f,8));
            Tick(press:true);
            Assert.AreEqual("Study the compass rose",Hint);
            Denied("Tray20P0",Charts,"registrar");
            var spare=ItemInstance.Create("parcel");
            Assert.True(game.AlphaBag.Receive(spare));
            Ask();
            Assert.AreEqual("Bring the sealed parcel from the shop",Hint);
            Assert.True(game.HoldingAlphaToken(spare));
            Denied("Tray20P0",Charts,"registrar");

            var shop=Take("Archive16P0",Floor(10.495f,-8.51f),"parcel",19);
            Assert.AreEqual("Sealed parcel",shop.UnitName);
            Denied("Tray20P0",Charts,"registrar");
            Ask();
            Capture(14);
            Assert.AreEqual("Hand over the sealed parcel",Hint);
            Assert.AreSame(shop,Robbery.AlphaToken(registrar,"parcel"));
            Assert.False(game.HoldingAlphaToken(shop));
            Assert.True(game.HoldingAlphaToken(spare));
            var drawer=Fixture("Tray20P0");
            var separate=game.AlphaContents(drawer).Item;
            Open("Tray20P0",Charts);
            CloseAlphaStorage(game,drawer);
            Assert.AreSame(separate,game.AlphaContents(drawer).Item);
            Assert.AreSame(shop,Robbery.AlphaToken(registrar,"parcel"));
            Assert.AreSame(separate,Take("Tray20P0",Charts,"Solitaire",15));
            Assert.AreEqual("Diamond ring",separate.UnitName);
            Assert.AreNotEqual(shop.uuid,separate.uuid);
            Assert.True(game.HoldingAlphaToken(spare));
            Assert.AreEqual(1,registrar.Inventory.Grid.UnitsOf("parcel"));
            Extract(0);
        }

        [UnityTest]
        public IEnumerator RepeatedEclipseChimesFollowTheClockmakerAndResetOnReturn()
        {
            Denied("Glass9",Clock,"chime");
            game.PlaceVisitor(Floor(0,-3.36f),0,-10);
            var bell=game.AlphaRoot.Find("Eclipse bell").GetComponent<AudioSource>();
            Assert.NotNull(bell.clip);
            var maker=Person("Clockmaker");
            WaitUntil(()=>(maker.Pivot.position-maker.Spec.route[0]).sqrMagnitude>1.44f,"Clockmaker leaving");
            Capture(16);
            Aim(Floor(8.26f,-1.42f),maker.Pivot.position+Vector3.up*1.14f);
            Capture(17);
            Approach("Glass9",Clock);
            Tick();
            Assert.AreEqual("Open the clockmaker’s case",Hint);
            WaitUntil(()=>Hint=="Wait for the Eclipse chime","Clock closing");
            Denied("Glass9",Clock,"chime");
            WaitUntil(()=>Hint=="Open the clockmaker’s case","Clockmaker's next round");
            Assert.AreEqual("Royale watch",Take("Glass9",Clock,"Royale",18).UnitName);
            var old=Robbery.AlphaToken(Person("Conservator"),ItemDefinition.StaffKey);
            game.EndJob(JobOutcome.Abandoned);
            Assert.IsNull(Read<object>("museum"));
            yield return null;
            Enter();
            Assert.AreNotEqual(old.uuid,Robbery.AlphaToken(Person("Conservator"),ItemDefinition.StaffKey).uuid);
            Assert.Zero(game.AlphaBag.LootValue);
            Assert.False(game.AlphaBypassed);
            Denied("Glass9",Clock,"chime");
            Denied("TravelDoor",Latch,"ticket clerk");
            Denied("Tray15P0",Till,"café");
            Denied("Locker18P0",Locker,"visiting parent");
            Denied("Tray20P0",Charts,"compass rose");
        }
    }
}
#endif
