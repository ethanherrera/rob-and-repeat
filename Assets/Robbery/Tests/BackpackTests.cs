using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class BackpackTests
    {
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
            IInventoryItemControls empty=pack.ItemAt(0),pick=pack.ItemAt(1),tie=pack.ItemAt(2),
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
            for (int i=0; i<8; i++) Assert.IsTrue(bag.Pack());
            Assert.IsFalse(bag.CanPack);
            Assert.IsFalse(bag.Pack());
            Assert.IsFalse(bag.Withdraw(0));
            Assert.AreEqual(1800,bag.Value);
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
            for (int i=0; i<17; i++) Assert.IsTrue(bag.Pack());
            bag.Discard(1);
            Assert.IsTrue(bag.Withdraw(0));
            Assert.IsFalse(bag.FindSpace(out _));
            Assert.IsTrue(bag.CanPack);
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(1700,bag.Value);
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
            for (int i=0;i<12;i++) bag.Pack();
            Assert.IsFalse(bag.AddDuffle(700));
            Assert.AreEqual(1200,bag.Value);
        }

        [Test]
        public void SinglePickupsFillAroundAnExistingStackWithoutMovingIt()
        {
            var bag = new Backpack();
            bag.Pack();
            Assert.IsTrue(bag.Move(0, new Vector2Int(1, 2), false));
            var original = bag[0];
            for (int count = 2; count <= 12; count++)
            {
                Assert.IsTrue(bag.Pack());
                Assert.AreEqual((count+1)/2, bag.Count);
            }
            Assert.AreEqual(original, bag[0]);
            for (int i = 0; i < bag.Count; i++) Assert.IsTrue(bag.Fits(bag[i], i));
        }

        [Test]
        public void SeventhStackDoesNotChangeTheHaul()
        {
            var bag = new Backpack();
            for (int i = 0; i < 12; i++) Assert.IsTrue(bag.Pack());
            Assert.IsFalse(bag.Pack());
            Assert.AreEqual(6, bag.Count);
            Assert.AreEqual(1200, bag.Value);
            bag.Discard(2);
            Assert.AreEqual(1000, bag.Value);
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(1100, bag.Value);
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
            Assert.IsFalse(bag.Move(0, new Vector2Int(0,2), true));
            Assert.IsFalse(bag.Move(0, new Vector2Int(-1,0), false));
            Assert.AreEqual(original, bag[0]);
        }

        [Test]
        public void AutoPlacementUsesTheLastVerticalGap()
        {
            var bag = new Backpack();
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(bag.Receive(ItemInstance.Loot(ItemDefinition.Cash,200)));
                Assert.IsTrue(bag.Move(i, new Vector2Int(i,1), bag[i].width == 2));
            }
            Assert.IsTrue(bag.Receive(ItemInstance.Loot(ItemDefinition.Cash,200)));
            Assert.IsTrue(bag.Receive(ItemInstance.Loot(ItemDefinition.Cash,200)));
            bag.Discard(2);
            Assert.IsTrue(bag.Receive(ItemInstance.Loot(ItemDefinition.Cash,200)));
            Assert.AreEqual(new RectInt(2,1,1,2), bag[5]);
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
            for (int i=0;i<11;i++) Assert.IsTrue(stash.AddDuffle(0));
            bag.AddDuffle(800);
            bag.Withdraw(0);
            Assert.AreEqual(1,bag.StashAll(stash));
            Assert.AreEqual(48,stash.Used);
            Assert.AreEqual(100,bag.Value);
            Assert.AreEqual(700,stash.Value);
            Assert.AreEqual(0,bag.StashAll(stash));
            Assert.AreEqual(1,bag.Count);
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
            Assert.AreEqual(6,loaded.stash.Height);
            Assert.AreEqual(new RectInt(7,4,1,2),loaded.stash[0]);
        }
    }
}
