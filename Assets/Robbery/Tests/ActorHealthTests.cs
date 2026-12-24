using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class ActorHealthTests
    {
        [TestCase(HitZone.LeftArm)]
        [TestCase(HitZone.RightArm)]
        public void RearArmStabDisablesWeaponsWithoutInstantKill(object value)
        {
            var zone=(HitZone)value;
            var actor=new ActorHealth();
            Assert.False(actor.Apply(StrikeKind.Stab,true,zone));
            Assert.AreEqual(3,actor.Remaining);
            Assert.True(actor.Disarmed);
            Assert.AreEqual(1f,actor.Mobility);
            Assert.True(actor.Apply(StrikeKind.Bullet,false,zone));
            Assert.False(actor.Incapacitated);
            Assert.False(actor.Apply(StrikeKind.Bullet,false,zone));
            Assert.True(actor.Dead);
            actor.Restore();
            Assert.False(actor.Disarmed);
        }

        [TestCase(HitZone.Head)]
        [TestCase(HitZone.LeftLeg)]
        [TestCase(HitZone.RightArm)]
        public void LimbNeedsItsOwnThresholdEvenOnLethalSlash(object value)
        {
            var zone=(HitZone)value;
            var actor=new ActorHealth();
            Assert.False(actor.Apply(StrikeKind.Swing,true,zone));
            Assert.True(actor.Apply(StrikeKind.Swing,true,zone));
            Assert.True(actor.Dead);
            Assert.False(actor.Apply(StrikeKind.Swing,true,zone));
            actor.Restore();
            actor.Apply(StrikeKind.Swing,true,HitZone.Torso);
            Assert.AreEqual(zone==HitZone.Head,actor.Apply(StrikeKind.Swing,true,zone));
        }

        [Test]
        public void PistolHeadshotAndKnifeFinisherSeparateButTorsoAndFreshLimbStayIntact()
        {
            var actor=new ActorHealth();
            Assert.True(actor.Apply(StrikeKind.Bullet,false,HitZone.Head));
            actor.Restore();
            Assert.False(actor.Apply(StrikeKind.Stab,false,HitZone.Torso));
            Assert.False(actor.Apply(StrikeKind.Stab,false,HitZone.LeftArm));
            actor.Restore();
            Assert.False(actor.Apply(StrikeKind.Stab,true,HitZone.Torso));
            actor.Restore();
            Assert.False(actor.Apply(StrikeKind.Bullet,false,HitZone.RightArm));
            Assert.False(actor.Apply(StrikeKind.Bullet,false,HitZone.Torso));
            Assert.False(actor.Apply(StrikeKind.Bullet,false,HitZone.LeftArm));
            Assert.True(actor.Dead);
        }

        [Test]
        public void LegSlowDoesNotStackOrDisableWeapons()
        {
            var actor=new ActorHealth();
            actor.Apply(StrikeKind.Bullet,false,HitZone.LeftLeg);
            actor.Apply(StrikeKind.Swing,false,HitZone.RightLeg);
            Assert.AreEqual(.65f,actor.Mobility);
            Assert.False(actor.Disarmed);
            actor.Restore();
            Assert.AreEqual(1f,actor.Mobility);
        }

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

        [TestCase(HitZone.LeftArm,false)]
        [TestCase(HitZone.RightLeg,true)]
        public void LocalDamageAccumulatesBeforeDeath(object value,bool down)
        {
            var zone=(HitZone)value;
            var actor=new ActorHealth();
            Assert.False(actor.Apply(StrikeKind.Swing,false,zone));
            Assert.True(actor.Apply(StrikeKind.Bullet,false,zone));
            Assert.AreEqual(4,actor.DamageAt(zone));
            Assert.AreEqual(2,actor.Remaining);
            Assert.AreEqual(down,actor.KnockedOut);
            Assert.False(actor.Dead);
            Assert.False(actor.Apply(StrikeKind.Bullet,false,HitZone.Torso));
            Assert.True(actor.Dead);
            Assert.False(actor.KnockedOut);
            Assert.AreEqual(Crime.Killing,actor.Injury);
            actor.Restore();
            Assert.AreEqual(0,actor.DamageAt(zone));
            Assert.False(actor.Incapacitated);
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
