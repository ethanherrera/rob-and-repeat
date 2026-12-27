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
        T Read<T>(string field) => (T)typeof(Robbery).GetField(field,Private).GetValue(game);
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
            Assert.True(Read<InventoryActions>("inventoryActions").Quick(grid,index,game.AlphaBag));
            Assert.Less(grid.SmallestStack(id),0,name);
            return item;
        }

        [Test]
        public void NormalKeysAndStorageWorkAcrossFloorsInOneVisit()
        {
            Pocket("Porter",ItemDefinition.StaffCard,1);
            Open(8,new Vector3(1.31f,7.23f,8.97f),2);
            Open(36,new Vector3(3.01f,7.23f,5.28f));
            Take(36,"Pearls",3);
            var palm=new Vector3(-7.48f,3.63f,8.03f);
            Focus(2,palm);
            Press();
            Assert.False(A(2).Open);
            Assert.AreEqual("Staff key required",Read<string>("alphaHintText"));
            Pocket("Receptionist",ItemDefinition.StaffKey,4);
            Open(2,palm,5);
            Open(22,new Vector3(-9.73f,3.63f,3.44f));
            Take(22,"Solitaire",6);
            var panel=game.LiveJob.panels[1].at;
            Look(panel+Vector3.forward-Vector3.up*1.25f,panel);
            Shot(7);
            Press();
            Assert.True(game.AlphaBypassed);
            Open(19,new Vector3(.97f,7.23f,2.73f),8);
            Take(19,"Royale",9);
        }

        [Test]
        public void EAtGuardCannotAuthorizeSuitcaseEvenWithCard()
        {
            Pocket("Porter",ItemDefinition.StaffCard,0);
            var guard=Person("Lobby guard");
            Look(guard.Pivot.position+guard.Facing*1.52f,guard.Pivot.position+Vector3.up*1.27f);
            Press();
            Assert.False(Read<StashScreen>("stash").Open);
            Assert.IsFalse((Read<string>("alphaHintText")??"").Contains("card"));
            Assert.False(A(37).Open);
            Open(37,new Vector3(-4.05f,.03f,7.41f));
            Take(37,ItemDefinition.Cash,0);
            Assert.Zero(Stock(37).Container.Grid.Count);
        }

        [Test]
        public void AllLiftButtonsAreJustFloorLinks()
        {
            foreach (var link in game.Visiting.links)
            {
                Look(new Vector3(-4.5f,link.at.y-1.26f,13.53f),link.at);
                Press();
                Assert.AreEqual(link.label,Read<string>("alphaHintText"));
                Assert.That(body.transform.position.y,Is.EqualTo(link.to.y).Within(.04f),link.label);
            }
        }
    }
}
#endif
