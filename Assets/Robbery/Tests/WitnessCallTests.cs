using NUnit.Framework;

namespace RobAndRepeat.Tests
{
    public sealed class WitnessCallTests
    {
        [Test]
        public void OnlyUninterruptedCallsComplete()
        {
            var call=new WitnessCall(5);
            Assert.IsFalse(call.Tick(100,false));
            call.Alarm();
            Assert.IsFalse(call.Tick(5,false));
            Assert.IsTrue(call.Calling);
            Assert.IsFalse(call.Tick(1.5f,false));
            Assert.AreEqual(0,call.Progress);
            Assert.IsFalse(call.Tick(2,false));
            Assert.AreEqual(.5f,call.Progress);
            Assert.IsFalse(call.Tick(0,false));
            Assert.IsTrue(call.Tick(2,false));
        }

        [Test]
        public void RingCoversPhoneReachAndDialUntilThePoliceAreAlerted()
        {
            var call=new WitnessCall(4);
            call.Alarm();
            call.Tick(4,false);
            Assert.AreEqual(0,call.RingProgress);
            Assert.IsFalse(call.Tick((WitnessCall.ReachSeconds+WitnessCall.DialSeconds)/2,false));
            Assert.AreEqual(.5f,call.RingProgress,.001f);
            Assert.IsTrue(call.Tick((WitnessCall.ReachSeconds+WitnessCall.DialSeconds)/2,false));
            Assert.AreEqual(1,call.RingProgress);
            call.Threaten(14);
            Assert.AreEqual(0,call.RingProgress);
        }

        [Test]
        public void ThreatsInterruptAndRefreshWithoutResumingOldCall()
        {
            var call=new WitnessCall(4);
            call.Alarm();
            call.Tick(9,false);
            call.Threaten(12);
            Assert.IsFalse(call.Calling);
            Assert.AreEqual(0,call.Progress);
            call.Tick(11,false);
            call.Threaten(15);
            call.Tick(15,false);
            Assert.IsFalse(call.Calling);
            Assert.IsFalse(call.Tick(2,true)); // Standing animation
            call.Tick(.9f,false);
            Assert.IsFalse(call.Calling);
            call.Tick(.1f,false);
            Assert.IsTrue(call.Calling);
            Assert.IsFalse(call.Tick(5,false));
            Assert.IsTrue(call.Tick(.5f,false));
        }

        [Test]
        public void RegisterWorkAndPauseDoNotConsumeCompliance()
        {
            var clerk=new WitnessCall(5);
            var customer=new WitnessCall(5);
            clerk.Threaten(12);
            customer.Alarm();
            Assert.IsFalse(clerk.Tick(30,true));
            Assert.IsFalse(clerk.Tick(0,false));
            Assert.AreEqual(12,clerk.Compliance);
            Assert.IsTrue(customer.Tick(11,false));
            Assert.IsFalse(clerk.Tick(18,false));
            Assert.IsTrue(clerk.Tick(.5f,false));
        }
    }
}
