#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaLootTests : AlphaVisitTests
    {
        Robbery game;
        CharacterController body;
        static int Ship => System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="ship");

        [UnitySetUp]
        public IEnumerator FromTitle()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            Assert.NotNull(game);
        }

        [TearDown]
        public void Leave()
        {
            if (game && game.Visiting!=null) game.LeaveAlphaLevel();
        }

        void Enter(int index,int seed=1234)
        {
            game.EnterAlphaJob(index,seed);
            Assert.NotNull(game.LiveJob);
            body=game.GetComponentInParent<CharacterController>();
            Assert.NotNull(body);
        }

        AlphaLevel.Mechanism Fixture(string node) =>
            System.Array.Find(game.Visiting.actions,a=>a.parts[0].node==node);

        void Press(AlphaLevel.Mechanism action) => game.TickAlphaLoot(action,true);
        void FinishMotion(AlphaLevel.Mechanism action)
        {
            action.Advance(1,body);
            Physics.SyncTransforms();
            Assert.False(action.Moving,action.label);
            game.TickAlphaLoot(action,false);
        }

        void CheckStockView(AlphaLevel.Mechanism action,Vector3 feet,string file)
        {
            game.PlaceVisitor(feet,90);
            game.transform.LookAt(game.AlphaContents(action).Model);
            Physics.SyncTransforms();
            Assert.AreSame(action,game.Visiting.Focus(body.transform.position,game.transform),file);
            AlphaLevelTests.Capture(game.GetComponent<Camera>(),"live-ship-"+file);
        }

        [Test]
        public void EveryMapUsesStandardLocksWithoutRevealingWhoCarriesTheItem()
        {
            var hint=typeof(Robbery).GetField("alphaHintText",BindingFlags.NonPublic|BindingFlags.Instance);
            for (int map=0;map<AlphaLevel.Maps.Length;map++)
            {
                Enter(map);
                foreach (var cache in game.LiveJob.caches)
                    CollectionAssert.DoesNotContain(cache.pool,"module",game.LiveJob.id);
                foreach (var gate in game.LiveJob.gates)
                {
                    if (gate.requires!=ItemDefinition.StaffKey && gate.requires!=ItemDefinition.StaffCard) continue;
                    var action=game.Visiting.actions[gate.action];
                    game.TickAlphaLoot(action,false);
                    Assert.AreEqual(gate.requires==ItemDefinition.StaffKey ? "Staff key required" : "Staff keycard required",
                        hint.GetValue(game),game.LiveJob.id+" "+action.label);
                }
                game.LeaveAlphaLevel();
            }
        }

        [Test]
        public void RejectsAmbiguousStaffAndEveryUnknownLootCandidateBeforeRolling()
        {
            Enter(0);
            var job=game.LiveJob;
            var crew=job.people;
            var name=crew[1].name;
            crew[1].name=crew[0].name;
            StringAssert.Contains("duplicate role",Assert.Throws<System.InvalidOperationException>(
                ()=>job.Validate(game.Visiting)).Message);
            crew[1].name=name;
            var cache=job.caches[0];
            var pool=cache.pool;
            foreach (var id in new[]{"unknown_loot",ItemDefinition.StaffCard,ItemDefinition.StaffKey})
            {
                cache.pool=new[]{pool[0],id};
                StringAssert.Contains("bad loot",Assert.Throws<System.InvalidOperationException>(
                    ()=>job.Validate(game.Visiting)).Message);
            }
            cache.pool=pool;
            job.Validate(game.Visiting);
        }

        [Test]
        public void LockerPullOpensOnlyTheAimedCompartmentAndKeepsItsNeighboursIntact()
        {
            Enter(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="airport"));
            Assert.True(game.AlphaBag.Receive(ItemInstance.Create(ItemDefinition.StaffKey)));
            var row=System.Array.FindAll(game.Visiting.actions,a=>a.label=="Locker");
            Assert.AreEqual(32,row.Length);
            var taken=new HashSet<ItemInstance>();
            foreach (var locker in row)
            {
                Assert.AreEqual(1,locker.parts.Length);
                var center=locker.parts[0].Solid.bounds.center;
                var normal=Vector3.ProjectOnPlane(locker.at-center,Vector3.up);
                if (Mathf.Abs(normal.x)<Mathf.Abs(normal.z)) normal.z=0;
                else normal.x=0;
                var feet=center+normal.normalized*1.15f;
                feet.y=locker.at.y-.9f;
                game.PlaceVisitor(feet,0);
                game.transform.LookAt(center);
                Physics.SyncTransforms();
                var aimed=game.Visiting.Focus(body.transform.position,game.transform);
                string where=locker.parts[0].node;
                Assert.AreSame(locker,aimed,where);
                var item=game.AlphaContents(locker).Item;
                Press(locker);
                OpenAlphaStorage(game,locker);
                foreach (var neighbour in row)
                    Assert.AreEqual(locker==neighbour,neighbour.Open,where);
                if (taken.Count==0)
                {
                    Assert.True(TransferAlphaStorage(game,locker),where);
                    taken.Add(item);
                }
                else
                {
                    Assert.NotNull(item,where);
                    Assert.False(taken.Contains(item),where);
                    CloseAlphaStorage(game,locker);
                    Assert.AreSame(item,game.AlphaContents(locker).Item,where);
                }
            }
        }

        [UnityTest]
        public IEnumerator CanvasBagsUnzipAndCloseAroundTheirOriginalStock()
        {
            foreach (var node in new[]{"DuffleFlap","CanvasFlap"})
            {
                bool club=node=="DuffleFlap";
                Enter(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id==(club ? "airport" : "train")));
                var bag=Fixture(node);
                var stock=game.AlphaContents(bag);
                var item=stock.Item;
                var camera=game.GetComponent<Camera>();
                var center=bag.at;
                game.PlaceVisitor(club ? new Vector3(11.2f,.03f,12.45f) : new Vector3(-5.73f,.04f,-.34f),0);
                game.transform.LookAt(center);
                Physics.SyncTransforms();
                Assert.AreEqual(2,bag.parts.Length,node);
                var pull=bag.parts[0].Solid.transform.parent.Find(node+"/Zip pull").GetComponent<Renderer>();
                var start=pull.bounds.center;
                AlphaLevelTests.Capture(camera,node+"-closed",warm:true);
                Press(bag);
                bag.Advance(.14f,body);
                Physics.SyncTransforms();
                Assert.Less(pull.bounds.center.x,start.x-.1f,node);
                AlphaLevelTests.Capture(camera,node+"-moving");
                FinishMotion(bag);
                var left=bag.parts[0].Solid.bounds;
                var right=bag.parts[1].Solid.bounds;
                Assert.Greater(right.min.z-left.max.z,.15f,node);
                Assert.Less(Mathf.Max(left.max.y,right.max.y),start.y+.08f,node);
                AlphaLevelTests.Capture(camera,node+"-open");
                OpenAlphaStorage(game,bag);
                CloseAlphaStorage(game,bag);
                Assert.Less(Vector3.Distance(pull.bounds.center,start),.001f,node);
                Assert.AreSame(item,stock.Item);
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EveryCacheRollsOneRealItemAndRevealsItOnItsOwnMechanism()
        {
            var ids=new HashSet<string>();
            for (int map=0;map<AlphaLevel.Maps.Length;map++)
            {
                Enter(map);
                string level=game.LiveJob.id;
                var pack=game.AlphaBag;
                Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.StaffKey)));
                Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.StaffCard)));
                int value=0,storage=0;
                foreach (var action in game.Visiting.actions)
                {
                    if (action.Door) continue;
                    storage++;
                    string where=level+" "+action.parts[0].node;
                    var stock=game.AlphaContents(action);
                    Assert.NotNull(stock,where);
                    var item=stock.Item;
                    CollectionAssert.Contains(((AlphaJob.Cache)stock.Gate).pool,item.definitionId,where);
                    Assert.True(ids.Add(item.uuid),where);
                    Assert.True(item.IsCash || item.IsTool || item.IsJewelry,where);
                    value+=item.Worth;
                    bool display=((AlphaJob.Cache)stock.Gate).glass;
                    Assert.AreNotEqual(ItemDefinition.Cutters,stock.Gate.requires,where);
                    if (display)
                    {
                        Assert.True(stock.Model,where);
                        var center=action.parts[0].Solid.bounds.center;
                        game.PlaceVisitor(new Vector3(center.x,.03f,center.z-.9f),0);
                        game.transform.LookAt(center);
                        Physics.SyncTransforms();
                        game.TickAlphaLoot(action,false,true);
                        Assert.True(action.Open,where);
                    }
                    else Assert.IsNull(stock.Model,where);
                    Press(action);
                    Assert.True(action.Open,where);
                    FinishMotion(action);
                    Assert.True(stock.Model && stock.Model.gameObject.activeInHierarchy,where);
                    Assert.IsNull(stock.Model.GetComponentInChildren<Collider>(),where);
                    var meshes=stock.Model.GetComponentsInChildren<MeshRenderer>();
                    Assert.IsNotEmpty(meshes,where);
                    var bounds=meshes[0].bounds;
                    foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
                    Assert.That(bounds.size.magnitude,Is.InRange(.025f,.285f),where);
                    Assert.LessOrEqual(bounds.size.y,.081f,where);
                    Assert.LessOrEqual(Mathf.Max(bounds.size.x,bounds.size.z),.191f,where);
                    var floor=((AlphaJob.Cache)stock.Gate).rest;
                    Assert.AreNotEqual(Vector3.zero,floor,where);
                    if (action.kind=="drawer") floor+=action.parts[0].slide;
                    var bottom=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    Assert.Less(Vector3.Distance(bottom,floor),.005f,where);
                    Assert.Less(Vector3.Distance(bounds.center,stock.Model.position),.01f,where);
                    if (action.kind=="drawer")
                        Assert.True(stock.Model.IsChildOf(action.parts[0].Solid.transform),where);
                    Assert.AreSame(item,stock.Item);
                    OpenAlphaStorage(game,action);
                    var header=stock.Container.Owner+" "+stock.Container.Title;
                    StringAssert.EndsWith(action.label.ToUpperInvariant(),header,where);
                    Assert.LessOrEqual(stock.Container.Title.Length,13,where);
                    Assert.AreSame(item,stock.Container.Grid.ItemAt(0),where);
                    CloseAlphaStorage(game,action);
                    Assert.AreSame(item,stock.Item,where);
                    Assert.AreEqual(display,action.Open,where);
                }
                Assert.AreEqual(game.LiveJob.caches.Length,storage,level);
                Assert.AreEqual(value,game.AlphaPotential,level);
                Assert.Greater(value,0,level);
                game.LeaveAlphaLevel();
                Assert.Zero(game.AlphaPotential);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator VisitSeedRepeatsDefinitionsWithNewIdentitiesAndNewSeedChangesRolls()
        {
            var first=new List<string>();
            var ids=new HashSet<string>();
            foreach (int seed in new[]{1234,1234,5678})
            {
                Enter(Ship,seed);
                var current=new List<string>();
                foreach (var spec in game.LiveJob.caches)
                {
                    var item=game.AlphaContents(game.Visiting.actions[spec.action]).Item;
                    Assert.True(ids.Add(item.uuid));
                    current.Add(item.definitionId);
                }
                if (first.Count==0) first=current;
                else if (seed==1234) CollectionAssert.AreEqual(first,current);
                else CollectionAssert.AreNotEqual(first,current);
                Assert.False(game.AlphaContents(Fixture("D9Left")).Released);
                Assert.True(game.SpendAlphaCutters());
                Assert.AreEqual(-1,game.AlphaBag.SmallestStack(ItemDefinition.Cutters));
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator StarterDrawerOpensOneInventoryAndNeverDuplicatesOrRerolls()
        {
            Enter(Ship);
            var hatch=Fixture("A1Left");
            game.PlaceVisitor(new Vector3(-17.74f,.03f,-2.25f),90);
            Press(hatch);
            FinishMotion(hatch);
            var drawer=Fixture("A1Tray1");
            game.PlaceVisitor(new Vector3(-15.62f,.185f,-2.25f),90);
            game.transform.LookAt(drawer.at);
            Physics.SyncTransforms();
            Assert.AreSame(drawer,game.Visiting.Focus(body.transform.position,game.transform));
            var stock=game.AlphaContents(drawer);
            var cash=stock.Item;
            Assert.AreEqual(100,cash.Cash);
            int before=game.AlphaBag.LootValue;
            Press(drawer);
            Assert.AreSame(Cue.OpenContainer.Clip(),drawer.Sound.clip);
            drawer.Advance(1,body);
            game.TickAlphaLoot(drawer,false);
            Assert.AreSame(cash,stock.Item,"Continued opening press");
            CheckStockView(drawer,new Vector3(-15.75f,.185f,-2.07f),"A1");
            OpenAlphaStorage(game,drawer);
            game.TickAlphaLoot(drawer,true);
            Assert.AreSame(cash,stock.Item,"Holding E must never take");
            Assert.AreEqual(before,game.AlphaBag.LootValue);
            CloseAlphaStorage(game,drawer);
            Assert.False(drawer.Open);
            Assert.False(stock.Model.gameObject.activeSelf);
            Press(drawer);
            FinishMotion(drawer);
            Assert.True(stock.Model.gameObject.activeSelf);
            Assert.AreSame(cash,stock.Item);
            Assert.True(TransferAlphaStorage(game,drawer));
            Assert.IsNull(stock.Item);
            Assert.IsNull(stock.Model);
            Assert.AreEqual(before+100,game.AlphaBag.LootValue);
            Press(drawer);
            OpenAlphaStorage(game,drawer);
            Assert.Zero(stock.Container.Grid.Count);
            Assert.False(TransferAlphaStorage(game,drawer));
            Assert.AreEqual(before+100,game.AlphaBag.LootValue);
            yield break;
        }

        [UnityTest]
        public IEnumerator BothCredentialsReleaseOnlyTheirGatesAndAllowTheReturnTrip()
        {
            Enter(Ship);
            var pack=game.AlphaBag;
            var card=TakeCredential(game,ItemDefinition.StaffCard);
            var bonded=Fixture("D9Left");
            game.PlaceVisitor(new Vector3(12.1f,.03f,3.25f),90);
            Press(bonded);
            Assert.False(bonded.Open);
            Assert.False(game.AlphaAlerted);
            Assert.False(game.AlphaContents(bonded).Released);
            var key=TakeCredential(game,ItemDefinition.StaffKey);
            Press(bonded);
            Assert.True(bonded.Open);
            Assert.True(game.AlphaAlerted);
            Assert.AreEqual(bonded.at,game.AlphaLastReport);
            FinishMotion(bonded);
            Assert.True(InPack(game,key));
            pack.Discard(pack.SmallestStack(ItemDefinition.StaffKey));
            Assert.False(InPack(game,key));
            game.PlaceVisitor(new Vector3(14.68f,.185f,3.25f),-90);
            Press(bonded);
            FinishMotion(bonded);
            Assert.False(bonded.Open);
            Press(bonded);
            Assert.True(bonded.Open,"Losing the matched key must not strand the player");
            var transit=Fixture("U3Left");
            game.PlaceVisitor(new Vector3(1,5.27f,-2.25f),90);
            Press(transit);
            Assert.False(transit.Open,"An unopened door must check the key again");
            Assert.True(InPack(game,card));
            yield break;
        }

        [UnityTest]
        public IEnumerator DeckPanelSharesOneKitWithTheBondedPrizeButCannotReplaceTheKey()
        {
            Enter(Ship);
            var pack=game.AlphaBag;
            var panel=game.LiveJob.panels[0].at;
            game.PlaceVisitor(new Vector3(-25.2f,.03f,-6.75f),0);
            Physics.SyncTransforms();
            var eye=game.transform.position;
            Assert.True(game.AlphaPanel(new Ray(eye,panel-eye),true),"Reachable from the stern walk");
            Assert.True(game.AlphaBypassed);
            Assert.AreEqual(-1,pack.SmallestStack(ItemDefinition.Cutters));
            game.TickAlphaSecurity(5);
            var door=Fixture("D9Left");
            game.PlaceVisitor(new Vector3(12.1f,.03f,3.25f),90);
            game.transform.LookAt(door.at);
            Physics.SyncTransforms();
            Assert.AreSame(door,game.Visiting.Focus(body.transform.position,game.transform));
            Press(door);
            Assert.False(door.Open,"Cutting power does not unlock a door");
            TakeCredential(game,ItemDefinition.StaffKey);
            Press(door);
            FinishMotion(door);
            Assert.True(door.Open);
            Assert.False(game.AlphaAlerted);
            var lid=Fixture("D9Lid");
            var feet=new Vector3(18.459f,.185f,3.25f);
            game.PlaceVisitor(feet,90);
            game.transform.LookAt(lid.at);
            Physics.SyncTransforms();
            Assert.AreSame(lid,game.Visiting.Focus(feet,game.transform));
            Press(lid);
            FinishMotion(lid);
            Assert.True(lid.Open);
            Assert.False(game.AlphaAlerted,"The bypass covers both door and prize sensor");
            CheckStockView(lid,feet,"D9");
            int value=pack.LootValue;
            int prize=game.AlphaContents(lid).Item.Worth;
            Assert.True(TransferAlphaStorage(game,lid));
            Assert.AreEqual(value+prize,pack.LootValue);
            Assert.Greater(prize,100);
            Assert.AreEqual(-1,pack.SmallestStack(ItemDefinition.Cutters));
            yield break;
        }

        [UnityTest]
        public IEnumerator StorageLeavesCuttersAloneAndFullPackPreservesPrize()
        {
            Enter(Ship);
            var pack=game.AlphaBag;
            var pockets=(Backpack)typeof(Robbery).GetField("pockets",BindingFlags.Instance|BindingFlags.NonPublic)
                .GetValue(game);
            Assert.True(pack.QuickTransfer(pack.SmallestStack(ItemDefinition.Cutters),pockets));
            var box=Fixture("D9Lid");
            var stock=game.AlphaContents(box);
            var prize=stock.Item;
            var part=box.parts[0];
            game.PlaceVisitor(part.box.center-Vector3.up*.8f,0);
            Press(box);
            Assert.True(box.Open);
            Assert.True(stock.Released);
            Assert.True(Physics.GetIgnoreCollision(part.Solid,body));
            FinishMotion(box);
            CloseAlphaStorage(game,box);
            Assert.False(box.Open);
            game.PlaceVisitor(new Vector3(17.86061f,.185f,3.25f),90);
            game.Visiting.Advance(.02f,body);
            Assert.False(Physics.GetIgnoreCollision(part.Solid,body));
            Press(box);
            Assert.True(box.Open);
            FinishMotion(box);
            Assert.True(game.AlphaAlerted);
            Assert.AreEqual(1,pockets.UnitsOf(ItemDefinition.Cutters));
            while (pack.Used<pack.Width*pack.Height)
                Assert.True(pack.PlaceIntact(ItemInstance.Create("module")));
            Assert.False(TransferAlphaStorage(game,box));
            Assert.AreSame(prize,stock.Item);
            Assert.False(box.Open);
            pack.Discard(pack.SmallestStack("module"));
            Press(box);
            Assert.True(TransferAlphaStorage(game,box));
            Assert.IsNull(stock.Item);
            Assert.AreSame(prize,pack.ItemAt(pack.SmallestStack("GoldBar")));
            yield break;
        }
    }
}
#endif
