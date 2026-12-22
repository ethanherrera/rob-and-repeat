using NUnit.Framework;

namespace RobAndRepeat.Tests
{
    public sealed class JobGradeTests
    {
        [Test]
        public void JewelrySurvivesEscapeAndSaveWithoutBecomingCash()
        {
            var data=GameSaveData.NewCareer();
            var pack=new Backpack();
            foreach (var id in new[]{"Solitaire","Emerald","Royale","Ruby","Bangle","Pearls"})
            {
                Assert.IsNotNull(Jewelry.Icon(id));
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.GameObject>("Jewel"+id));
                Assert.IsTrue(pack.Receive(ItemInstance.Create(id)));
                Assert.IsTrue(data.inventory.stash.Receive(ItemInstance.Create(id)));
                Assert.IsTrue(data.inventory.stash.Receive(ItemInstance.Create(id)));
                Assert.AreEqual(Cue.JewelryDrop,ItemSounds.Resolve(id,ItemAction.Drop));
            }
            data.CompleteJob(JobOutcome.Escaped,pack,null);
            var json=UnityEngine.JsonUtility.ToJson(data);
            var copy=UnityEngine.JsonUtility.FromJson<GameSaveData>(json);
            Assert.IsTrue(SaveValidator.Valid(copy));
            Assert.AreEqual(json,UnityEngine.JsonUtility.ToJson(copy));
            Assert.AreEqual(4400,copy.inventory.pack.LootValue);
            Assert.AreEqual(8800,copy.inventory.stash.LootValue);
            Assert.AreEqual(0,copy.inventory.stash.Value);
        }

        [TestCase(-100, 1600, "F", 0)]
        [TestCase(0, 0, "F", 0)]
        [TestCase(0, 1600, "F", 0)]
        [TestCase(1, 1600, "D", 0)]
        [TestCase(100, 1600, "D", 6)]
        [TestCase(700, 1600, "D", 44)]
        [TestCase(499, 1000, "D", 50)]
        [TestCase(800, 1600, "D", 50)]
        [TestCase(1000, 1600, "D", 63)]
        [TestCase(699, 1000, "D", 70)]
        [TestCase(700, 1000, "C", 70)]
        [TestCase(1200, 1600, "C", 75)]
        [TestCase(800, 1000, "B", 80)]
        [TestCase(1400, 1600, "B", 88)]
        [TestCase(900, 1000, "A", 90)]
        [TestCase(1500, 1600, "A", 94)]
        [TestCase(1600, 1600, "S", 100)]
        public void GradeUsesExactShareBeforeRounding(int haul,int total,string letter,int percent)
        {
            var grade = new JobGrade(haul,total);
            Assert.AreEqual(letter,grade.Letter);
            Assert.AreEqual(letter!="F",grade.Passed);
            Assert.AreEqual(percent,grade.Percent);
        }

        [TestCase(JobOutcome.Died)]
        [TestCase(JobOutcome.Busted)]
        [TestCase(JobOutcome.Abandoned)]
        public void FailedOutcomeOverridesEvenAFullHaul(JobOutcome outcome)
        {
            var grade = new JobGrade(1600,1600,outcome);
            Assert.AreEqual("F",grade.Letter);
            Assert.IsFalse(grade.Passed);
        }

        [Test]
        public void TwoDufflesFitAllSixteenStacks()
        {
            var pack = new Backpack();
            pack.AddDuffle(0);
            var stash = Backpack.Stash();
            stash.AddDuffle(0);
            Assert.IsTrue(stash.QuickTransfer(0,pack));
            for (int i=0;i<16;i++) Assert.IsTrue(pack.Pack());
            Assert.AreEqual(1600,pack.Value);
        }
    }
}
