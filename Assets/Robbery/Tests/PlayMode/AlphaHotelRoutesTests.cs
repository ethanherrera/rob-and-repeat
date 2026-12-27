#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Mechanism=RobAndRepeat.AlphaLevel.Mechanism;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaHotelRoutesTests : AlphaVisitTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        Robbery game;
        CharacterController body;
        Random.State random;
        System.Action<float> routes;
        T Read<T>(string field) => (T)typeof(Robbery).GetField(field,Private).GetValue(game);
        T Hook<T>(string name) where T:System.Delegate =>
            (T)typeof(Robbery).GetMethod(name,Private).CreateDelegate(typeof(T),game);
        Mechanism A(int i) => game.Visiting.actions[i];
        Robbery.AlphaStock Stock(int i) => game.AlphaContents(A(i));
        Robbery.AlphaActor Person(string name) => game.alphaPeople.Find(p=>p.Spec.name==name);

        [UnitySetUp]
        public IEnumerator Enter()
        {
            random=Random.state;
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            routes=Hook<System.Action<float>>("TickHotelRoutes");
            Visit();
        }

        void Visit()
        {
            game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="hotel"),1234);
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            body=game.GetComponentInParent<CharacterController>();
            var view=Read<WeaponView>("weapons");
            view.Select(WeaponType.Fists);
            for (int n=0;n<35 && !view.HandsFree;n++) view.AdvancePose(.02f);
            Assert.IsTrue(view.HandsFree);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Leave()
        {
            if (game && game.Visiting!=null) game.LeaveAlphaLevel();
            Random.state=random;
        }

        void Look(Vector3 feet,Vector3 at)
        {
            var aim=Quaternion.LookRotation(at-feet-Vector3.up*1.62f).eulerAngles;
            game.PlaceVisitor(feet,aim.y,aim.x);
            Physics.SyncTransforms();
        }

        void Shot(int number)
        {
            if (number>0) AlphaLevelTests.Capture(game.GetComponent<Camera>(),"route-hotel-"+number.ToString("00"),warm:true);
        }

        void Focus(int index,Vector3 feet)
        {
            Look(feet,A(index).at);
            Assert.AreSame(A(index),game.Visiting.Focus(feet,game.transform),A(index).label);
        }

        void Press() => game.TickAlphaJob(.016f,true,false,false,false);

        void Open(int index,Vector3 feet,int shot=0)
        {
            Focus(index,feet);
            Shot(shot);
            Press();
            Assert.True(A(index).Open,A(index).label+" / "+Read<string>("alphaHintText"));
            game.Visiting.Advance(.6f,body);
            Assert.False(A(index).Moving,A(index).label);
        }

        ItemInstance Take(int index,string definition,int shot)
        {
            var stock=Stock(index);
            var item=stock.Item;
            Assert.AreEqual(definition,item.definitionId);
            Assert.True(stock.Model && stock.Model.gameObject.activeInHierarchy);
            if (shot==3 || shot==6)
            {
                var feet=shot==3 ? new Vector3(3.05f,7.23f,5.71f) : new Vector3(-10.49f,3.63f,3.44f);
                Look(feet,stock.Model.position);
                Assert.AreSame(A(index),game.Visiting.Focus(feet,game.transform));
            }
            Shot(shot);
            int value=game.AlphaBag.LootValue;
            int worth=item.Worth;
            // A staff-opened safe is searchable with E. All other fixtures
            // already received their single press in Open.
            if (!stock.Released) Press();
            OpenAlphaStorage(game,A(index));
            Assert.AreSame(item,stock.Item,"Opening a grid cannot transfer stock");
            Assert.True(TransferAlphaStorage(game,A(index)),A(index).label);
            Assert.Null(stock.Item,A(index).label);
            Assert.False(Read<StashScreen>("stash").Open);
            Assert.AreEqual(value+worth,game.AlphaBag.LootValue);
            return item;
        }

        ItemInstance Pocket(string name,string id,int shot)
        {
            var actor=Person(name);
            Look(actor.Pivot.position-actor.Facing*1.14f,actor.Pivot.position+Vector3.up*1.1f);
            game.TickAlphaJob(.016f,false,false,false,false);
            Assert.AreEqual("Pickpocket",Read<string>("alphaHintText"),name);
            Assert.AreEqual("Knock out",Read<string>("alphaSecondary"),name);
            if (shot==1 || shot==4 || shot==14)
            {
                // Portrait from the aisle, then return to the verified rear approach.
                Vector3 rear=body.transform.position;
                Look(actor.Pivot.position+actor.Facing*1.54f,actor.Pivot.position+Vector3.up*1.33f);
                Shot(shot);
                Look(rear,actor.Pivot.position+Vector3.up*1.1f);
            }
            else Shot(shot);
            var grid=actor.Inventory.Grid;
            int index=grid.SmallestStack(id);
            Assert.GreaterOrEqual(index,0,name);
            var item=grid.ItemAt(index);
            Assert.AreEqual(id==ItemDefinition.StaffCard ? "Staff keycard" : "Staff key",item.AccessName);
            Assert.AreEqual(name,item.AlphaOwner);
            Assert.True(Read<InventoryActions>("inventoryActions").Quick(grid,index,game.AlphaBag));
            Assert.Less(grid.SmallestStack(id),0,name);
            return item;
        }

        // Step the normal actor movement and physical leaves without advancing
        // unrelated guards. No teleport, direct open or lock override for staff.
        void Until(Robbery.AlphaActor person,System.Func<bool> condition,string step,float limit=75)
        {
            for (float t=0;t<limit && !condition();t+=.05f)
            {
                game.Visiting.Advance(.05f,body);
                routes(.05f);
                person.Patrol(.05f,1.4f);
                Physics.SyncTransforms();
                game.TickAlphaLoot(null,false);
            }
            Assert.True(condition(),step+" at "+person.Pivot.position);
        }

        [Test]
        public void PorterReceptionAndAttendantAllPayOutInOneVisit()
        {
            Pocket("Porter",ItemDefinition.StaffCard,1);
            var lift=System.Array.Find(game.Visiting.links,p=>p.label=="Lift to Penthouse" && p.at.y<2);
            Look(new Vector3(-4.5f,.03f,13.53f),lift.at);
            game.TickAlphaJob(.016f,false,false,false,false);
            Assert.AreEqual("Swipe for penthouse",Read<string>("alphaHintText"));
            Shot(2);
            Press();
            Assert.That(body.transform.position.y,Is.InRange(7.2f,7.4f));
            Open(8,new Vector3(1.31f,7.23f,8.97f));
            Open(36,new Vector3(3.01f,7.23f,5.28f));
            var pearls=Take(36,"Pearls",3);

            var palm=new Vector3(-7.48f,3.63f,8.03f);
            Focus(2,palm);
            Press();
            Assert.False(A(2).Open,"The porter’s staff keycard cannot unlock 101");
            Pocket("Receptionist",ItemDefinition.StaffKey,4);
            Open(2,palm,5);
            Open(22,new Vector3(-9.73f,3.63f,3.44f));
            var solitaire=Take(22,"Solitaire",6);

            var staff=Person("Suite attendant");
            Look(new Vector3(8.32f,7.23f,5.44f),staff.Pivot.position+Vector3.up*1.24f);
            Shot(7);
            var safeFeet=new Vector3(.97f,7.23f,2.73f);
            Focus(19,safeFeet);
            Shot(8);
            Until(staff,()=>A(11).Open,"Dressing door");
            Assert.False(Stock(11).Released);
            Until(staff,()=>A(19).Open && !A(19).Moving && staff.Pivot.position.z>3.65f,"Safe");
            Assert.False(Stock(19).Released,"The attendant never grants a permanent safe unlock");
            Assert.True(Stock(19).Gate.alarm);
            var royale=Take(19,"Royale",9);
            Assert.AreNotEqual(pearls.uuid,solitaire.uuid);
            Assert.AreNotEqual(royale.uuid,solitaire.uuid);
            Assert.AreEqual(1,game.AlphaBag.UnitsOf("Royale"));
            Assert.AreEqual(1,game.AlphaBag.UnitsOf("Pearls"));
            Assert.AreEqual(1,game.AlphaBag.UnitsOf("Solitaire"));
        }

        [Test]
        public void BrowsingTheSafeWithoutTakingPreservesTheNextRound()
        {
            var staff=Person("Suite attendant");
            Focus(19,new Vector3(.97f,7.23f,2.73f));
            var item=Stock(19).Item;
            Until(staff,()=>A(19).Open && !A(19).Moving,"First round");
            Assert.False(game.AlphaAlerted);
            Press();
            OpenAlphaStorage(game,A(19));
            CloseAlphaStorage(game,A(19));
            Assert.AreSame(item,Stock(19).Item);
            Assert.True(A(19).Open,"Only the attendant can close an unreleased safe");
            Assert.False(game.AlphaAlerted);
            Until(staff,()=>!A(19).Open && !A(19).Moving,"Close safe");
            Assert.False(Stock(19).Model.gameObject.activeSelf);
            Assert.False(Stock(19).Released);
            Press();
            Assert.False(A(19).Open);
            Until(staff,()=>!A(11).Open,"Close dressing door");
            Until(staff,()=>A(19).Open && !A(19).Moving && staff.Pivot.position.z>3.65f,"Next round");
            Assert.AreSame(item,Stock(19).Item);
            Assert.False(Read<StashScreen>("stash").Open);
            Assert.AreSame(item,Take(19,"Royale",0));
        }

        [Test]
        public void PenthouseButtonChecksRealPorterCardButAllOtherRidesStillWork()
        {
            foreach (var link in game.Visiting.links)
            {
                var feet=new Vector3(-4.5f,link.at.y-1.26f,13.53f);
                Look(feet,link.at);
                Press();
                if (link.label=="Lift to Penthouse")
                {
                    Assert.That(body.transform.position.y,Is.EqualTo(feet.y).Within(.04f));
                    Assert.AreEqual("Needs staff keycard",Read<string>("alphaHintText"));
                }
                else Assert.That(body.transform.position.y,Is.EqualTo(link.to.y).Within(.04f),link.label);
            }
        }

        [Test]
        public void OnlyTheGuestsStaffKeycardClearsTheSuitcaseWithTheGuard()
        {
            var guard=Person("Lobby guard");
            var guestCard=Pocket("Arriving guest",ItemDefinition.StaffCard,10);
            Assert.False(game.AlphaHas(ItemDefinition.StaffCard));
            Look(guard.Pivot.position+guard.Facing*1.52f,guard.Pivot.position+Vector3.up*1.27f);
            Shot(11);
            Press();
            Assert.AreEqual("Show staff keycard",Read<string>("alphaHintText"));
            var legal=Hook<System.Func<Mechanism,bool>>("HotelLegalTake");
            Assert.True(legal(A(37)));
            Assert.False(legal(A(38)));
            routes(25);
            Assert.False(legal(A(37)));
            Press();
            Assert.True(legal(A(37)));
            int slot=game.AlphaBag.SmallestStack(ItemDefinition.StaffCard);
            game.AlphaBag.Discard(slot);
            Assert.False(legal(A(37)));
            Assert.True(game.AlphaBag.Receive(guestCard));
            Open(37,new Vector3(-4.05f,.03f,7.41f));
            Assert.True(legal(A(37)));
            Take(37,ItemDefinition.Cash,12);
            Assert.False(game.AlphaAlerted);
            Assert.False(legal(A(37)));
            Assert.False(game.AlphaHas(ItemDefinition.StaffCard));
        }

        [Test]
        public void HousekeepingKeyDoesNotUnlockReceptionOrPenthouse()
        {
            var guard=Person("Floor guard");
            Look(new Vector3(7.32f,3.63f,9.5f),guard.Pivot.position+Vector3.up*1.2f);
            Shot(13);
            var staff=Person("Housekeeper");
            var vanity=new Vector3(1.37f,3.63f,5.51f);
            Focus(45,vanity);
            Press();
            Assert.False(A(45).Open);
            Until(guard,()=>guard.Pivot.position.x<5,"Clear laundry");
            Until(staff,()=>staff.Pivot.position.z<4.87f,"Laundry aisle");
            Pocket("Housekeeper",ItemDefinition.StaffKey,14);
            Assert.False(game.AlphaHas(ItemDefinition.StaffKey));
            Focus(19,new Vector3(1.31f,7.23f,2.52f));
            Press();
            Assert.False(A(19).Open);
            Focus(2,new Vector3(-7.48f,3.63f,8.03f));
            Press();
            Assert.False(A(2).Open);
            Open(45,vanity);
            Take(45,"Ruby",15);
        }

        [Test]
        public void SwimmerLeavesOnePhysicalCardForRoom102()
        {
            var swimmer=Person("Swimmer");
            var card=Robbery.AlphaToken(swimmer,ItemDefinition.StaffCard);
            Look(new Vector3(3.19f,10.83f,6.19f),swimmer.Pivot.position+Vector3.up*1.27f);
            Shot(16);
            var drawer=new Vector3(-2.56f,3.63f,2.52f);
            Focus(29,drawer);
            Press();
            Assert.False(A(29).Open);
            Until(swimmer,()=>swimmer.Pivot.position.z<3.4f,"Card on chaise");
            Assert.Less(swimmer.Inventory.Grid.SmallestStack(ItemDefinition.StaffCard),0);
            Look(new Vector3(3.25f,10.83f,6.61f),new Vector3(4.14f,11.271f,5.83f));
            var display=System.Array.Find(game.AlphaRoot.GetComponentsInChildren<DroppedItem>(),d=>d.Content==card);
            Assert.NotNull(display);
            Assert.True(display.ShelfStock,"An untouched staff keycard must not trigger a dropped-item warning.");
            Assert.AreEqual("Staff keycard",card.AccessName);
            Assert.AreEqual("Swimmer",card.AlphaOwner);
            Interact("Take staff keycard",17);
            Assert.True(game.HoldingAlphaToken(card),Read<string>("alphaHintText"));
            Assert.False(game.AlphaHas(ItemDefinition.StaffCard));
            Press();
            Assert.AreEqual(1,game.AlphaBag.UnitsOf(ItemDefinition.StaffCard));
            Focus(8,new Vector3(1.31f,7.23f,8.97f));
            Press();
            Assert.False(A(8).Open);
            Open(3,new Vector3(-1.71f,3.63f,8.92f));
            Open(29,drawer);
            Take(29,"Bangle",18);
        }

        void Interact(string prompt,int shot=0)
        {
            game.TickAlphaJob(.016f,false,false,false,false);
            Assert.AreEqual(prompt,Read<string>("alphaHintText"),body.transform.position.ToString());
            Shot(shot);
            Press();
        }

        // A hollow book and the laundry sorter have no moving FBX leaf.
        // Exercise the actual store grid, inventory action and close callback.
        bool RouteStorage(ItemInstance item,string title,bool transfer)
        {
            var screen=Read<StashScreen>("stash");
            Assert.True(screen.Open,title);
            var container=(ISearchContainer)typeof(StashScreen).GetField("container",Private).GetValue(screen);
            Assert.AreEqual(title,container.Title);
            Assert.AreEqual(ContainerAccess.MonitoredStock,container.Access);
            var source=container.Grid;
            Assert.AreEqual(1,source.Count);
            Assert.AreSame(item,source.ItemAt(0));
            if (transfer) typeof(StashScreen).GetMethod("Quick",Private).Invoke(screen,null);
            bool moved=source.Count==0;
            screen.Close();
            Hook<System.Action>("FinishStash")();
            if (!moved) Assert.AreSame(item,source.ItemAt(0));
            return moved;
        }

        [Test]
        public void RedCoverLeadsToTheSameEmeraldTheReaderWasCarrying()
        {
            var reader=Person("Library guest");
            var emerald=Robbery.AlphaToken(reader,"Emerald");
            var table=new Vector3(-7.59f,7.82f,3.79f);
            var spine=new Vector3(-11.02f,8.36f,3.8f);
            Look(new Vector3(-7.13f,7.23f,4.98f),table);
            Interact("Watch the reader first");
            Look(new Vector3(-10.29f,7.23f,5.86f),reader.Pivot.position+Vector3.up*1.28f);
            Interact("Watch the reader",19);
            Look(new Vector3(-7.13f,7.23f,4.98f),table);
            Interact("Check the red cover",20);
            Look(new Vector3(-10.27f,7.23f,3.48f),spine);
            Interact("Wait for the reader");
            Until(reader,()=>reader.Inventory.Grid.SmallestStack("Emerald")<0,"Stash in book");
            Until(reader,()=>reader.Pivot.position.z>5.3f,"Reader leaves shelf");
            Interact("Open hollow book");
            Shot(21);
            Assert.False(game.HoldingAlphaToken(emerald));
            Assert.False(RouteStorage(emerald,"HOLLOW BOOK",false));
            Interact("Open hollow book");
            Assert.True(RouteStorage(emerald,"HOLLOW BOOK",true));
            Assert.True(game.HoldingAlphaToken(emerald));
            Press();
            Assert.AreEqual(1,game.AlphaBag.UnitsOf("Emerald"));
        }

        [Test]
        public void TowelRunProtectsOneRealJewelAndWashWindowsRecur()
        {
            var jewel=ItemInstance.Create("Ruby");
            Assert.True(game.AlphaBag.Receive(jewel));
            var staff=Person("Pool attendant");
            var keeper=Person("Housekeeper");
            Until(staff,()=>staff.Pivot.position.z<10.4f,"Pool attendant leaves press");
            Look(new Vector3(-10.45f,10.83f,13.37f),new Vector3(-10.45f,11.92f,14.59f));
            int total=game.AlphaBag.LootValue;
            Interact("Hide Ruby earrings in towels",22);
            Assert.False(game.HoldingAlphaToken(jewel));
            Assert.AreEqual(total-jewel.Worth,game.AlphaBag.LootValue);
            Look(new Vector3(8.47f,3.63f,5.25f),new Vector3(7.32f,4.6f,5.21f));
            Interact("Wait for the towels");
            Until(staff,()=>staff.Pivot.position.z>13.77f,"Towel pickup",100);
            Until(staff,()=>staff.Pivot.position.x> -5.72f,"Towels reach lift",45);
            Look(new Vector3(-4.59f,10.83f,11.91f),staff.Pivot.position+Vector3.up*1.3f);
            routes(.1f);
            Physics.SyncTransforms();
            Shot(23);
            Assert.False(game.AlphaAlerted,"No jewel in the checked bag");
            routes(6.1f);
            Look(new Vector3(8.47f,3.63f,5.25f),new Vector3(7.32f,4.6f,5.21f));
            Until(keeper,()=>keeper.Pivot.position.z<2.76f,"Sorting");
            routes(25);
            Interact("Wait for the towels");
            Until(keeper,()=>keeper.Pivot.position.z>4.1f,"New wash");
            Until(keeper,()=>keeper.Pivot.position.z<2.8f,"Ready again");
            int count=game.AlphaBag.Count;
            while (game.AlphaBag.PlaceIntact(ItemInstance.Create(ItemDefinition.StaffKey))) { }
            Interact("Search laundry sorter");
            Assert.False(RouteStorage(jewel,"LAUNDRY SORTER",true));
            Assert.False(game.HoldingAlphaToken(jewel));
            while (game.AlphaBag.Count>count) game.AlphaBag.Discard(game.AlphaBag.Count-1);
            Interact("Search laundry sorter",24);
            Assert.True(RouteStorage(jewel,"LAUNDRY SORTER",true));
            Assert.True(game.HoldingAlphaToken(jewel));
            Assert.AreEqual(total,game.AlphaBag.LootValue);
            Press();
            Assert.AreEqual(1,game.AlphaBag.UnitsOf("Ruby"));
        }

        [Test]
        public void BagCheckSeesCarriedJewelryOnTheLiftApproach()
        {
            var staff=Person("Pool attendant");
            Until(staff,()=>staff.Pivot.position.x> -5.72f,"Check by roof lift");
            Assert.True(game.AlphaBag.Receive(ItemInstance.Create("Ruby")));
            Look(new Vector3(-4.53f,10.83f,11.8f),staff.Pivot.position+Vector3.up*1.27f);
            routes(.1f);
            Assert.True(game.AlphaAlerted);
        }

        [Test]
        public void ServiceStairsBeatTheCashEscortAndTheDrawerStaysIntact()
        {
            var staff=Person("Pool attendant");
            var guard=Person("Lobby guard");
            var cash=staff.Inventory.Grid.ItemAt(0);
            Assert.True(cash.IsCash);
            int value=cash.Worth;
            var drawer=Stock(38).Item;
            Until(staff,()=>staff.Pivot.position.x>9.64f,"Pool bar");
            Look(new Vector3(7.93f,10.83f,8.43f),staff.Pivot.position+Vector3.up*1.17f);
            Interact("Watch the cash run",25);
            Look(new Vector3(9.78f,10.83f,11.45f),new Vector3(9.78f,9.24f,15.37f));
            Shot(26);
            foreach (string floor in new[]{"Penthouse","Guest rooms","Lobby"})
            {
                var stairs=System.Array.Find(game.Visiting.walks,w=>w.name==floor+" stairs");
                for (int i=stairs.points.Length-1;i>=0;i--)
                {
                    game.PlaceVisitor(stairs.points[i],180);
                    routes(.24f);
                    staff.Patrol(.24f,1.4f);
                }
            }
            Look(new Vector3(-8.04f,.03f,6.27f),new Vector3(-8.03f,1.13f,7.48f));
            Until(staff,()=>staff.Inventory.Grid.SmallestStack(cash.definitionId)<0,"Pool cash leaves pocket");
            routes(14.05f);
            Until(guard,()=>guard.Pivot.position.x< -7.23f,"Security handoff");
            int before=game.AlphaBag.LootValue;
            Interact("Take cash",27);
            Assert.AreEqual(before+value,game.AlphaBag.LootValue);
            Press();
            Assert.AreEqual(before+value,game.AlphaBag.LootValue);
            Assert.AreSame(drawer,Stock(38).Item);
            Assert.False(A(38).Open);
        }
    }
}
#endif
