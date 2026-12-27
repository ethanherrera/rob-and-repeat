#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaPocketsTests : AlphaVisitTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        Robbery game;
        WeaponView weapons;
        StashScreen stash;
        static T Read<T>(object owner,string field) =>
            (T)owner.GetType().GetField(field,Private).GetValue(owner);

        [UnitySetUp]
        public IEnumerator LoadTitle()
        {
            if(Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            Assert.NotNull(game);
        }

        [TearDown]
        public void Leave()
        {
            if(game && game.Visiting!=null) game.LeaveAlphaLevel();
        }

        void Enter(int index)
        {
            game.EnterAlphaJob(index,1234);
            Assert.NotNull(game.LiveJob);
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            weapons=Read<WeaponView>(game,"weapons");
            stash=Read<StashScreen>(game,"stash");
            Physics.SyncTransforms();
        }

        static int IndexOf(Backpack grid,string id)
        {
            for(int i=0;i<grid.Count;i++)
                if(grid.ItemAt(i).definitionId==id) return i;
            return -1;
        }

        [UnityTest]
        public IEnumerator AllMapsStockDistinctStaffAndTransferRealCredentialsOnce()
        {
            var identifiers=new HashSet<string>();
            for(int map=0;map<AlphaLevel.Maps.Length;map++)
            {
                Enter(map);
                string level=game.LiveJob.id;
                var cast=game.alphaPeople;
                Assert.AreEqual(game.LiveJob.people.Length,cast.Count,level);
                int keys=0,cards=0;
                var actions=Read<InventoryActions>(game,"inventoryActions");
                foreach(var person in cast)
                {
                    var grid=person.Inventory.Grid;
                    Assert.True(grid.IsPocket,level);
                    Assert.Greater(grid.Count,0,person.Spec.name);
                    for(int j=grid.Count-1;j>=0;j--)
                    {
                        var item=grid.ItemAt(j);
                        Assert.True(identifiers.Add(item.uuid),level);
                        if (!item.UnlocksLocation) continue;
                        Assert.AreEqual(person.Spec.name,item.AlphaOwner,level);
                        Assert.AreEqual(item.definitionId==ItemDefinition.StaffKey ? "Staff key" : "Staff keycard",
                            item.AccessName,person.Spec.name);
                        if (!item.AlphaRestricted) Assert.AreEqual(person.Spec.credential,item.definitionId);
                        else
                        {
                            bool hadOrdinary=game.AlphaHas(item.definitionId);
                            Assert.True(actions.Quick(grid,j,game.AlphaBag));
                            Assert.True(game.HoldingAlphaToken(item),item.AccessName);
                            Assert.AreEqual(hadOrdinary,game.AlphaHas(item.definitionId),item.AccessName);
                            int slot=0;
                            while(game.AlphaBag.ItemAt(slot)!=item) slot++;
                            Assert.True(game.AlphaBag.QuickTransfer(slot,new Backpack()));
                            Assert.False(game.HoldingAlphaToken(item));
                        }
                    }
                    var id=person.Spec.credential;
                    if(string.IsNullOrEmpty(id)) continue;
                    Assert.True(person.Spec.staff && !person.Spec.guard,level);
                    if(id==ItemDefinition.StaffKey) keys++;
                    if(id==ItemDefinition.StaffCard) cards++;
                    Aim(person,1.15f);
                    Assert.True(Tick(),level+" rear focus on "+person.Spec.name);
                    Assert.AreEqual("Pickpocket",Read<string>(game,"alphaHintText"),level);
                    Assert.AreEqual("Knock out",Read<string>(game,"alphaSecondary"),level);
                    Assert.False(stash.Open);
                    int index=IndexOf(grid,id);
                    Assert.GreaterOrEqual(index,0,person.Spec.name);
                    var access=grid.ItemAt(index);
                    Assert.False(game.AlphaHas(id));
                    Assert.False(actions.Quick(grid,index,Backpack.Protected()));
                    Assert.AreSame(access,grid.ItemAt(index));
                    Assert.True(actions.Quick(grid,index,game.AlphaBag),level);
                    Assert.AreEqual(-1,IndexOf(grid,id),level);
                    Assert.True(game.AlphaHas(id));
                    Assert.AreSame(access,game.AlphaBag.ItemAt(IndexOf(game.AlphaBag,id)));
                }
                Assert.AreEqual(1,keys,level);
                Assert.AreEqual(1,cards,level);
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        void EnterAirport()
        {
            Enter(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="airport"));
            Equip(WeaponType.Fists);
        }

        Robbery.AlphaActor Clerk()
        {
            EnterAirport();
            var clerk=game.alphaPeople.Find(a=>a.Spec.credential==ItemDefinition.StaffCard);
            Assert.NotNull(clerk);
            return clerk;
        }

        void Equip(WeaponType weapon)
        {
            weapons.Select(weapon);
            for(int i=0;i<35 && !weapons.HandsFree;i++) weapons.AdvancePose(.02f);
            Assert.AreEqual(weapon,weapons.ThreatWeapon);
        }

        void Aim(Robbery.AlphaActor person,float behind)
        {
            var feet=person.Spec.route[0]-person.Facing*behind;
            game.PlaceVisitor(feet,0);
            Physics.SyncTransforms();
            game.transform.LookAt(person.Body.bounds.center);
        }

        bool Tick(bool hostile=false,bool grab=false) =>
            game.TickAlphaPockets(new Ray(game.transform.position,game.transform.forward),hostile,grab,grab);

        [UnityTest]
        public IEnumerator FrontDistanceAndCoverBlockTheftThenRearOpensTheOriginalGrid()
        {
            var clerk=Clerk();
            var grid=clerk.Inventory.Grid;
            int count=grid.Count;
            Aim(clerk,-1.1f);
            Tick(hostile:true,grab:true);
            Assert.False(weapons.Bashing);
            Assert.False(stash.Open);
            Aim(clerk,2.3f);
            Tick(hostile:true);
            Assert.False(stash.Open);
            Aim(clerk,1.15f);
            var screen=new GameObject("Cover test");
            try
            {
                screen.transform.position=(game.transform.position+clerk.Body.bounds.center)*.5f;
                screen.AddComponent<BoxCollider>().size=Vector3.one*.3f;
                Physics.SyncTransforms();
                Tick(hostile:true);
                Assert.False(stash.Open);
            }
            finally
            {
                screen.SetActive(false);
                Object.Destroy(screen);
                Physics.SyncTransforms();
            }
            Assert.True(Tick());
            Assert.False(stash.Open);
            Assert.True(Tick(hostile:true));
            Assert.True(stash.Open);
            Assert.False(game.AlphaAlerted,"A hidden rear search should not identify the player");
            Assert.AreSame(grid,Read<Backpack>(stash,"source"));
            Assert.AreEqual(count,grid.Count);
            Assert.False(Tick(hostile:true),"Paused search consumed another action");
            int card=IndexOf(grid,ItemDefinition.StaffCard);
            var item=grid.ItemAt(card);
            var cell=StashScreen.Slot(grid,grid[card]).center;
            // Use the same focus and device setup as the in-game pocket test.
            // Devices created before enabling background input can start disabled.
            yield return null;
            yield return null;
            Assert.True(stash.Open);
            var background=InputSystem.settings.backgroundBehavior;
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                void Click(MouseState buttons)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));
                    InputSystem.QueueStateEvent(mouse,buttons);
                    InputSystem.Update();
                    stash.Tick(keyboard,mouse,cell);
                }
                Click(new MouseState().WithButton(MouseButton.Left));
                Assert.True(mouse.leftButton.wasPressedThisFrame,"Mouse down");
                Assert.True(keyboard.shiftKey.isPressed,"Shift");
                Assert.True(Read<bool>(stash,"quickPending"),"Card selected for transfer");
                Assert.AreEqual(count,grid.Count);
                Click(default);
                Assert.True(mouse.leftButton.wasReleasedThisFrame,"Mouse up");
                Assert.AreEqual(count-1,grid.Count);
                Assert.AreEqual(-1,IndexOf(grid,ItemDefinition.StaffCard));
                Assert.AreSame(item,game.AlphaBag.ItemAt(IndexOf(game.AlphaBag,ItemDefinition.StaffCard)));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
            }
        }

        [Test]
        public void TakingTheGuardsPistolRemovesTheWeaponFromCombat()
        {
            EnterAirport();
            var guard=game.alphaPeople.Find(a=>a.Spec.guard);
            var resistance=guard.Rig.Resistance;
            var gun=resistance.CarriedWeapon;
            int rounds=resistance.Rounds;
            Assert.True(resistance.Armed);
            Assert.Greater(rounds,0);
            Aim(guard,.95f);
            Assert.True(Tick(hostile:true));
            Assert.True(stash.Open);
            var grid=Read<Backpack>(stash,"source");
            Assert.AreSame(guard.Inventory.Grid,grid);
            int index=IndexOf(grid,ItemDefinition.Pistol);
            Assert.GreaterOrEqual(index,0);
            Assert.AreSame(gun,grid.ItemAt(index));
            var actions=Read<InventoryActions>(game,"inventoryActions");
            Assert.True(actions.Quick(grid,index,game.AlphaBag));
            Assert.AreEqual(-1,IndexOf(grid,ItemDefinition.Pistol));
            Assert.AreSame(gun,game.AlphaBag.ItemAt(IndexOf(game.AlphaBag,ItemDefinition.Pistol)));
            Assert.False(resistance.Armed);
            Assert.False(resistance.Fire());
            Assert.AreEqual(rounds,resistance.Rounds);
        }

        [Test]
        public void AirportCardOpensTheArchiveAndTheOtherCarriersKeyUnlocksTheBullion()
        {
            var clerk=Clerk();
            var server=game.alphaPeople.Find(a=>a.Spec.credential==ItemDefinition.StaffKey);
            var level=game.Visiting;
            var player=Read<CharacterController>(game,"player");
            var actions=Read<InventoryActions>(game,"inventoryActions");
            var archive=System.Array.Find(level.actions,a=>a.label=="Archive door");
            var chest=System.Array.Find(level.actions,a=>a.inspection==64);
            void TakeCredential(Robbery.AlphaActor person)
            {
                var grid=person.Inventory.Grid;
                int index=IndexOf(grid,person.Spec.credential);
                Assert.True(actions.Quick(grid,index,game.AlphaBag));
                Assert.False(person.Rig.CarriesCredential);
            }
            void Approach(AlphaLevel.Mechanism action,Vector3 feet)
            {
                game.PlaceVisitor(feet,0);
                game.transform.LookAt(action.at);
                Physics.SyncTransforms();
                Assert.AreSame(action,level.Focus(feet,game.transform));
            }
            Approach(archive,new Vector3(69,.08f,4.2f));
            game.TickAlphaLoot(archive,true);
            Assert.False(archive.Open);
            TakeCredential(clerk);
            game.TickAlphaLoot(archive,true);
            Assert.True(archive.Open);
            level.Advance(.6f,player);
            Approach(chest,new Vector3(69.25f,.143f,8.478f));
            game.TickAlphaLoot(chest,true);
            Assert.False(chest.Open,"The archive card should not open the inner chest");
            Assert.False(stash.Open);
            TakeCredential(server);
            game.TickAlphaLoot(chest,true);
            Assert.True(chest.Open);
            var stock=game.AlphaContents(chest);
            var prize=stock.Item;
            Assert.AreEqual("GoldBar",prize.definitionId);
            OpenAlphaStorage(game,chest);
            Assert.True(stash.Open);
            var source=Read<Backpack>(stash,"source");
            Assert.AreSame(prize,source.ItemAt(0));
            Assert.AreEqual(-1,IndexOf(game.AlphaBag,prize.definitionId));
            CloseAlphaStorage(game,chest);
            Assert.False(stash.Open || chest.Open || chest.Moving);
            Assert.AreSame(prize,stock.Item);
            Approach(chest,new Vector3(69.25f,.143f,8.478f));
            game.TickAlphaLoot(chest,true);
            Assert.True(chest.Open);
            Assert.True(TransferAlphaStorage(game,chest));
            Assert.False(stash.Open || chest.Open || chest.Moving);
            Assert.IsNull(stock.Item);
            Assert.AreSame(prize,game.AlphaBag.ItemAt(IndexOf(game.AlphaBag,prize.definitionId)));
        }

        [Test]
        public void CameraReportsAnIllegalSearchOnlyWhenTheGridOpens()
        {
            Clerk();
            var server=game.alphaPeople.Find(a=>a.Spec.credential==ItemDefinition.StaffKey);
            Aim(server,1.15f);
            game.TickAlphaSecurity(.2f);
            Assert.True(game.AlphaInView);
            Assert.True(Tick());
            Assert.False(game.AlphaAlerted,"Looking at someone is not a theft");
            Assert.True(Tick(hostile:true));
            Assert.True(stash.Open);
            Assert.True(game.AlphaAlerted);
            Assert.AreSame(server.Inventory.Grid,Read<Backpack>(stash,"source"));
        }

        [Test]
        public void KnifeThreatRespectsFloorDistanceAndLeavesTheCardInPlace()
        {
            var clerk=Clerk();
            Equip(WeaponType.Knife);
            Aim(clerk,-(Store.KnifeThreatRange+.35f));
            Assert.False(Tick(hostile:true));
            Assert.False(clerk.Alert);
            Aim(clerk,-(Store.KnifeThreatRange-.15f));
            Assert.True(Tick(hostile:true));
            Assert.True(clerk.Alert || clerk.Down);
            Assert.False(stash.Open);
            Assert.GreaterOrEqual(IndexOf(clerk.Inventory.Grid,ItemDefinition.StaffCard),0);
        }

        [Test]
        public void BashRechecksAimAtImpactAndDownedSearchKeepsTheCard()
        {
            var clerk=Clerk();
            var original=clerk.Inventory;
            Aim(clerk,1.1f);
            Assert.True(Tick(grab:true));
            Assert.True(weapons.Bashing);
            Assert.False(clerk.Down);
            game.transform.rotation=Quaternion.LookRotation(-game.transform.forward);
            for(int i=0;i<30;i++) weapons.AdvancePose(.02f);
            Assert.False(clerk.Down,"Turning away must cancel contact");
            Aim(clerk,1.1f);
            Assert.True(Tick(grab:true));
            for(int i=0;i<30;i++) weapons.AdvancePose(.02f);
            Assert.True(clerk.Down);
            Assert.AreSame(original,clerk.Inventory);
            Assert.True(original.Body);
            Physics.SyncTransforms();
            Assert.IsNull(game.AlphaRoot.GetComponent<BloodEffects>(),"Nonlethal bash");
            game.transform.LookAt(original.Body.Center);
            Assert.True(Tick(grab:true));
            Assert.IsNull(Read<CashierRagdoll>(game,"dragBody"),"Keep the card reachable");
            Assert.True(Tick(hostile:true));
            Assert.True(stash.Open);
            Assert.AreSame(original.Grid,Read<Backpack>(stash,"source"));
            int slot=IndexOf(original.Grid,ItemDefinition.StaffCard);
            Assert.GreaterOrEqual(slot,0);
            Assert.True(original.Grid.QuickTransfer(slot,game.AlphaBag));
            stash.Close();
            typeof(Robbery).GetMethod("FinishStash",Private).Invoke(game,null);
            game.TickAlphaPeople(.02f);
            Assert.False(clerk.Anchor);
            Assert.True(Tick());
            Assert.AreEqual("Hold to drag",Read<string>(game,"alphaSecondary"));
            Assert.True(Tick(grab:true));
            Assert.AreSame(original.Body,Read<CashierRagdoll>(game,"dragBody"));
            Assert.True(Tick());
            Assert.IsNull(Read<CashierRagdoll>(game,"dragBody"));
        }

        [Test]
        public void DrawnPistolThreatensFromTheFrontWithoutFiringOrOpeningPockets()
        {
            var clerk=Clerk();
            Aim(clerk,-1.3f);
            Assert.False(clerk.Alert);
            Equip(WeaponType.Pistol);
            int rounds=weapons.Ammo.Total;
            Assert.True(Tick(hostile:true));
            Assert.True(clerk.Alert || clerk.Down);
            Assert.False(stash.Open);
            Assert.AreEqual(rounds,weapons.Ammo.Total);
        }
    }
}
#endif
