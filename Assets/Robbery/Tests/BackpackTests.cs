using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class BackpackTests
    {
        [Test]
        public void CounterPickupTakesOnlyAvailableStacksAndRespectsCapacity()
        {
            var bag = new Backpack();
            Assert.AreEqual(0, bag.PackUpTo(0));
            Assert.AreEqual(3, bag.PackUpTo(3));
            Assert.AreEqual(3, bag.PackUpTo(5));
            Assert.AreEqual(0, bag.PackUpTo(2));
            Assert.AreEqual(600, bag.Value);
            bag.Discard(1);
            Assert.AreEqual(1, bag.PackUpTo(2));
        }

        [Test]
        public void CounterPickupFillsAroundAnExistingStackWithoutMovingIt()
        {
            var bag = new Backpack();
            bag.Pack();
            Assert.IsTrue(bag.Move(0, new Vector2Int(1, 2), false));
            var original = bag[0];
            Assert.AreEqual(5, bag.PackUpTo(7));
            Assert.AreEqual(original, bag[0]);
            for (int i = 0; i < bag.Count; i++) Assert.IsTrue(bag.Fits(bag[i], i));
        }

        [Test]
        public void SeventhStackDoesNotChangeTheHaul()
        {
            var bag = new Backpack();
            for (int i = 0; i < 6; i++) Assert.IsTrue(bag.Pack());
            Assert.IsFalse(bag.Pack());
            Assert.AreEqual(6, bag.Count);
            Assert.AreEqual(600, bag.Value);
            bag.Discard(2);
            Assert.AreEqual(500, bag.Value);
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(600, bag.Value);
        }

        [Test]
        public void InvalidDropsKeepTheOriginalPositionAndOrientation()
        {
            var bag = new Backpack();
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
                Assert.IsTrue(bag.Pack());
                Assert.IsTrue(bag.Move(i, new Vector2Int(i,1), bag[i].width == 2));
            }
            Assert.IsTrue(bag.Pack());
            Assert.IsTrue(bag.Pack());
            bag.Discard(2);
            Assert.IsTrue(bag.Pack());
            Assert.AreEqual(new RectInt(2,1,1,2), bag[5]);
        }
    }
}
