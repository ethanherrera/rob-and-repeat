using NUnit.Framework;

namespace RobAndRepeat.Tests
{
    public class PlayerStaminaTests
    {
        [Test]
        public void ExhaustionRequiresFullRefillThenHidesReadyNotice()
        {
            var stamina = new PlayerStamina();
            Assert.IsFalse(stamina.Visible);
            stamina.Tick(9.5f,true);
            Assert.IsFalse(stamina.Exhausted);
            stamina.Tick(.5f,true);
            Assert.IsTrue(stamina.Exhausted);
            stamina.Tick(.75f,false);
            Assert.AreEqual(0,stamina.Seconds);
            stamina.Tick(5f,true);
            Assert.AreEqual(9.5f,stamina.Seconds);
            Assert.IsTrue(stamina.Exhausted);
            stamina.Tick(.25f,false);
            Assert.IsFalse(stamina.Exhausted);
            Assert.IsTrue(stamina.Visible);
            stamina.Tick(1,false);
            Assert.IsFalse(stamina.Visible);
        }

        [Test]
        public void PartialRecoveryCanBeInterruptedAndPauseFreezesTimers()
        {
            var stamina = new PlayerStamina();
            stamina.Tick(6,true);
            stamina.Tick(0,false);
            stamina.Tick(1.5f,false);
            Assert.AreEqual(5,stamina.Seconds);
            Assert.IsTrue(stamina.Recovering);
            stamina.Tick(2,true);
            stamina.Tick(.5f,false);
            Assert.AreEqual(3,stamina.Seconds);
            Assert.IsFalse(stamina.Recovering);
        }
    }
}
