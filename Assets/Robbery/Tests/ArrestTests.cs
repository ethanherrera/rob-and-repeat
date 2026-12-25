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
        public void GuardAndOfficersShareTheSameTwoSeconds()
        {
            var contacts=new bool[Store.SecuritySlot+1];
            var meter=new ArrestMeter(contacts.Length);
            contacts[Store.SecuritySlot]=true;
            meter.Advance(contacts,.5f);
            Assert.False(meter.PoliceContact);
            contacts[0]=contacts[1]=true;
            meter.Advance(contacts,1);
            Assert.True(meter.PoliceContact);
            Assert.AreEqual(.75f,meter.Progress);
            meter.Interrupt(Store.SecuritySlot);
            meter.Advance(contacts,.5f);
            Assert.True(meter.Busted);
        }

        [Test]
        public void ContinuousCoveragePreservesOneClockAcrossHandoffs()
        {
            var meter=new ArrestMeter();
            meter.Advance(new[]{true,true},.5f);
            Assert.AreEqual(.25f,meter.Progress);
            meter.Advance(new[]{true,false},.5f);
            Assert.AreEqual(.5f,meter.Progress);
            meter.Advance(new[]{false,true},.25f);
            Assert.AreEqual(.625f,meter.Progress);
            meter.Advance(new[]{false,false},0);
            Assert.AreEqual(.625f,meter.Progress);
            meter.Advance(new[]{false,false},.01f);
            Assert.Zero(meter.Progress);
        }

        [Test]
        public void InterruptOnlyClearsTheClockWhenNobodyRemains()
        {
            var meter=new ArrestMeter();
            meter.Advance(new[]{true,false},.2f);
            meter.Advance(new[]{true,true},.8f);
            Assert.AreEqual(.5f,meter.Progress,.0001f);
            meter.Interrupt(0);
            Assert.AreEqual(.5f,meter.Progress,.0001f);
            meter.Advance(new[]{true,true},.4f);
            meter.Interrupt(1);
            Assert.AreEqual(.7f,meter.Progress,.0001f);
        }

        [Test]
        public void LastMomentHitPreventsBusted()
        {
            var meter=new ArrestMeter();
            meter.Advance(new[]{false,true},1.995f);
            meter.Interrupt(1);
            meter.Advance(new[]{false,true},.016f);
            Assert.AreEqual(.008f,meter.Progress,.0001f);
        }

        [TestCase(1,2f)]
        [TestCase(2,2f)]
        public void ArrestFinishesOnceAndStaysFinal(int officers,float seconds)
        {
            var meter=new ArrestMeter();
            meter.Advance(new[]{true,officers==2},seconds-.01f);
            Assert.IsFalse(meter.Busted);
            meter.Advance(new[]{true,officers==2},.011f);
            Assert.IsTrue(meter.Busted);
            meter.Interrupt(0);
            meter.Advance(new[]{false,false},1);
            Assert.IsTrue(meter.Busted);
        }
    }
}
