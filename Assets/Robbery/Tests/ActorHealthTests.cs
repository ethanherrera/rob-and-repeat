using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class ActorHealthTests
    {
        [TestCase(StrikeKind.Swing, false, false, 3)]
        [TestCase(StrikeKind.Swing, true, false, 2)]
        [TestCase(StrikeKind.Stab, false, false, 2)]
        [TestCase(StrikeKind.Stab, true, false, 1)]
        [TestCase(StrikeKind.Bullet, false, false, 3)]
        [TestCase(StrikeKind.Bullet, true, false, 3)]
        [TestCase(StrikeKind.Bullet, false, true, 1)]
        [TestCase(StrikeKind.Swing, false, true, 3)]
        public void RequiredHits(StrikeKind kind, bool behind, bool head, int hits)
        {
            var actor = new ActorHealth();
            for (int i = 0; i < hits; i++)
            {
                Assert.IsFalse(actor.Dead);
                actor.Hit(kind, behind, head);
            }
            Assert.IsTrue(actor.Dead);
            actor.Hit(kind, behind, head);
            Assert.AreEqual(0, actor.Remaining);
        }

        [TestCase(true,false)]
        [TestCase(false,true)]
        public void OnlyTheFinishingBulletDecidesKnockout(bool earlyLimb,bool finalLimb)
        {
            var actor=new ActorHealth();
            actor.Hit(StrikeKind.Bullet,false,false,earlyLimb);
            actor.Hit(StrikeKind.Bullet,false,false,earlyLimb);
            Assert.False(actor.Incapacitated);
            actor.Hit(StrikeKind.Bullet,false,false,finalLimb);
            Assert.True(actor.Incapacitated);
            Assert.AreEqual(finalLimb,actor.KnockedOut);
            Assert.AreEqual(!finalLimb,actor.Dead);
            Assert.AreEqual(finalLimb ? Crime.Assault : Crime.Killing,actor.Injury);
            actor.Hit(StrikeKind.Bullet,false,true);
            Assert.AreEqual(finalLimb,actor.KnockedOut);
            actor.Restore();
            Assert.False(actor.Incapacitated || actor.KnockedOut || actor.Dead);
        }

        [Test]
        public void BashRequiresRearArcAndNeverKills()
        {
            var actor=new ActorHealth();
            actor.Hit(StrikeKind.Bash,false,false);
            Assert.AreEqual(ActorHealth.Maximum,actor.Remaining);
            actor.Hit(StrikeKind.Bash,true,true);
            Assert.True(actor.KnockedOut && !actor.Dead);
        }

        [Test]
        public void RearArcUsesRelativePositionAndIgnoresHeight()
        {
            Assert.IsTrue(ActorHealth.FromBehind(Vector3.left, new Vector3(1, 3, 1)));
            Assert.IsFalse(ActorHealth.FromBehind(Vector3.left, new Vector3(1, 0, 2)));
            Assert.IsFalse(ActorHealth.FromBehind(Vector3.left, Vector3.up));
            Assert.IsFalse(ActorHealth.FromBehind(Vector3.left, Vector3.left));
        }

        [Test]
        public void DamagePersistsBetweenWeapons()
        {
            var actor = new ActorHealth();
            actor.Hit(StrikeKind.Swing, true, false);
            actor.Hit(StrikeKind.Bullet, false, false);
            Assert.AreEqual(1, actor.Remaining);
            actor.Hit(StrikeKind.Swing, false, false);
            Assert.IsTrue(actor.Dead);
        }
    }
}
