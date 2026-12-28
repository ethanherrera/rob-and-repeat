using System.Collections;
using System.Reflection;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class ControllerTests
    {
        Random.State previousRandom;
        [SetUp] public void PreserveRandom()=>previousRandom=Random.state;
        [TearDown] public void RestoreRandom()=>Random.state=previousRandom;

        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        Robbery game;
        Gamepad pad;
        Keyboard keyboard;
        Mouse mouse;
        object Read(string field)=>typeof(Robbery).GetField(field,Private).GetValue(game);
        void Invoke(string method,params object[] args)=>typeof(Robbery).GetMethod(method,Private).Invoke(game,args);
        void Mode(string name)=>Invoke("SetMode",System.Enum.Parse(Read("mode").GetType(),name));
        void Input(GamepadState state,bool scroll=false)
        {
            InputSystem.QueueStateEvent(pad,state);
            InputSystem.Update();
            Pad.Poll(keyboard,mouse,scroll);
            Invoke("HandleInput",keyboard,mouse);
        }
        void Press(GamepadButton button){Input(new GamepadState(button));Input(default);}
        void AssertMode(string name)=>Assert.AreEqual(name,Read("mode").ToString());

        void CheckJewelryFocus(Backpack pack)
        {
            Rect Focus()=>(Rect)typeof(Robbery).GetProperty("JewelFocus",Private).GetValue(game);
            foreach(string id in new[]{"jewel_pouch","jewel_roll","jewel_case"})
            {
                Assert.True(pack.Receive(ItemInstance.Create(id)));
                Invoke("InspectJewelry",pack,pack.Count-1);
                Press(GamepadButton.DpadRight);
                var slot=(Rect)typeof(Robbery).GetMethod("EntrySlot",Private).Invoke(game,new object[]{1});
                Assert.AreEqual(slot,Focus(),id);
                Assert.AreEqual(slot.center,Read("menuPointer"));
                Press(GamepadButton.LeftShoulder);
                var duffle=(Rect)typeof(Robbery).GetMethod("OwnerSlot",Private).Invoke(game,new object[]{pack[0]});
                Assert.AreEqual(duffle,Focus());
                Press(GamepadButton.DpadDown);
                Assert.AreEqual(duffle.width/2,Focus().width);
                Assert.AreEqual(Focus().center,Read("menuPointer"));
                Press(GamepadButton.East);
                Assert.IsNull(Read("jewelGrid"));
                pack.Discard(pack.Count-1);
            }
        }

        void CheckMagazineDrag(Backpack pack,ItemInstance magazine)
        {
            var key=(int)typeof(Robbery).GetProperty("PistolKey",Private).GetValue(game);
            var socket=(Rect)typeof(Robbery).GetMethod("MagazineRect",BindingFlags.NonPublic|BindingFlags.Static)
                .Invoke(null,new object[]{key});
            var empty=Robbery.ScreenSlot(new RectInt(4,4,1,1)).center+Vector2.right*Robbery.BackpackOffset;
            void Drag(string handler,Vector2 point,bool down)
            {
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,down));
                InputSystem.Update();
                typeof(Robbery).GetField("menuPointer",Private).SetValue(game,point);
                Invoke(handler,mouse,InventoryCommand.None);
            }
            Drag("HandleWeaponDrag",socket.center,true);
            Drag("HandleWeaponDrag",empty,false);
            Assert.IsNull(GameSession.Current.equippedMagazine);
            Assert.AreSame(magazine,pack.ItemAt(pack.Count-1));
            Drag("HandleDrag",empty,true);
            Drag("HandleDrag",socket.center,false);
            Assert.AreSame(magazine,GameSession.Current.equippedMagazine);
        }

        void CheckContainerTransfers(StashScreen stash,Backpack pack,ControllerGrid grid)
        {
            int alerts=0;
            var drawer=new Pockets("SHOP","DRAWER",ContainerAccess.MonitoredStock);
            Assert.False(drawer.WarnOnSearch);
            drawer.Give(ItemDefinition.Cash);
            Assert.True(drawer.WarnOnSearch);
            Assert.False(drawer.IllegalSearch);
            Assert.True(InventoryActions.TransfersContents(drawer.Grid.ItemAt(0).Primary));
            var emptyPack=new Backpack();
            int thefts=0;
            stash.ShowPockets(emptyPack,drawer,()=>thefts++);
            Assert.True(drawer.Grid.Separate(0));
            stash.Close();
            Assert.Zero(thefts,"Splitting inside the drawer");
            stash.ShowPockets(emptyPack,drawer,()=>thefts++);
            Assert.True(drawer.Grid.QuickTransfer(0,emptyPack));
            stash.Close();
            Assert.AreEqual(1,thefts,"Removing half of a cash stack");
            Assert.AreEqual(50,emptyPack.Value);
            Assert.AreEqual(50,drawer.Grid.Value);
            var shelf=new Pockets("STORE","SHELF",ContainerAccess.PublicStock);
            shelf.Give("chocolate");
            shelf.Give("batteries");
            shelf.Give("lighter");
            Assert.False(shelf.IllegalSearch);
            Assert.False(shelf.IllegalTake);
            Assert.False(shelf.WarnOnSearch);
            Assert.True(new Pockets("CUSTOMER").IllegalSearch);
            Assert.False(new Pockets("STORE","DROP-OFF",ContainerAccess.Delivery).IllegalTake);
            stash.ShowPockets(pack,shelf,()=>alerts++);
            stash.Close();
            Assert.Zero(alerts);
            stash.ShowPockets(pack,shelf,()=>alerts++);
            Mode("Stash");
            Input(default);
            Assert.AreSame(shelf.Grid,grid.Target);
            var first=shelf.Grid.ItemAt(0);
            Press(GamepadButton.South);
            Assert.True(grid.Held);
            Press(GamepadButton.DpadLeft);
            Assert.True(grid.Target.IsProtected);
            Press(GamepadButton.DpadLeft);
            Press(GamepadButton.DpadLeft);
            Assert.AreSame(pack,grid.Target);
            Assert.AreEqual(pack.Width-1,grid.Cell.x);
            for(int row=1;row<pack.Height;row++)Press(GamepadButton.DpadDown);
            Press(GamepadButton.South);
            Assert.False(grid.Held);
            Assert.AreSame(first,pack.ItemAt(grid.At));
            Press(GamepadButton.DpadRight);
            Assert.AreSame(shelf.Grid,grid.Target);
            grid.Focus(shelf.Grid,0);
            Press(GamepadButton.West);
            Assert.AreSame(shelf.Grid,grid.Target);
            Assert.AreEqual(1,shelf.Grid.Count);
            Press(GamepadButton.East);
            Assert.Zero(alerts);

            void MouseAt(Vector2 point,bool down)
            {
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,down));
                InputSystem.Update();
                stash.Tick(keyboard,mouse,point);
            }
            stash.ShowPockets(pack,shelf,()=>alerts++);
            var from=StashScreen.Slot(shelf.Grid,shelf.Grid[0]).center;
            var to=StashScreen.Slot(pack,new RectInt(3,4,1,1)).center;
            MouseAt(from,true);
            MouseAt(Vector2.zero,true);
            MouseAt(to,false);
            Assert.Zero(shelf.Grid.Count);
            stash.Close();
            Assert.Zero(alerts);

            foreach(var source in Merchandise.All.sources)
            {
                var stock=new Pockets(source.site,source.fixture,source.Access);
                bool publicAisle=source.fixture is "Shelves" or "Coolers";
                Assert.AreEqual(source.restricted,stock.IllegalSearch,source.fixture);
                Assert.AreEqual(!publicAisle,stock.IllegalTake,source.fixture);
                stock.Give(source.Roll(new System.Random(12),0));
                Assert.AreEqual(!publicAisle,stock.WarnOnSearch,source.fixture);
                int reports=0;
                var empty=new Backpack();
                stash.ShowPockets(empty,stock,()=>reports++);
                stash.Close();
                Assert.Zero(reports);
                stash.ShowPockets(empty,stock,()=>reports++);
                Assert.True(stock.Grid.QuickTransfer(0,empty));
                stash.Close();
                Assert.AreEqual(publicAisle || source.restricted ? 0 : 1,reports,source.site+" "+source.fixture);
            }
        }

        void CheckComputerTabClicks()
        {
            void MouseAt(Vector2 point,bool down)
            {
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,down));
                InputSystem.Update();
                Pad.Poll(keyboard,mouse,true);
                if(Pad.Changed)Invoke("CancelControllerInput");
                typeof(Robbery).GetField("menuPointer",Private).SetValue(game,point);
                Invoke("HandleInput",keyboard,mouse);
                Assert.False(Pad.Active);
            }
            void ClickEnd(Vector2 point,int product,bool guide)
            {
                var oldProduct=Read("product");
                var oldGuide=Read("browsingGuide");
                foreach(bool dragOff in new[]{true,false})
                {
                    Press(GamepadButton.RightStick);
                    Assert.True(Pad.Active);
                    MouseAt(point,true);
                    Assert.NotNull(Read("pressedButton"));
                    if(dragOff)MouseAt(Vector2.zero,true);
                    MouseAt(dragOff ? Vector2.zero : point,false);
                    Assert.AreEqual(dragOff ? oldProduct : product,Read("product"));
                    Assert.AreEqual(dragOff ? oldGuide : guide,Read("browsingGuide"));
                }
            }
            // First mouse press lands where the controller glyph was drawn.
            ClickEnd(new Vector2(488,-280),6,false);
            ClickEnd(new Vector2(-391,-280),0,false);
            ClickEnd(new Vector2(-28,-368),0,true);
            ClickEnd(new Vector2(-606,-368),0,false);
        }

        IEnumerator CheckRobmeDpad()
        {
            var previous=pad;
            int icons=Pad.Icons;
            foreach(bool sony in new[]{true,false})
            {
                pad=sony ? InputSystem.AddDevice<DualShockGamepad>() : InputSystem.AddDevice<XInputController>();
                try
                {
                    Pad.Begin();
                    Pad.Icons=0;
                    Mode("Robme");
                    Input(default);
                    Press(GamepadButton.DpadRight);
                    Assert.AreEqual(sony,Pad.Sony);
                    Assert.AreEqual(1,Read("bagChoice"));
                    foreach(var button in new[]{GamepadButton.DpadUp,GamepadButton.DpadDown})
                    {
                        Press(button);
                        Assert.AreEqual(0,Read("product"),button+" tap");
                        var held=new GamepadState(button);
                        Input(held);
                        Assert.AreNotEqual(0,Pad.Y);
                        Assert.AreEqual(0,Read("product"),button+" second press");
                        yield return new WaitForSecondsRealtime(.4f);
                        Input(held);
                        Input(default);
                        Assert.AreEqual(0,Read("product"),button+" hold");
                        Assert.AreEqual(1,Read("bagChoice"));
                    }
                    Press(GamepadButton.DpadLeft);
                    Assert.AreEqual(0,Read("bagChoice"));
                    Input(new GamepadState{leftStick=Vector2.down});
                    Input(default);
                    Assert.AreEqual(1,Read("product"));
                    Input(new GamepadState(GamepadButton.DpadDown){rightStick=Vector2.up},scroll:true);
                    Input(default);
                    Assert.AreEqual(0,Read("product"),"Right-stick scroll takes priority over the D-pad");
                    CheckComputerTabClicks();
                    Press(GamepadButton.East);
                    AssertMode("Playing");
                }
                finally
                {
                    InputSystem.RemoveDevice(pad);
                    pad=previous;
                    Pad.Begin();
                    Pad.Icons=icons;
                }
            }
        }

        IEnumerator CheckTypewriterDelete()
        {
            var manager=typeof(GameSession).GetField("manager",BindingFlags.Static|BindingFlags.NonPublic);
            var previous=manager.GetValue(null);
            int icons=Pad.Icons;
            var root=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N"));
            var saves=new SaveManager(root);
            string FileAt(string name)=>Path.Combine(root,name+".json");
            void Pending(string action)=>Assert.AreEqual(action,Read("pendingSlotAction").ToString());
            IEnumerator HoldNorth()
            {
                Input(new GamepadState(GamepadButton.North));
                Pending("None");
                yield return new WaitForSecondsRealtime(.45f);
                Input(new GamepadState(GamepadButton.North));
                Input(default);
            }
            try
            {
                manager.SetValue(null,saves);
                foreach(bool sony in new[]{true,false})
                {
                    InputSystem.RemoveDevice(pad);
                    pad=sony ? InputSystem.AddDevice<DualShockGamepad>() : InputSystem.AddDevice<XInputController>();
                    Pad.Begin();
                    Pad.Icons=0;
                    Input(default);
                    Assert.AreEqual(sony?"Triangle":"Y",ControllerPrompts.Label("NORTH",Pad.Sony));
                    foreach(int slot in new[]{1,2})
                        for(int copy=0;copy<2;copy++)
                            Assert.True(saves.TrySave(GameSaveData.NewCareer(),saves.Inspect(slot)));
                    var primary=File.ReadAllBytes(FileAt("career"));
                    var backup=File.ReadAllBytes(FileAt("career.backup"));
                    var other=File.ReadAllBytes(FileAt("career-2"));
                    var otherBackup=File.ReadAllBytes(FileAt("career-2.backup"));
                    // North already down before entry must not arm the new menu.
                    Input(new GamepadState(GamepadButton.North));
                    Mode("SaveGame");
                    yield return HoldNorth();
                    Pending("None");

                    // Changing to another populated row cancels the original hold.
                    Input(new GamepadState(GamepadButton.North));
                    Input(new GamepadState(GamepadButton.North,GamepadButton.DpadDown));
                    Assert.AreEqual(1,Read("slotIndex"));
                    yield return HoldNorth();
                    Pending("None");
                    Press(GamepadButton.DpadUp);
                    Assert.AreEqual(0,Read("slotIndex"));
                    Press(GamepadButton.North);
                    Pending("None");
                    yield return HoldNorth();
                    Pending("Delete");
                    Press(GamepadButton.East);
                    Pending("None");
                    AssertMode("SaveGame");
                    Press(GamepadButton.DpadUp);
                    Assert.AreEqual(2,Read("slotIndex"));
                    yield return HoldNorth();
                    Pending("None");
                    Press(GamepadButton.DpadDown);
                    Press(GamepadButton.RightShoulder);
                    yield return HoldNorth();
                    Pending("None");
                    Press(GamepadButton.East);
                    AssertMode("Playing");

                    // Fresh press on the first menu poll, without an intervening neutral frame.
                    Mode("SaveGame");
                    Input(new GamepadState(GamepadButton.North));
                    Pending("None");
                    yield return new WaitForSecondsRealtime(.45f);
                    Input(new GamepadState(GamepadButton.North));
                    Input(default);
                    Pending("Delete");
                    CollectionAssert.AreEqual(primary,File.ReadAllBytes(FileAt("career")));
                    CollectionAssert.AreEqual(backup,File.ReadAllBytes(FileAt("career.backup")));
                    Press(GamepadButton.South);
                    Pending("None");
                    Assert.False(File.Exists(FileAt("career")));
                    Assert.False(File.Exists(FileAt("career.backup")));
                    CollectionAssert.AreEqual(other,File.ReadAllBytes(FileAt("career-2")));
                    CollectionAssert.AreEqual(otherBackup,File.ReadAllBytes(FileAt("career-2.backup")));
                    Press(GamepadButton.East);
                }

                Mode("SaveGame");
                void KeyPress(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                    Input(default);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    Input(default);
                }
                KeyPress(Key.DownArrow);
                KeyPress(Key.Delete);
                Pending("Delete");
                KeyPress(Key.Escape);
                Pending("None");
                var trash=(Rect)typeof(Robbery).GetMethod("TrashArea",BindingFlags.Static|BindingFlags.NonPublic)
                    .Invoke(null,new object[]{1});
                typeof(Robbery).GetField("menuPointer",Private).SetValue(game,trash.center);
                foreach(bool down in new[]{true,false})
                {
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,down));
                    Input(default);
                }
                Pending("Delete");
                KeyPress(Key.Escape);
                Pending("None");
                KeyPress(Key.Escape);
                AssertMode("Playing");
            }
            finally
            {
                manager.SetValue(null,previous);
                if(pad.added)InputSystem.RemoveDevice(pad);
                pad=InputSystem.AddDevice<Gamepad>();
                Pad.Begin();
                Pad.Icons=icons;
                if(Directory.Exists(root))Directory.Delete(root,true);
            }
        }

        [UnityTest]
        public IEnumerator GarageGridAndComputerUseTheSameGamepad()
        {
            if(Application.productName!="RobAndRepeatRegression")Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Current;
            var data=GameSaveData.NewCareer();
            GameSession.Reattach(data);
            var background=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            // Keep physical pads from competing with injected input in this isolated player.
            var otherPads=new System.Collections.Generic.List<Gamepad>();
            foreach(var other in Gamepad.all)
                if(other.enabled)otherPads.Add(other);
            foreach(var other in otherPads)InputSystem.DisableDevice(other,keepSendingEvents:true);
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            pad=InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return SceneManager.LoadSceneAsync("Garage");
                yield return null;
                game=Object.FindAnyObjectByType<Robbery>();
                ((JobTravel)Read("travel")).Release();
                Input(default);
                AssertMode("Playing");
                Input(new GamepadState(GamepadButton.RightStick));
                Assert.True(pad.rightStickButton.isPressed,"Device ignored injected button");
                Assert.True(Pad.R3,"Stick press did not reach input layer");
                Assert.IsTrue((bool)Read("crouched"),"Press did not toggle crouch");
                Input(default);
                Assert.IsTrue((bool)Read("crouched"),"Release toggled crouch");
                Press(GamepadButton.East);
                Assert.False((bool)Read("crouched"));
                AssertMode("Playing");
                typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
                typeof(Robbery).GetField("capturePending",Private).SetValue(game,true);
                Assert.True((bool)typeof(Robbery).GetProperty("CrosshairVisible",Private).GetValue(game));
                Input(new GamepadState(GamepadButton.RightShoulder));
                Assert.True(Pad.Jump);
                Input(default);
                Input(new GamepadState(GamepadButton.LeftShoulder));
                Assert.True(Pad.LeftHeld && !Pad.Jump);
                Input(default);
                Press(GamepadButton.DpadRight);
                var weapon=(WeaponView)Read("weapons");
                Assert.AreEqual(WeaponType.Pistol,weapon.SelectedSlot);
                Input(new GamepadState(GamepadButton.North));
                Assert.AreEqual(PlayerMotion.WalkSpeed,game.GroundSpeed(false,false,false));
                Assert.True(Pad.Hostile && !Pad.Interact);
                yield return new WaitForSecondsRealtime(.4f);
                Assert.True(pad.buttonNorth.isPressed);
                Assert.AreEqual(WeaponType.Pistol,weapon.SelectedSlot,"Holding Triangle must leave the pistol selected");
                Input(default);
                Assert.AreEqual(WeaponType.Pistol,weapon.SelectedSlot);
                Press(GamepadButton.North);
                Assert.AreEqual(WeaponType.Pistol,weapon.SelectedSlot);
                Press(GamepadButton.DpadLeft);
                Assert.AreEqual(WeaponType.Knife,weapon.SelectedSlot);
                Input(new GamepadState(GamepadButton.West));
                Assert.True(Pad.Interact && Pad.InteractHeld && !Pad.Hostile);
                Input(default);
                Press(GamepadButton.DpadUp);
                Assert.AreEqual(WeaponType.Fists,weapon.SelectedSlot);
                Assert.AreEqual(4.35f,game.GroundSpeed(false,false,false),.001f);
                Assert.AreEqual(PlayerMotion.SprintSpeed,game.GroundSpeed(false,false,true));
                Assert.AreEqual(1.7f,game.GroundSpeed(false,true,false));
                Assert.AreEqual(1.6f,game.GroundSpeed(true,false,false));
                Press(GamepadButton.DpadRight);
                Press(GamepadButton.DpadDown);
                AssertMode("Backpack");
                Assert.AreEqual(0,Time.timeScale);
                var grid=(ControllerGrid)Read("padGrid");
                var pack=data.inventory.pack;
                var original=data.equippedMagazine;
                var first=data.slot1;
                var second=data.slot2;
                grid.Focus(pack,0);
                Press(GamepadButton.DpadLeft);
                Assert.AreEqual(1,grid.Weapon);
                Press(GamepadButton.South);
                Press(GamepadButton.DpadDown);
                Assert.AreEqual(2,grid.Weapon);
                Assert.AreSame(first,data.slot1);
                Press(GamepadButton.East);
                AssertMode("Backpack");
                Assert.AreEqual(0,Read("weaponDrag"));
                Assert.AreSame(first,data.slot1);
                Press(GamepadButton.South);
                Press(GamepadButton.DpadUp);
                Press(GamepadButton.South);
                Assert.AreSame(second,data.slot1);
                Assert.AreSame(first,data.slot2);
                Assert.AreEqual(1,weapon.Loadout.Find(WeaponType.Pistol).Key);
                Assert.AreSame(original,data.equippedMagazine);
                Press(GamepadButton.South);
                Press(GamepadButton.DpadDown);
                Press(GamepadButton.South);
                Assert.AreSame(first,data.slot1);
                Assert.AreSame(second,data.slot2);
                Assert.AreEqual(2,weapon.Loadout.Find(WeaponType.Pistol).Key);
                Assert.AreEqual(WeaponType.Pistol,weapon.SelectedSlot);
                Press(GamepadButton.DpadRight);
                Assert.Zero(grid.Weapon);
                Assert.Zero(grid.At);
                var protectedGrid=data.inventory.Pockets;
                grid.Focus(pack,pack.SmallestStack(ItemDefinition.Ibuprofen));
                Press(GamepadButton.South);
                Press(GamepadButton.RightShoulder);
                Assert.AreSame(protectedGrid,grid.Target);
                Press(GamepadButton.South);
                Assert.False(grid.Held);
                Assert.AreEqual(3,protectedGrid.UnitsOf(ItemDefinition.Ibuprofen));
                Press(GamepadButton.West);
                Assert.Zero(protectedGrid.Count);
                Assert.AreSame(protectedGrid,grid.Target);
                Press(GamepadButton.LeftShoulder);
                Assert.AreSame(pack,grid.Target);
                grid.Focus(pack,0);
                CheckJewelryFocus(pack);
                CheckMagazineDrag(pack,original);
                int spare=pack.MagazineIndex(true);
                var replacement=pack.ItemAt(spare);
                grid.Focus(pack,spare);
                Press(GamepadButton.West);
                Assert.AreSame(replacement,data.equippedMagazine);
                Assert.AreSame(original,pack.ItemAt(spare));
                Press(GamepadButton.LeftShoulder);
                Press(GamepadButton.DpadDown);
                Press(GamepadButton.West);
                Assert.IsNull(data.equippedMagazine);
                Press(GamepadButton.RightShoulder);
                Press(GamepadButton.West);
                Assert.AreSame(original,data.equippedMagazine);
                grid.Focus(pack,0);
                string id=pack.ItemAt(0).uuid;
                Assert.AreEqual(pack[0],grid.Selection);
                Press(GamepadButton.DpadRight);
                Assert.AreEqual(pack[0].xMax,grid.Cell.x);
                Press(GamepadButton.DpadLeft);
                Assert.AreEqual(pack[0],grid.Selection);
                Press(GamepadButton.DpadDown);
                Assert.AreEqual(pack[0].yMax,grid.Cell.y);
                Press(GamepadButton.DpadUp);
                Assert.AreEqual(pack[0],grid.Selection);
                Press(GamepadButton.South);
                Assert.IsTrue(grid.Held);
                Press(GamepadButton.DpadRight);
                Assert.AreEqual(1,grid.Cell.x,"A held duffle moves one cell");
                Press(GamepadButton.South);
                Assert.True(grid.Held,"Overlapping the medicine must leave the item in hand");
                Assert.AreEqual(id,pack.ItemAt(0).uuid);
                Press(GamepadButton.East);
                Assert.IsFalse(grid.Held);
                Assert.AreEqual(id,pack.ItemAt(0).uuid);
                Press(GamepadButton.DpadLeft);
                Assert.AreEqual(1,grid.Weapon);
                Press(GamepadButton.DpadRight);
                Assert.AreEqual(pack[0],grid.Selection);
                Input(new GamepadState{rightTrigger=1});
                Input(default);
                Assert.IsTrue(Pad.InActions);
                Press(GamepadButton.East);
                AssertMode("Backpack");
                Press(GamepadButton.East);
                AssertMode("Playing");
                var stash=(StashScreen)Read("stash");
                stash.Show(data.inventory);
                Mode("Stash");
                Input(default);
                var untouched=data.inventory.stash[0];
                Press(GamepadButton.North);
                Assert.AreEqual(untouched,data.inventory.stash[0]);
                var startCell=grid.Cell;
                Press(GamepadButton.West);
                Assert.AreSame(pack,grid.Target);
                Assert.AreEqual(startCell,grid.Cell);
                Assert.AreEqual(-1,grid.At);
                var storage=data.inventory.stash;
                int moved=storage.Count-1;
                Assert.AreEqual(id,storage.ItemAt(moved).uuid);
                grid.Focus(storage,moved);
                var stashCell=grid.Cell;
                Press(GamepadButton.West);
                Assert.AreSame(storage,grid.Target);
                Assert.AreEqual(stashCell,grid.Cell);
                Assert.AreEqual(id,pack.ItemAt(pack.Count-1).uuid);
                Assert.True(storage.AddDuffle(600));
                int filled=storage.Count-1;
                var duffle=storage.ItemAt(filled);
                grid.Focus(storage,filled);
                Input(new GamepadState{rightTrigger=1});
                Input(default);
                var use=new GamepadState(GamepadButton.South);
                Input(use);
                int less=duffle.Worth;
                Assert.Less(less,600);
                Input(use);
                Assert.AreEqual(less,duffle.Worth);
                typeof(Withdrawal).GetField("start",Private).SetValue(stash.withdrawal,Time.unscaledTime-1);
                Input(use);
                Assert.Less(duffle.Worth,less);
                Input(default);
                Press(GamepadButton.North);
                Assert.Zero(duffle.Worth);
                Press(GamepadButton.East);
                Press(GamepadButton.East);
                AssertMode("Playing");
                CheckContainerTransfers(stash,pack,grid);
                yield return CheckRobmeDpad();
                Mode("Robme");
                Input(default);
                Press(GamepadButton.DpadDown);
                Assert.AreEqual(0,Read("product"));
                Assert.AreEqual(WeaponType.Pistol,weapon.SelectedSlot,"Browsing products must not holster the pistol");
                Press(GamepadButton.RightShoulder);
                Assert.AreEqual(1,Read("product"));
                Assert.IsNull(Read("fence"));
                Press(GamepadButton.LeftShoulder);
                Assert.AreEqual(0,Read("product"));
                Input(new GamepadState{rightTrigger=1});Input(default);
                Assert.NotNull(Read("fence"));
                Press(GamepadButton.DpadDown);
                Assert.AreEqual(10,Read("fenceCell"));
                Press(GamepadButton.DpadUp);
                Assert.AreEqual(0,Read("fenceCell"));
                Press(GamepadButton.RightShoulder);
                Assert.AreEqual(5,Read("fenceCell"));
                Press(GamepadButton.RightStick);
                Press(GamepadButton.LeftStick);
                Assert.False((bool)Read("journal"));
                Input(new GamepadState{leftTrigger=1});Input(default);
                Assert.IsNull(Read("fence"));
                Press(GamepadButton.East);
                AssertMode("Playing");
                Press(GamepadButton.Start);
                AssertMode("Pause");
                typeof(Robbery).GetField("settingsOpen",Private).SetValue(game,true);
                Press(GamepadButton.RightShoulder);
                Assert.True((bool)Read("padSettings"));
                float initial=Pad.Horizontal;
                Press(GamepadButton.DpadRight);
                Assert.Greater(Pad.Horizontal,initial);
                Input(new GamepadState{leftStick=Vector2.left});
                Input(default);
                Assert.AreEqual(initial,Pad.Horizontal,.001f);
                Press(GamepadButton.East);
                Assert.False((bool)Read("settingsOpen"));
                Press(GamepadButton.Start);
                AssertMode("Playing");
                yield return CheckTypewriterDelete();
                Mode("SaveGame");
                Input(default);
                Assert.False((bool)Read("loadingSlots"));
                Press(GamepadButton.RightShoulder);
                Assert.True((bool)Read("loadingSlots"));
                Press(GamepadButton.East);
                AssertMode("Playing");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                InputSystem.Update();
                Pad.Poll(keyboard,mouse,false);
                Assert.False(Pad.Active);
                typeof(Robbery).GetField("capturePending",Private).SetValue(game,true);
                Assert.True((bool)typeof(Robbery).GetProperty("CrosshairVisible",Private).GetValue(game),
                    "A desktop input between controller frames must not hide the crosshair");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Input(default);
                Press(GamepadButton.DpadDown);
                Assert.True(Pad.Active);
                AssertMode("Backpack");
                Press(GamepadButton.East);
                InputSystem.RemoveDevice(pad);
                Assert.True(Pad.Poll(keyboard,mouse,false));
                Assert.False(Pad.Active);
                pad=InputSystem.AddDevice<Gamepad>();
                Input(default);
                Assert.True(Pad.Active);
                var job=GameSession.Selected;
                try
                {
                    GameSession.Selected=GameSession.Job.MissionBend;
                    yield return SceneManager.LoadSceneAsync("Prototype");
                    yield return null;
                    game=Object.FindAnyObjectByType<Robbery>();
                    ((JobTravel)Read("travel")).Release();
                    Input(default);
                    Press(GamepadButton.Select);
                    AssertMode("Map");
                    Press(GamepadButton.DpadDown);
                    Assert.AreEqual(0,Read("mapFocus"));
                    Press(GamepadButton.South);
                    Assert.NotNull(Read("waypoint"));
                    Press(GamepadButton.North);
                    Assert.Null(Read("waypoint"));
                    Press(GamepadButton.East);
                    AssertMode("Playing");
                }
                finally {GameSession.Selected=job;}
            }
            finally
            {
                if(pad.added)InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                foreach(var other in otherPads)if(other.added)InputSystem.EnableDevice(other);
                Pad.Begin();
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
                InputSystem.settings.backgroundBehavior=background;
                GameSession.Reattach(previous);
            }
        }

        [UnityTest]
        public IEnumerator GuardFrictionNeedsHostilityAndSight()
        {
            if(Application.productName!="RobAndRepeatRegression")Assert.Ignore("Use isolated Play Mode.");
            var selected=GameSession.Selected;
            var previous=GameSession.Current;
            GameObject wall=null;
            try
            {
                GameSession.Selected=GameSession.Job.Royale;
                GameSession.Reattach(GameSaveData.NewCareer());
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                shop.Security.Pivot.position=new Vector3(0,15,2);
                Physics.SyncTransforms();
                var aim=new Ray(shop.Security.Body.bounds.center-Vector3.forward*3,Vector3.forward);
                Assert.AreEqual(1f,shop.StickFriction(aim));
                shop.ThreatenSecurity();
                Assert.IsTrue(shop.GuardHostile);
                Assert.Less(shop.StickFriction(aim),1);
                wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position=aim.GetPoint(1);
                Physics.SyncTransforms();
                Assert.AreEqual(1f,shop.StickFriction(aim));
                Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            }
            finally
            {
                if(wall)Object.Destroy(wall);
                GameSession.Selected=selected;
                GameSession.Reattach(previous);
            }
        }

        [Test]
        public void ControllerSettingsRoundTripIndependently()
        {
            if(Application.productName!="RobAndRepeatRegression")Assert.Ignore("Use isolated Play Mode.");
            Pad.Load();
            var before=Pad.Horizontal;
            int icons=Pad.Icons;
            var mouseSpeed=PlayerPrefs.GetFloat("Sensitivity.Camera",.5f);
            try
            {
                Pad.Horizontal=.77f;
                Pad.Icons=1;
                Pad.Save();
                Pad.Load(true);
                Assert.AreEqual(.5f,Pad.Horizontal);
                Pad.Load();
                Assert.AreEqual(.77f,Pad.Horizontal);
                Assert.True(Pad.Sony);
                Assert.AreEqual(mouseSpeed,PlayerPrefs.GetFloat("Sensitivity.Camera",.5f));
            }
            finally
            {
                Pad.Horizontal=before;
                Pad.Icons=icons;
                Pad.Save();
            }
        }

        [Test]
        public void LookIsFrameIndependentAndOnlyFrictionChangesItsMagnitude()
        {
            Pad.Load();
            Vector2 stick=new(.42f,-.71f);
            var rate=Pad.Rotation(stick,1,1);
            foreach(int fps in new[]{30,60,120})
            {
                Assert.Less((Pad.Rotation(stick,1f/fps,1)*fps-rate).magnitude,.001f);
                Assert.Less((Pad.Rotation(stick,1f/fps,.72f)*fps-rate*.72f).magnitude,.001f);
            }
            Assert.AreEqual(Vector2.zero,Pad.Rotation(Vector2.zero,1,.72f));
        }

        [Test]
        public void GuidesUseTheSelectedControllerFamily()
        {
            foreach(bool sony in new[]{true,false})
            foreach(string page in new[]{"Guide/Pack","Guide/stash"})
            {
                string art=ControllerGuide.Picture(page,sony);
                StringAssert.Contains(sony?"PlayStation":"Xbox",art);
                Assert.IsNotNull(Resources.Load<Texture2D>("JobUI/"+art));
            }
            Assert.AreEqual(GuidePages.Controls.Length,ControllerGuide.Pages.Length);
            foreach(string token in new[]{"OK","F","E","NORTH"})
            {
                var ps=ControllerPrompts.Symbol(ControllerPrompts.Label(token,true));
                var xbox=ControllerPrompts.Symbol(ControllerPrompts.Label(token,false));
                Assert.AreNotEqual(ps,xbox);
            }
        }

        [TestCase("3","↑","↑")]
        [TestCase("TAB","↓","↓")]
        [TestCase("R","Square","X")]
        [TestCase("F","Triangle","Y")]
        [TestCase("E","Square","X")]
        [TestCase("OK","Cross","A")]
        [TestCase("NORTH","Triangle","Y")]
        [TestCase("G","L1","LB")]
        [TestCase("LT","L2","LT")]
        [TestCase("RT","R2","RT")]
        [TestCase("LB","L1","LB")]
        [TestCase("RB","R1","RB")]
        [TestCase("R3","R3","RS")]
        public void PromptFamiliesUsePhysicalPositions(string token,string sony,string xbox)
        {
            Assert.AreEqual(sony,ControllerPrompts.Label(token,true));
            Assert.AreEqual(xbox,ControllerPrompts.Label(token,false));
        }
    }
}
