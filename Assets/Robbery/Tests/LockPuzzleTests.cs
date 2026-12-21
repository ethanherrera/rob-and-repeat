using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class LockPuzzleTests
    {
        static Backpack Gear(int count)
        {
            var inv=new GarageInventory();
            inv.stash.AddDuffle(1000);
            for (int i=0;i<count;i++) Assert.IsTrue(inv.BuyLockpick());
            inv.stash.Discard(0);
            inv.stash.StashAll(inv.pack);
            return inv.pack;
        }

        static void Wait(LockPuzzle game,bool match)
        {
            for (int i=0;i<1000;i++)
            {
                if (game.Ready && (game.Kind==LockPuzzle.Game.Memory ? game.Light==game.Target : game.Close)==match) return;
                game.Advance(.01f);
            }
            Assert.Fail("Unreachable input window");
        }

        [TestCase(LockPuzzle.Game.Timing)]
        [TestCase(LockPuzzle.Game.SweetSpot)]
        [TestCase(LockPuzzle.Game.Memory)]
        public void EachMissAndUnlockCostOne(LockPuzzle.Game kind)
        {
            var bag=Gear(3);
            var game=new LockPuzzle(kind);
            int initial=game.Target;
            game.Begin();
            Assert.AreEqual(initial,game.Target);
            if (game.Watching) Assert.AreEqual(LockPuzzle.Result.None,game.Press(bag));
            Wait(game,false);
            Assert.AreEqual(LockPuzzle.Result.Miss,game.Press(bag));
            Assert.AreEqual(2,bag.PickCount);
            Assert.AreEqual(LockPuzzle.Result.None,game.Press(bag));
            for (int i=0;i<game.Length;i++)
            {
                Wait(game,true);
                var result=game.Press(bag);
                bool last=i==game.Length-1;
                Assert.AreEqual(last?LockPuzzle.Result.Unlocked:LockPuzzle.Result.Set,result);
                Assert.AreEqual(last?1:2,bag.PickCount);
            }
            game.Begin();
            Assert.IsTrue(game.Solved);
            Assert.AreEqual(LockPuzzle.Result.None,game.Press(bag));
            Assert.AreEqual(1,bag.PickCount);
        }

        [Test]
        public void MemoryReplaysSameSequenceAfterError()
        {
            var bag=Gear(2);
            var game=new LockPuzzle(LockPuzzle.Game.Memory);
            int first=game.Target;
            Wait(game,true);
            game.Press(bag);
            Wait(game,false);
            game.Press(bag);
            Assert.IsTrue(game.Watching);
            Assert.AreEqual(first,game.Target);
            Assert.AreEqual(0,game.Step);
            Assert.AreEqual(1,bag.PickCount);
        }

        [Test]
        public void NoFreeAttemptsOrCrossConsumption()
        {
            var inv=new GarageInventory();
            inv.stash.AddDuffle(100);
            inv.BuyZipTie();
            inv.BuyLockpick();
            var game=new LockPuzzle(LockPuzzle.Game.Timing);
            Wait(game,false);
            Assert.AreEqual(LockPuzzle.Result.Empty,game.Press(inv.stash));
            Wait(game,true);
            Assert.AreEqual(LockPuzzle.Result.Empty,game.Press(inv.stash));
            Assert.IsFalse(game.Solved);
            Assert.IsTrue(inv.stash.UseZipTie());
        }

        [Test]
        public void PicksAndTiesSaveAsDistinctTenUnitStacks()
        {
            var data=GameSaveData.NewCareer();
            var inv=data.inventory;
            for (int i=0;i<6;i++) inv.stash.Pack();
            inv.BuyZipTie();
            for (int i=0;i<11;i++) Assert.IsTrue(inv.BuyLockpick());
            var copy=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            Assert.IsTrue(SaveValidator.Valid(copy));
            var stash=copy.inventory.stash;
            Assert.AreEqual(11,stash.PickCount);
            Assert.AreEqual(7,stash.Used);
            Assert.AreEqual(0,stash.Value);
            Assert.IsTrue(stash.UsePick());
            Assert.AreEqual(6,stash.Used);
            Assert.AreEqual(1,stash.ItemAt(stash.ZipTieIndex).Quantity);
        }
    }
}
