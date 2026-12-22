using NUnit.Framework;

namespace RobAndRepeat.Tests
{
    public sealed class WitnessCallTests
    {
        [Test]
        public void ReachAndDialVaryIndependentlyAndFavorFastResponses()
        {
            var quick=new WitnessCall(0,0);
            var slow=new WitnessCall(1,1);
            var typical=new WitnessCall(.5f,.5f);
            Assert.AreEqual(3.1f,quick.Duration,.001f);
            Assert.AreEqual(6f,slow.Duration,.001f);
            Assert.AreEqual(.575f,typical.ReachSeconds,.001f);
            Assert.AreEqual(3.25f,typical.DialSeconds,.001f);
            var mixed=new WitnessCall(0,1);
            Assert.AreEqual(quick.ReachSeconds,mixed.ReachSeconds);
            Assert.AreEqual(slow.DialSeconds,mixed.DialSeconds);
            quick.Alarm();
            slow.Alarm();
            Assert.IsTrue(quick.Tick(quick.Duration,false));
            Assert.IsFalse(slow.Tick(quick.Duration,false));
        }

        [Test]
        public void AClosedReportDoesNotSuppressTheNextIncident()
        {
            var call=new WitnessCall(1,1);
            call.Threaten(12);
            call.Acknowledge(Crime.Robbery);
            call.EndIncident();
            Assert.AreEqual(12,call.Compliance);
            Assert.IsFalse(call.Pending);
            call.Settle();
            Assert.IsTrue(call.Panicked);
            call.Tick(12,false);
            call.Settle();
            Assert.IsFalse(call.Panicked);
            Assert.IsTrue(call.Alarm());
            Assert.IsTrue(call.Calling);
        }

        [Test]
        public void ClearPreservesProgressOfAnUnreportedEscalation()
        {
            var call=new WitnessCall(1,1);
            call.Acknowledge(Crime.Robbery);
            call.Alarm(Crime.Killing);
            call.Tick(4,false);
            float progress=call.RingProgress;
            call.EndIncident();
            Assert.IsTrue(call.Calling);
            Assert.AreEqual(progress,call.RingProgress);
            Assert.AreEqual(Crime.Killing,call.Known);
            Assert.IsTrue(call.Tick(4,false));
        }

        [Test]
        public void OnlyUninterruptedCallsComplete()
        {
            var call=new WitnessCall(1,1);
            Assert.IsFalse(call.Tick(100,false));
            call.Alarm();
            Assert.IsTrue(call.Calling);
            Assert.IsFalse(call.Tick(call.ReachSeconds,false));
            Assert.AreEqual(0,call.Progress);
            Assert.IsFalse(call.Tick(call.DialSeconds/2,false));
            Assert.AreEqual(.5f,call.Progress);
            Assert.IsFalse(call.Tick(0,false));
            Assert.IsTrue(call.Tick(call.DialSeconds/2,false));
        }

        [Test]
        public void RingCoversPhoneReachAndDialUntilThePoliceAreAlerted()
        {
            var call=new WitnessCall(1,1);
            call.Alarm();
            Assert.IsTrue(call.Calling);
            Assert.AreEqual(0,call.RingProgress);
            Assert.IsFalse(call.Tick(call.Duration/2,false));
            Assert.AreEqual(.5f,call.RingProgress,.001f);
            Assert.IsTrue(call.Tick(call.Duration/2,false));
            Assert.AreEqual(1,call.RingProgress);
            call.Threaten(14);
            Assert.AreEqual(0,call.RingProgress);
        }

        [Test]
        public void ThreatsInterruptAndRefreshWithoutResumingOldCall()
        {
            var call=new WitnessCall(1,1);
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
            Assert.IsFalse(call.Tick(call.Duration-.5f,false));
            Assert.IsTrue(call.Calling);
            Assert.IsTrue(call.Tick(.5f,false));
        }

        [Test]
        public void RegisterWorkAndPauseDoNotConsumeCompliance()
        {
            var clerk=new WitnessCall(1,1);
            var customer=new WitnessCall(1,1);
            clerk.Threaten(12);
            customer.Alarm();
            Assert.IsFalse(clerk.Tick(30,true));
            Assert.IsFalse(clerk.Tick(0,false));
            Assert.AreEqual(12,clerk.Compliance);
            Assert.IsTrue(customer.Tick(11,false));
            Assert.IsFalse(clerk.Tick(12+clerk.Duration-.5f,false));
            Assert.IsTrue(clerk.Tick(.5f,false));
        }
    }
}
