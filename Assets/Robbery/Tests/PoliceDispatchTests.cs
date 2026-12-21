using NUnit.Framework;

namespace RobAndRepeat.Tests
{
    public class PoliceDispatchTests
    {
        [Test]
        public void SecondDispatchStartsWithFreshClockAndNoGuard()
        {
            var dispatch=new PoliceDispatch();
            var tactics=new CopTactics(new CornerShopLayout());
            dispatch.Report(Crime.Assault);
            dispatch.Advance(8);
            var center=UnityEngine.Vector3.zero;
            tactics.Assign(true,true,center,center,new CornerShopLayout().GuardPost);
            Assert.AreEqual(1,tactics.Guard);
            Assert.IsTrue(dispatch.UpdatePursuit(true,false,false,3));
            tactics.Reset();
            Assert.AreEqual(-1,tactics.Guard);
            Assert.IsTrue(dispatch.Report(Crime.Robbery));
            Assert.AreEqual(1,dispatch.Requested);
            Assert.AreEqual(8,dispatch.Remaining);
            Assert.IsFalse(dispatch.Pursued);
        }

        [Test]
        public void ReportsUpgradeOneResponseWithoutRestartingIt()
        {
            var dispatch=new PoliceDispatch();
            Assert.AreEqual(0,dispatch.Requested);
            Assert.IsTrue(dispatch.Report(Crime.Robbery));
            Assert.AreEqual(1,dispatch.Requested);
            dispatch.Advance(5);
            Assert.IsTrue(dispatch.Report(Crime.Assault));
            Assert.AreEqual(2,dispatch.Requested);
            Assert.AreEqual(3,dispatch.Remaining);
            dispatch.Advance(3);
            Assert.IsTrue(dispatch.OnScene);
            Assert.IsTrue(dispatch.Report(Crime.Killing));
            Assert.IsFalse(dispatch.Report(Crime.Killing));
            Assert.IsFalse(dispatch.Report(Crime.Robbery));
            Assert.AreEqual(Crime.Killing,dispatch.Heat);
            Assert.AreEqual(2,dispatch.Requested);
            Assert.IsTrue(dispatch.OnScene);
            Assert.AreEqual(Crime.None,new PoliceDispatch().Heat);
        }

        [Test]
        public void EscapeNeedsThreeUninterruptedSecondsAfterDetection()
        {
            var dispatch=new PoliceDispatch();
            dispatch.Report(Crime.Killing);
            dispatch.Advance(8);
            Assert.IsFalse(dispatch.UpdatePursuit(false,false,false,6));
            Assert.IsFalse(dispatch.Pursued);
            dispatch.UpdatePursuit(true,true,false,.1f);
            Assert.IsTrue(dispatch.Pursued);
            Assert.IsFalse(dispatch.UpdatePursuit(true,false,false,2.9f));
            dispatch.UpdatePursuit(true,true,false,.01f);
            Assert.IsFalse(dispatch.UpdatePursuit(true,false,false,2.9f));
            Assert.AreEqual(Crime.Killing,dispatch.Heat);
            Assert.IsTrue(dispatch.UpdatePursuit(true,false,false,.1f));
            Assert.IsFalse(dispatch.Pursued);
            Assert.AreEqual(Crime.None,dispatch.Heat);
            Assert.IsTrue(dispatch.Report(Crime.Assault));
            Assert.IsFalse(dispatch.Pursued);
        }

        [Test]
        public void ArrestBlocksEscapeAndLastCopDeathDoesNotStrandThePlayer()
        {
            var dispatch=new PoliceDispatch();
            dispatch.Report(Crime.Robbery);
            dispatch.Advance(8);
            dispatch.UpdatePursuit(true,true,true,4);
            Assert.IsTrue(dispatch.Pursued);
            Assert.IsFalse(dispatch.UpdatePursuit(false,false,false,2));
            Assert.IsFalse(dispatch.UpdatePursuit(false,false,false,0));
            Assert.IsTrue(dispatch.UpdatePursuit(false,false,false,1));
            Assert.AreEqual(Crime.None,dispatch.Heat);
        }

        [Test]
        public void CoveredWitnessStopsAndCanReportNewCrime()
        {
            var w=new WitnessCall(1);
            w.Alarm();
            w.Tick(3,false);
            Assert.IsTrue(w.Calling);
            w.Acknowledge(Crime.Robbery);
            Assert.IsFalse(w.Calling);
            Assert.IsTrue(w.Panicked);
            w.Alarm();
            Assert.IsFalse(w.Tick(30,false));
            w.Alarm(Crime.Assault);
            Assert.IsFalse(w.Tick(2,false));
            Assert.IsTrue(w.Calling);
            Assert.IsTrue(w.Alarm(Crime.Killing));
            Assert.IsFalse(w.Calling);
            Assert.AreEqual(0,w.RingProgress);
            Assert.IsFalse(w.Tick(10,true));
            Assert.IsFalse(w.Tick(2,false));
            Assert.IsTrue(w.Calling);
            Assert.IsFalse(w.Alarm(Crime.Killing));
            Assert.IsFalse(w.Alarm(Crime.Assault));
            w.Acknowledge(Crime.Assault);
            Assert.IsTrue(w.Tick(4.5f,false));
            Assert.AreEqual(Crime.Killing,w.Known);
            w.Acknowledge(Crime.Killing);
            Assert.IsFalse(w.Calling);
        }

        [Test]
        public void CoveredThreatStillExpiresWithoutAnotherCall()
        {
            var w=new WitnessCall(0);
            w.Acknowledge(Crime.Assault);
            w.Threaten(4);
            Assert.IsFalse(w.Tick(5,false));
            Assert.AreEqual(0,w.Compliance);
            Assert.IsFalse(w.Calling);
        }
    }
}
