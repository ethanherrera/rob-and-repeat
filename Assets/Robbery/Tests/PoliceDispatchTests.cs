using NUnit.Framework;

namespace RobAndRepeat.Tests
{
    public class PoliceDispatchTests
    {
        [Test]
        public void BriefObstructionPausesAimWithoutAllowingShots()
        {
            var gun=new CopPistol();
            gun.Advance(.01f,true);
            gun.Advance(CopPistol.AimSeconds-.05f,true);
            Assert.IsFalse(gun.Advance(.08f,false));
            Assert.AreEqual(15,gun.Rounds);
            Assert.IsFalse(gun.Advance(.02f,true));
            Assert.IsTrue(gun.Advance(.04f,true));
            Assert.IsFalse(gun.Advance(.31f,false));
            Assert.AreEqual(14,gun.Rounds);
        }

        [Test]
        public void OfficerMagazinesReloadIndependentlyWithUnlimitedReserves()
        {
            var a=new CopPistol();
            var b=new CopPistol();
            for (int cycle=0;cycle<3;cycle++)
            {
                int shots=0;
                for (int i=0;i<1000 && a.State!=CopPistol.Phase.Reload;i++)
                    if (a.Advance(.1f,true)) shots++;
                Assert.AreEqual(15,shots);
                Assert.AreEqual(0,a.Rounds);
                Assert.AreEqual(15,b.Rounds);
                a.Interrupt();
                Assert.IsFalse(a.Advance(1.99f,true));
                Assert.AreEqual(0,a.Rounds);
                Assert.IsFalse(a.Advance(.02f,false));
                Assert.AreEqual(15,a.Rounds);
            }
        }

        [Test]
        public void CoverAndDamageRequireAnotherFullWarning()
        {
            var gun=new CopPistol();
            Assert.IsFalse(gun.Advance(.01f,true));
            Assert.IsFalse(gun.Advance(.65f,true));
            Assert.IsFalse(gun.Advance(.16f,false));
            Assert.IsFalse(gun.Tracking);
            Assert.IsFalse(gun.Advance(.5f,true));
            Assert.IsFalse(gun.Advance(.65f,true));
            Assert.IsTrue(gun.Advance(.11f,true));
            gun.Interrupt();
            Assert.IsFalse(gun.Advance(.31f,true));
            Assert.IsFalse(gun.Advance(.2f,true));
            Assert.IsFalse(gun.Advance(.65f,true));
            Assert.AreEqual(14,gun.Rounds);
            Assert.Less(CopPistol.Accuracy(10,true),CopPistol.Accuracy(10,false));
        }

        [Test]
        public void SecondDispatchStartsWithFreshClockAndNoGuard()
        {
            var dispatch=new PoliceDispatch();
            var tactics=new CopTactics(new CornerShopLayout());
            dispatch.Report(Crime.Assault);
            dispatch.Advance(PoliceDispatch.ResponseSeconds);
            var center=UnityEngine.Vector3.zero;
            tactics.Assign(true,true,center,center,new CornerShopLayout().GuardPost);
            Assert.AreEqual(1,tactics.Guard);
            Assert.IsTrue(dispatch.UpdatePursuit(true,false,false,14));
            tactics.Reset();
            Assert.AreEqual(-1,tactics.Guard);
            Assert.IsTrue(dispatch.Report(Crime.Robbery));
            Assert.AreEqual(2,dispatch.Requested);
            Assert.AreEqual(10,dispatch.Remaining);
            Assert.IsFalse(dispatch.Pursued);
        }

