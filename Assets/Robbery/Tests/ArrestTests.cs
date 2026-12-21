using NUnit.Framework;

namespace RobAndRepeat.Tests
{
    public class ArrestTests
    {
        [Test]
        public void PoliceConfirmTwiceAsFastAndKeepChasingWithoutSight()
        {
            var police=new ActorVision();
            var civilian=new ActorVision();
            police.Advance(true,.45f,.75f,.55f);
            police.Advance(false,1,.75f,.55f);
            Assert.AreEqual(0,police.Suspicion);
            Assert.IsTrue(police.Advance(true,.75f,.75f,.55f));
            Assert.IsFalse(civilian.Advance(true,.75f));
            Assert.AreEqual(.55f,police.AlertRemaining);
            police.Advance(false,10);
            Assert.IsTrue(police.Confirmed);
            Assert.AreEqual(0,police.AlertRemaining);
        }

        [Test]
        public void SharedAlertSkipsSuspicionWithoutRestartingTheFlash()
        {
            var vision=new ActorVision();
            int alerts=0;
            vision.Alerted+=()=>alerts++;
            vision.Advance(true,.2f,.75f,.55f);
            vision.Confirm(.55f);
            Assert.IsTrue(vision.Confirmed);
            Assert.AreEqual(0,vision.Suspicion);
            vision.Advance(false,.3f);
            vision.Confirm(.55f);
            Assert.AreEqual(.25f,vision.AlertRemaining,.001f);
            Assert.AreEqual(1,alerts);
        }

        [Test]
        public void LosingOneOfficerSlowsProgressAndLosingBothClearsIt()
        {
            var meter=new ArrestMeter();
            meter.Advance(2,.5f);
            Assert.AreEqual(.375f,meter.Progress);
            meter.Advance(1,.5f);
            Assert.AreEqual(.625f,meter.Progress);
            meter.Advance(0,0);
            Assert.AreEqual(.625f,meter.Progress);
            meter.Advance(0,.01f);
            Assert.AreEqual(0,meter.Progress);
        }

        [TestCase(1,2f)]
        [TestCase(2,4f/3)]
        public void ArrestFinishesOnceAndStaysFinal(int officers,float seconds)
        {
            var meter=new ArrestMeter();
            meter.Advance(officers,seconds-.01f);
            Assert.IsFalse(meter.Busted);
            meter.Advance(officers,.011f);
            Assert.IsTrue(meter.Busted);
            meter.Advance(0,1);
            Assert.IsTrue(meter.Busted);
        }
    }
}
