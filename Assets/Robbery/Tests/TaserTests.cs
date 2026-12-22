using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class TaserTests
    {
        readonly TaserProfile profile=new();

        [Test]
        public void AimTracksUntilCommitThenKeepsTheWorldPoint()
        {
            var shot=new Taser();
            Assert.IsTrue(shot.Begin(0,Vector3.zero));
            Assert.IsFalse(shot.Begin(1,Vector3.one));
            Assert.IsFalse(shot.Advance(profile,Vector3.forward,.86f));
            Assert.IsTrue(shot.Committed);
            Assert.IsTrue(shot.Advance(profile,Vector3.left,.35f));
            Assert.AreEqual(Vector3.forward,shot.Target);
            shot.Cancel();
            Assert.IsFalse(shot.Committed);
            Assert.Zero(shot.Progress);
            Assert.IsTrue(shot.Begin(1,Vector3.up));
        }

        [Test]
        public void RecoveryProtectsAgainstChainStunsIncludingAcrossLongFrames()
        {
            var status=new PlayerStatus();
            Assert.IsTrue(status.Stun(profile));
            status.Advance(0);
            Assert.AreEqual(2,status.Remaining);
            Assert.IsFalse(status.Stun(profile));
            status.Advance(2.25f);
            Assert.IsFalse(status.Stunned);
            Assert.AreEqual(2.75f,status.Immunity);
            Assert.IsFalse(status.Stun(profile));
            status.Advance(2.75f);
            Assert.IsTrue(status.Stun(profile));
        }

        [Test]
        public void ShopTaserSettingsAndSoundEffectsLoad()
        {
            var p=Resources.Load<ActorProfiles>("ActorProfiles").taser;
            Assert.AreEqual(6,p.range);
            Assert.AreEqual(1.2f,p.windup);
            Assert.AreEqual(.35f,p.commit);
            Assert.AreEqual(5,p.cooldown);
            Assert.AreEqual(2,p.duration);
            Assert.AreEqual(3,p.immunity);
            foreach(var name in new[]{"TaserAim","TaserFire","TaserStun"})
                Assert.Greater(Resources.Load<AudioClip>("Audio/"+name).length,.1f);
        }
    }
}