        [Test]
        public void ReportsUpgradeOneResponseWithoutRestartingIt()
        {
            var dispatch=new PoliceDispatch();
            Assert.AreEqual(0,dispatch.Requested);
            Assert.IsTrue(dispatch.Report(Crime.Robbery));
            Assert.AreEqual(2,dispatch.Requested);
            dispatch.Advance(5);
            Assert.IsTrue(dispatch.Report(Crime.Assault));
            Assert.AreEqual(2,dispatch.Requested);
            Assert.AreEqual(5,dispatch.Remaining);
            dispatch.Advance(4.99f);
            Assert.IsFalse(dispatch.OnScene);
            dispatch.Advance(.011f);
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
        public void OnlyTheCurrentSegmentBlinksWhileHidden()
        {
            var d=new PoliceDispatch();
            d.Report(Crime.Assault);
            Assert.Zero(Robbery.HeatDim(d,2,.5f));
            d.Advance(10);
            d.UpdatePursuit(true,false,false,1);
            Assert.Zero(Robbery.HeatDim(d,1,.5f));
            Assert.Zero(Robbery.HeatDim(d,2,0));
            Assert.Greater(Robbery.HeatDim(d,2,.5f),.8f);
            d.UpdatePursuit(true,true,false,.1f);
            Assert.Zero(Robbery.HeatDim(d,2,.5f));
            d.UpdatePursuit(true,false,false,8);
            Assert.Zero(Robbery.HeatDim(d,2,.5f));
            Assert.Greater(Robbery.HeatDim(d,1,.5f),.8f);
            d.UpdatePursuit(true,false,false,6);
            Assert.Zero(Robbery.HeatDim(d,1,.5f));
        }

        [Test]
        public void SightResetsOnlyCurrentHeatStep()
        {
            var dispatch=new PoliceDispatch();
            dispatch.Report(Crime.Killing);
            dispatch.Advance(PoliceDispatch.ResponseSeconds);
            Assert.IsFalse(dispatch.UpdatePursuit(false,false,false,6));
            Assert.IsFalse(dispatch.Pursued);
            dispatch.UpdatePursuit(true,true,false,.1f);
            Assert.IsTrue(dispatch.Pursued);
            Assert.IsFalse(dispatch.UpdatePursuit(true,false,false,2.9f));
            dispatch.UpdatePursuit(true,true,false,.01f);
            Assert.IsFalse(dispatch.UpdatePursuit(true,false,false,2.9f));
            Assert.AreEqual(Crime.Killing,dispatch.Heat);
            Assert.IsFalse(dispatch.UpdatePursuit(true,false,false,9.11f));
            Assert.AreEqual(Crime.Assault,dispatch.Heat);
            Assert.IsTrue(dispatch.Cooling);
            dispatch.UpdatePursuit(true,false,false,20,true);
            Assert.IsFalse(dispatch.Cooling);
            Assert.AreEqual(Crime.Assault,dispatch.Heat);
            dispatch.UpdatePursuit(true,false,false,8);
            Assert.AreEqual(Crime.Robbery,dispatch.Heat);
            Assert.IsTrue(dispatch.UpdatePursuit(true,false,false,6));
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
            dispatch.Advance(PoliceDispatch.ResponseSeconds);
            dispatch.UpdatePursuit(true,true,true,4);
            Assert.IsTrue(dispatch.Pursued);
            Assert.IsFalse(dispatch.UpdatePursuit(false,false,false,2));
            Assert.IsFalse(dispatch.UpdatePursuit(false,false,false,0));
            Assert.IsTrue(dispatch.UpdatePursuit(false,false,false,4));
            Assert.AreEqual(Crime.None,dispatch.Heat);
        }

        [Test]
        public void LossesEscalateOnlyWithinAnIncidentAndQuietCancelsBackup()
        {
            var dispatch=new PoliceDispatch();
            dispatch.Report(Crime.Killing);
            dispatch.Advance(10);
            dispatch.OfficerDown();
            Assert.AreEqual(Crime.Killing,dispatch.Heat);
            dispatch.OfficerDown();
            Assert.AreEqual(Crime.Manhunt,dispatch.Heat);
            dispatch.SquadCleared();
            Assert.AreEqual(25,dispatch.Remaining);
            Assert.AreEqual(3,dispatch.Requested);
            dispatch.Advance(16);
            dispatch.UpdatePursuit(false,false,false,16);
            Assert.AreEqual(Crime.Killing,dispatch.Heat);
            dispatch.Advance(9);
            dispatch.OfficerDown();
            Assert.AreEqual(Crime.Manhunt,dispatch.Heat);
            dispatch.OfficerDown();
            Assert.AreEqual(Crime.Lockdown,dispatch.Heat);
            dispatch.SquadCleared();
            Assert.AreEqual(4,dispatch.Requested);
            Assert.AreEqual(20,dispatch.Remaining);
            for(int i=0;i<10;i++)
            {
                dispatch.Advance(20);
                dispatch.OfficerDown();
                dispatch.SquadCleared();
                Assert.AreEqual(20,dispatch.Remaining);
            }
            dispatch.Advance(20);
            Assert.IsTrue(dispatch.UpdatePursuit(false,false,false,62));
            dispatch.Report(Crime.Killing);
            dispatch.Advance(10);
            dispatch.OfficerDown();
            Assert.AreEqual(Crime.Killing,dispatch.Heat);
            dispatch.SquadCleared();
            dispatch.Advance(26);
            Assert.IsTrue(dispatch.UpdatePursuit(false,false,false,26));
            Assert.IsFalse(dispatch.Replacement);
            Assert.Zero(dispatch.Requested);
            Assert.Zero(dispatch.Remaining);
        }

        [Test]
        public void DowngradeRequiresFreshEvidenceToReportAgain()
        {
            var w=new WitnessCall(1,1);
            w.Alarm(Crime.Killing);
            w.Acknowledge(Crime.Killing);
            w.Acknowledge(Crime.Assault);
            Assert.IsFalse(w.Tick(30,false));
            w.NewOffense(Crime.Killing,Crime.Assault);
            Assert.IsTrue(w.Alarm(Crime.Killing));
            Assert.IsTrue(w.Tick(10,false));
        }

        [Test]
        public void CoveredWitnessStopsAndCanReportNewCrime()
        {
            var w=new WitnessCall(1,1);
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
            Assert.IsTrue(w.Calling);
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
            var w=new WitnessCall(1,1);
            w.Acknowledge(Crime.Assault);
            w.Threaten(4);
            Assert.IsFalse(w.Tick(5,false));
            Assert.AreEqual(0,w.Compliance);
            Assert.IsFalse(w.Calling);
        }
    }
}
