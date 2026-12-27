using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class BackpackTests
    {
        [Test]
        public void OnlyCompletedTransfersOutOfWorldContainersCountAsTakes()
        {
            var stock=Backpack.Pockets();
            var pack=new Backpack();
            int takes=0;
            var actions=new InventoryActions(_=>{},collected:()=>takes++);
            stock.Import(new RectInt(0,0,1,1),ItemInstance.Loot(ItemDefinition.Cash,200));
            Assert.False(actions.Primary(stock,0,out _,pack),"No duffle");
            Assert.False(actions.Place(stock,0,pack,new Vector2Int(-1,0),false));
            Assert.True(pack.AddDuffle(900));
            Assert.Zero(takes);
            Assert.True(actions.Primary(stock,0,out _,pack));
            Assert.AreEqual(100,stock.Value,"Only the portion that fits moves");
            Assert.AreEqual(1,takes);
            Assert.True(actions.Quick(stock,0,pack));
            Assert.True(actions.Quick(pack,1,Backpack.Stash()));
            Assert.AreEqual(2,takes);
            Assert.True(stock.Receive(ItemInstance.Create(ItemDefinition.Lockpick)));
            Assert.True(actions.Place(stock,0,pack,new Vector2Int(4,4),false));
            Assert.AreEqual(3,takes);
            Assert.True(stock.Receive(ItemInstance.Create(ItemDefinition.Cash)));
            actions.Discard(stock,0);
            Assert.AreEqual(3,takes,"Discarding from a container is not a take");
        }

        [Test]
        public void WithdrawAllPreservesBulletsAndPlaysOnce()
        {
            var pack=new Backpack();
            var mag=ItemInstance.LoadedMagazine();
            var ids=mag.extraIds.ToArray();
            pack.Import(new RectInt(0,0,1,1),mag);
            int sounds=0;
            var actions=new InventoryActions(_=>sounds++);
            Assert.True(actions.WithdrawAll(pack,0,Assert.Fail));
            Assert.Zero(mag.Rounds);
            var actual=new System.Collections.Generic.List<string>();
            for(int i=1;i<pack.Count;i++)
            {
                var rounds=pack.ItemAt(i);
                Assert.True(rounds.IsBullet);
                actual.Add(rounds.uuid);
                actual.AddRange(rounds.extraIds);
            }
            CollectionAssert.AreEquivalent(ids,actual);
            Assert.False(actions.WithdrawAll(pack,0,Assert.Fail));
            Assert.AreEqual(1,sounds);
        }

        [Test]
        public void BulkCashFillsLastPartialStackAndLeavesRemainder()
        {
            var pack=new Backpack();
            Assert.True(pack.AddDuffle(600));
            var cash=ItemInstance.Loot(ItemDefinition.Cash,150);
            pack.Import(new RectInt(2,0,2,1),cash);
            while (pack.Used<pack.Width*pack.Height) Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.Magazine)));
            int sounds=0;
            string message=null;
            var actions=new InventoryActions(_=>sounds++);
            Assert.True(actions.WithdrawAll(pack,0,s=>message=s));
            Assert.AreEqual(200,cash.Cash);
            Assert.AreEqual(550,pack.StoredAt(0));
            Assert.IsNotNull(message);
            Assert.False(actions.WithdrawAll(pack,0,null));
            Assert.AreEqual(1,sounds);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PrimaryActionsPreferLocalCapacityThenUseOtherStorage(bool fromStash)
        {
            var pack=new Backpack();
            var stash=Backpack.Stash();
            var source=fromStash?stash:pack;
            var other=fromStash?pack:stash;
            var actions=new InventoryActions(_=>{});
            Assert.True(source.AddDuffle(900));
            Assert.True(other.AddDuffle(0));
            var cash=ItemInstance.Loot(ItemDefinition.Cash,200);
            source.Import(new RectInt(2,0,2,1),cash);
            Assert.True(actions.Primary(source,1,out _,other));
            Assert.AreEqual(1000,source.StoredAt(0));
            Assert.AreEqual(0,other.StoredAt(0));
            Assert.AreEqual(100,cash.Cash);
            Assert.True(actions.Primary(source,1,out _,other));
            Assert.AreEqual(100,other.StoredAt(0));
            Assert.AreEqual(1,source.Count);

            var local=ItemInstance.LoadedMagazine();
            local.PopId();
            var spare=ItemInstance.Create(ItemDefinition.Magazine);
            Assert.True(source.Receive(local));
            Assert.True(other.Receive(spare));
            var rounds=ItemInstance.BulletStack();
            int count=rounds.Quantity;
            source.Import(new RectInt(3,0,1,1),rounds);
            Assert.True(actions.Primary(source,2,out _,other));
            Assert.AreEqual(ItemInstance.MagazineSize,local.Rounds);
            Assert.Zero(spare.Rounds);
            Assert.True(actions.Primary(source,2,out _,other));
            Assert.AreEqual(count-1,spare.Rounds);
            Assert.AreEqual(2,source.Count);
        }

        [TestCase(.15f)]
        [TestCase(.75f)]
        public void CashRequiresAContinuousHoldForEachPayout(float duration)
        {
            float progress=0;
            for(int i=0;i<100;i++)
            {
                Assert.False(Robbery.CashReady(ref progress,duration,.02f,true,true));
                Assert.False(Robbery.CashReady(ref progress,duration,duration*.9f,false,true));
            }
            Assert.False(Robbery.CashReady(ref progress,duration,.01f,false,false));
            Assert.AreEqual(0,progress);
            Assert.True(Robbery.CashReady(ref progress,duration,duration*1.1f,false,true));
            Assert.True(Robbery.CashReady(ref progress,duration,duration*.95f,false,true));
        }

        [Test]
        public void ExplicitMagazineSwapPreservesRoundsAndEmptySlotAcrossSave()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            var first=data.equippedMagazine;
            var ammo=new PistolAmmo(pack,first,m=>data.equippedMagazine=m);
            var spare=ItemInstance.Create(ItemDefinition.Magazine);
            Assert.True(pack.Receive(spare));
            int slot=pack.Count-1;
            var rect=pack[slot];
            int rounds=ammo.Total;
            Assert.False(ammo.Insert(0));
            Assert.True(ammo.Insert(slot));
            Assert.AreSame(first,pack.ItemAt(slot));
            Assert.AreEqual(rect,pack[slot]);
            Assert.AreSame(spare,data.equippedMagazine);
            Assert.False(ammo.Eject(pack[0].position));
            Assert.False(ammo.Eject(Vector2Int.left));
            Assert.AreSame(spare,data.equippedMagazine);
            Assert.True(ammo.Eject(rect.position));
            Assert.AreSame(first,data.equippedMagazine);
            Assert.True(ammo.Eject(new Vector2Int(4,4)));
            Assert.AreEqual(rounds,ammo.Total);
            var loaded=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            Assert.True(SaveValidator.Valid(loaded));
            Assert.IsNull(loaded.equippedMagazine);
            var restored=loaded.inventory.pack.ItemAt(pack.Count-1);
            Assert.AreEqual(first.uuid,restored.uuid);
            CollectionAssert.AreEqual(first.extraIds,restored.extraIds);
        }

        [Test]
        public void FullPackCanSwapButCannotLoseTheInsertedMagazine()
        {
            var pack=new Backpack();
            for (int y=0;y<pack.Height;y++)
                for (int x=0;x<pack.Width;x++)
                    pack.Import(new RectInt(x,y,1,1),ItemInstance.LoadedMagazine());
            var original=ItemInstance.LoadedMagazine();
            var ammo=new PistolAmmo(pack,original);
            Assert.False(ammo.Eject());
            Assert.AreSame(original,ammo.Equipped);
            Assert.True(ammo.Insert(0));
            Assert.AreSame(original,pack.ItemAt(0));
            Assert.AreEqual(pack.Width*pack.Height,pack.Count);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CompactPacksFromTopWithoutChangingItems(bool stash)
        {
            var grid=stash?Backpack.Stash():new Backpack();
            var standard=ItemInstance.Create("duffle_standard");
            var loaded=ItemInstance.Duffle(600);
            var pick=ItemInstance.Create(ItemDefinition.Lockpick);
            grid.Import(new RectInt(0,grid.Height-1,1,1),pick);
            grid.Import(new RectInt(1,grid.Height-3,2,3),standard);
            grid.Import(new RectInt(3,grid.Height-2,2,2),loaded);
            string[] contents=loaded.cashIds.ToArray();
            Assert.True(grid.Compact());
            Assert.AreEqual(2,grid[1].height);
            Assert.AreEqual(11,grid.Used);
            for(int i=0;i<grid.Count;i++)
            {
                Assert.LessOrEqual(grid[i].yMax,stash?2:3);
                Assert.True(grid.Fits(grid[i],i));
            }
            Assert.AreSame(pick,grid.ItemAt(0));
            Assert.AreSame(standard,grid.ItemAt(1));
            Assert.AreSame(loaded,grid.ItemAt(2));
            CollectionAssert.AreEqual(contents,loaded.cashIds);
            Assert.False(grid.Compact());
        }

        [Test]
        public void DuffleNotificationFiresOnlyWhenCashReachesCapacity()
        {
            var bag = new Backpack();
            int notifications = 0;
            bag.DuffleFilled += () => notifications++;
            bag.AddDuffle(Backpack.DuffleCapacity - 2 * Backpack.StackValue);
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(0, notifications);
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(1, notifications);
            Assert.IsTrue(bag.Pack()); // Additional cash goes into the grid.
            Assert.IsFalse(bag.MoveToDuffle(1, 0));
            Assert.AreEqual(1, notifications);
            Assert.IsTrue(bag.Withdraw(0));
            Assert.AreEqual(200,bag.ItemAt(1).Cash);
            Assert.IsTrue(bag.MoveToDuffle(1, 0));
            Assert.AreEqual(100,bag.ItemAt(1).Cash);
            Assert.AreEqual(2, notifications);
        }

        [Test]
        public void PickupsFillOneDuffleBeforeStartingTheNext()
        {
            var bag = new Backpack();
            bag.AddDuffle(0);
            bag.AddDuffle(0);
            for (int i = 1; i <= 10; i++)
            {
                Assert.IsTrue(bag.Pack());
                Assert.AreEqual(i * Backpack.StackValue, bag.StoredAt(0));
                Assert.AreEqual(0, bag.StoredAt(1));
            }
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(1000, bag.StoredAt(0));
            Assert.AreEqual(100, bag.StoredAt(1));
        }

        [Test]
        public void ConfirmationConsumesInputAndOnlyQConfirms()
        {
            Assert.AreEqual(InventoryCommand.None,InventoryInput.Resolve(true,drop:true,transfer:true));
            Assert.AreEqual(InventoryCommand.Close,InventoryInput.Resolve(true,close:true,discard:true));
            Assert.AreEqual(InventoryCommand.Confirm,InventoryInput.Resolve(true,discard:true));
            Assert.AreEqual(InventoryCommand.Discard,InventoryInput.Resolve(false,discard:true));
            Assert.AreEqual(InventoryCommand.Cancel,InventoryInput.Resolve(true,cancel:true));
            Assert.AreEqual(InventoryCommand.Transfer,InventoryInput.Resolve(false,transfer:true));
            Assert.AreEqual(InventoryCommand.Combine,InventoryInput.Resolve(false,transfer:true,shift:true));
            Assert.AreEqual(InventoryCommand.None,InventoryInput.Resolve(true,transfer:true,shift:true));
        }

        [Test]
        public void DepositAcrossGridsUsesChosenBagAndOnlyEmitsOnSuccess()
        {
            var pack=new Backpack();
            var stash=Backpack.Stash();
            pack.Pack();
            string id=pack.ItemAt(0).uuid;
            stash.AddDuffle(1000);
            stash.AddDuffle(0);
            int sounds=0;
            var actions=new InventoryActions(_=>sounds++);
            Assert.IsFalse(actions.DepositAt(pack,0,stash,0));
            Assert.AreEqual(0,sounds);
            Assert.AreEqual(id,pack.ItemAt(0).uuid);
            Assert.IsTrue(actions.DepositAt(pack,0,stash,1));
            Assert.AreEqual(0,pack.Count);
            Assert.AreEqual(id,stash.ItemAt(1).cashIds[0]);
            Assert.AreEqual(1,sounds);
        }

        [Test]
        public void ItemControlsFollowStackAndContainerContents()
        {
            var pack=GameSaveData.NewCareer().inventory.pack;
            IInventoryItemControls empty=pack.ItemAt(0),pick=ItemInstance.Create(ItemDefinition.Lockpick),tie=ItemInstance.Create(ItemDefinition.ZipTie),
                magazine=pack.ItemAt(3),bullets=pack.ItemAt(4);
            Assert.AreEqual(InventoryPrimary.None,empty.Primary);
            Assert.AreEqual(InventoryPrimary.CombineStacks,pick.Primary);
            Assert.AreEqual(InventoryPrimary.CombineStacks,tie.Primary);
            Assert.AreEqual("Withdraw 1 bullet",magazine.PrimaryLabel);
            Assert.AreEqual("Move to magazine",bullets.PrimaryLabel);
            Assert.IsTrue(bullets.CanSeparate);
            Assert.IsTrue(bullets.ShowCombineShortcut);
            Assert.IsFalse(pick.ShowCombineShortcut);
            Assert.IsFalse(tie.ShowCombineShortcut);
            Assert.IsFalse(magazine.ShowCombineShortcut);
            Assert.IsFalse(magazine.CanRotate);
            Assert.IsTrue(pack.Pack());
            Assert.AreEqual("Withdraw $100",empty.PrimaryLabel);
            IInventoryActions actions=new InventoryActions(_=>{});
            Assert.IsTrue(actions.Primary(pack,0,out _));
            Assert.AreEqual(InventoryPrimary.None,empty.Primary);
            Assert.IsTrue(pack.ItemAt(pack.Count-1).CanRotate);
            Assert.IsTrue(actions.Primary(pack,pack.Count-1,out _));
            Assert.AreEqual(100,pack.StoredAt(0));
        }

        [TestCase(ItemDefinition.Lockpick)]
        [TestCase(ItemDefinition.ZipTie)]
        [TestCase(ItemDefinition.Ibuprofen)]
        [TestCase(ItemDefinition.Adrenaline)]
        [TestCase(ItemDefinition.Bullet)]
        public void CombineTargetsOneOtherStackAndPreservesEveryUnit(string definition)
        {
            var grid=Backpack.Stash();
            var ids=new System.Collections.Generic.List<string>();
            foreach (int count in new[]{1,8,5,1})
            {
                var stack=ItemInstance.Create(definition);
                while (stack.Quantity<count) stack.extraIds.Add(System.Guid.NewGuid().ToString("D"));
                ids.Add(stack.uuid);
                ids.AddRange(stack.extraIds);
                grid.Import(new RectInt(grid.Count,0,1,1),stack);
            }
            var largest=grid.ItemAt(1);
            var selected=grid.ItemAt(2);
            var cell=grid[2];
            Assert.IsTrue(grid.CombineStacks(2));
            Assert.AreEqual(4,grid.Count);
            Assert.AreEqual(10,largest.Quantity);
            Assert.AreEqual(3,selected.Quantity);
            Assert.AreEqual(cell,grid[2]);
            Assert.AreEqual(1,grid.ItemAt(0).Quantity);
            Assert.AreEqual(1,grid.ItemAt(3).Quantity);
            Assert.IsTrue(grid.CombineStacks(0));
            Assert.AreEqual(3,grid.Count);
            Assert.AreSame(largest,grid.ItemAt(0));
            Assert.AreEqual(4,selected.Quantity);
            Assert.AreEqual(1,grid.ItemAt(2).Quantity);
            for (int i=0;i<grid.Count;i++)
            {
                Assert.IsTrue(ids.Remove(grid.ItemAt(i).uuid));
                foreach (var id in grid.ItemAt(i).extraIds) Assert.IsTrue(ids.Remove(id));
            }
            Assert.IsEmpty(ids);
        }

        [Test]
        public void ShortcutUsesFullestAndDragUsesChosenDuffle()
        {
            var bag = new Backpack();
            bag.AddDuffle(300);
            bag.AddDuffle(800);
            Assert.IsTrue(bag.Withdraw(1));
            Assert.IsTrue(bag.MoveToDuffle(2));
            Assert.AreEqual(300,bag.StoredAt(0));
            Assert.AreEqual(800,bag.StoredAt(1));
            Assert.IsTrue(bag.Withdraw(1));
            Assert.IsTrue(bag.MoveToDuffle(2,0));
            Assert.AreEqual(400,bag.StoredAt(0));
            Assert.AreEqual(700,bag.StoredAt(1));
            Assert.AreEqual(1100,bag.Value);
            Assert.AreEqual(2,bag.Count);
        }

        [Test]
        public void FullOrInvalidTargetLeavesLooseCashInPlace()
        {
            var bag = new Backpack();
            bag.AddDuffle(1000);
            bag.AddDuffle(100);
            bag.Withdraw(1);
            var original = bag[2];
            Assert.IsFalse(bag.MoveToDuffle(2,0));
            Assert.IsFalse(bag.MoveToDuffle(2,2));
            Assert.IsFalse(bag.MoveToDuffle(0,1));
            Assert.AreEqual(original,bag[2]);
            Assert.AreEqual(1100,bag.Value);
            Assert.AreEqual(0,bag.StoredAt(1));
        }

        [Test]
        public void RemovingEarlierCashKeepsTheTargetBalanceWithItsBag()
        {
            var bag = new Backpack();
            bag.Pack();
            Assert.IsFalse(bag.MoveToDuffle(0));
            bag.AddDuffle(900);
            Assert.IsTrue(bag.MoveToDuffle(0,1));
            Assert.AreEqual(1000,bag.StoredAt(0));
            bag.Pack();
            Assert.IsFalse(bag.MoveToDuffle(1));
            Assert.AreEqual(1100,bag.Value);
        }

        [Test]
        public void DuffleFillsBeforeLooseCashAndUsesFourCells()
        {
            var bag = new Backpack();
            Assert.IsTrue(bag.AddDuffle(0));
            Assert.AreEqual(new RectInt(0,0,2,2),bag[0]);
            Assert.AreEqual(0,bag.Value);
            for (int i=0; i<10; i++) Assert.IsTrue(bag.Pack());
            Assert.AreEqual(1,bag.Count);
            Assert.AreEqual(1000,bag.StoredAt(0));
            for (int i=0; i<20; i++) Assert.IsTrue(bag.Pack());
            Assert.IsFalse(bag.CanPack);
            Assert.IsFalse(bag.Pack());
            Assert.IsFalse(bag.Withdraw(0));
            Assert.AreEqual(3000,bag.Value);
            Assert.AreEqual(1000,bag.StoredAt(0));
        }

        [Test]
        public void WithdrawalPreservesValueAndRefillsEvenWithNoGridSpace()
        {
            var bag = new Backpack();
            bag.AddDuffle(0);
            Assert.IsFalse(bag.Withdraw(0));
            bag.Pack();
            Assert.IsTrue(bag.Withdraw(0));
            Assert.AreEqual(100,bag.Value);
            Assert.AreEqual(0,bag.StoredAt(0));
            for (int i=0; i<29; i++) Assert.IsTrue(bag.Pack());
            bag.Discard(1);
            Assert.IsTrue(bag.Withdraw(0));
            Assert.IsFalse(bag.FindSpace(out _));
            Assert.IsTrue(bag.CanPack);
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(2900,bag.Value);
        }

        [Test]
        public void LoadedDuffleKeepsContentsWhenMovedAndRemoved()
        {
            var bag = new Backpack();
            bag.Pack();
            Assert.IsTrue(bag.AddDuffle(700));
            Assert.IsTrue(bag.Move(1,new Vector2Int(2,1),false));
            bag.Discard(0);
            Assert.IsTrue(bag.IsDuffle(0));
            Assert.AreEqual(700,bag.Value);
            bag.Discard(0);
            Assert.AreEqual(0,bag.Value);
            for (int i=0;i<24;i++) bag.Pack();
            Assert.IsFalse(bag.AddDuffle(700));
            Assert.AreEqual(2400,bag.Value);
        }

        [Test]
        public void SinglePickupsFillAroundAnExistingStackWithoutMovingIt()
        {
            var bag = new Backpack();
            bag.Pack();
            Assert.IsTrue(bag.Move(0, new Vector2Int(1, 2), false));
            var original = bag[0];
            for (int count = 2; count <= 24; count++)
            {
                Assert.IsTrue(bag.Pack());
                Assert.AreEqual((count+1)/2, bag.Count);
            }
            Assert.AreEqual(original, bag[0]);
            for (int i = 0; i < bag.Count; i++) Assert.IsTrue(bag.Fits(bag[i], i));
        }

        [Test]
        public void FullGridRejectsAnotherStack()
        {
            var bag = new Backpack();
            for (int i = 0; i < 24; i++) Assert.IsTrue(bag.Pack());
            Assert.IsFalse(bag.Pack());
            Assert.AreEqual(12, bag.Count);
            Assert.AreEqual(2400, bag.Value);
            bag.Discard(2);
            Assert.AreEqual(2200, bag.Value);
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(2300, bag.Value);
        }

        [Test]
        public void InvalidDropsKeepTheOriginalPositionAndOrientation()
        {
            var bag = new Backpack();
            bag.Pack();
            bag.Pack();
            bag.Pack();
            bag.Pack();
            var original = bag[0];
            Assert.IsFalse(bag.Move(0, bag[1].position, false));
            Assert.IsFalse(bag.Move(0, new Vector2Int(0,bag.Height-1), true));
            Assert.IsFalse(bag.Move(0, new Vector2Int(-1,0), false));
            Assert.AreEqual(original, bag[0]);
        }

        [Test]
        public void AutoPlacementUsesTheLastVerticalGap()
        {
            var bag = new Backpack();
            for(int row=0;row<bag.Height;row++)
                for(int col=0;col<bag.Width;col++)
                    if(col!=4 || row<3)bag.Import(new RectInt(col,row,1,1),ItemInstance.LoadedMagazine());
            Assert.True(bag.Receive(ItemInstance.Loot(ItemDefinition.Cash,200)));
            Assert.AreEqual(new RectInt(4,3,1,2),bag[bag.Count-1]);
        }

        [Test]
        public void StashTransfersPreserveDuffleContentsAndNeighbourIndices()
        {
            var bag = new Backpack();
            var stash = Backpack.Stash();
            bag.AddDuffle(700);
            bag.AddDuffle(400);
            Assert.IsTrue(bag.Transfer(0, stash, new Vector2Int(6,4), false));
            Assert.AreEqual(400,bag.StoredAt(0));
            Assert.AreEqual(700,stash.StoredAt(0));
            Assert.IsTrue(stash.QuickTransfer(0,bag));
            Assert.AreEqual(1100,bag.Value);
            Assert.AreEqual(700,bag.StoredAt(1));
            Assert.AreEqual(0,stash.Count);
        }

        [Test]
        public void RejectedTransferKeepsOriginalAndSuccessfulTransferRotates()
        {
            var bag = new Backpack();
            var stash = Backpack.Stash();
            bag.Pack();
            stash.AddDuffle(600);
            var original = bag[0];
            Assert.IsFalse(bag.Transfer(0,stash,Vector2Int.zero,false));
            Assert.IsFalse(bag.Transfer(0,stash,new Vector2Int(7,5),false));
            Assert.AreEqual(original,bag[0]);
            Assert.AreEqual(600,stash.Value);
            Assert.IsTrue(bag.Transfer(0,stash,new Vector2Int(7,4),true));
            Assert.AreEqual(new RectInt(7,4,1,2),stash[1]);
            Assert.AreEqual(700,stash.Value);
            Assert.AreEqual(0,bag.Count);
        }

        [Test]
        public void StashAllKeepsOverflowAndDoesNotMergeMoney()
        {
            var bag = new Backpack();
            var stash = Backpack.Stash();
            for (int i=0;i<23;i++) Assert.IsTrue(stash.AddDuffle(0));
            bag.AddDuffle(800);
            bag.Withdraw(0);
            Assert.AreEqual(1,bag.StashAll(stash));
            Assert.AreEqual(96,stash.Used);
            Assert.AreEqual(100,bag.Value);
            Assert.AreEqual(700,stash.Value);
            Assert.AreEqual(0,bag.StashAll(stash));
            Assert.AreEqual(1,bag.Count);
        }

        [Test]
        public void ExpandedGridsKeepExistingCellsAndLastRowIdsAcrossSave()
        {
            var data=GameSaveData.NewCareer();
            var pack=data.inventory.pack;
            var stash=data.inventory.stash;
            Assert.AreEqual(5,pack.Width);
            Assert.AreEqual(5,pack.Height);
            var old=pack[0];
            var original=pack.ItemAt(0).uuid;
            var item=ItemInstance.LoadedMagazine();
            Assert.True(pack.Receive(item));
            Assert.True(pack.Move(pack.Count-1,new Vector2Int(4,4),false));
            Assert.True(pack.Transfer(pack.Count-1,stash,new Vector2Int(7,11),false));
            var loaded=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            Assert.True(SaveValidator.Valid(loaded));
            Assert.AreEqual(old,loaded.inventory.pack[0]);
            Assert.AreEqual(original,loaded.inventory.pack.ItemAt(0).uuid);
            Assert.AreEqual(item.uuid,loaded.inventory.stash.ItemAt(1).uuid);
            Assert.AreEqual(new RectInt(7,11,1,1),loaded.inventory.stash[1]);
            Assert.False(loaded.inventory.stash.Move(1,new Vector2Int(7,12),false));
        }

        [Test]
        public void SnapshotKeepsBothGridSizesAndRotatedPositions()
        {
            var state = new GarageInventory();
            state.pack.AddDuffle(1000);
            state.pack.Withdraw(0);
            Assert.IsTrue(state.pack.Transfer(1,state.stash,new Vector2Int(7,4),true));
            var loaded = JsonUtility.FromJson<GarageInventory>(JsonUtility.ToJson(state));
            Assert.AreEqual(900,loaded.pack.StoredAt(0));
            Assert.AreEqual(8,loaded.stash.Width);
            Assert.AreEqual(12,loaded.stash.Height);
            Assert.AreEqual(new RectInt(7,4,1,2),loaded.stash[0]);
        }
    }
}
