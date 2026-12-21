using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class ProfileTests
    {
        [Test]
        public void JobProfilesLoadWithDistinctRoles()
        {
            var roles=Resources.Load<ActorProfiles>("ActorProfiles");
            Assert.IsNotNull(roles);
            Assert.Less(roles.patrol.noticeSeconds,roles.customer.noticeSeconds);
            Assert.Greater(roles.cashier.browseWait.x,roles.customer.browseWait.x);
            Assert.IsTrue(roles.patrol.canFlank);
        }

        [Test]
        public void BlockedRouteCancelsFlankImmediatelyAndDelaysRetry()
        {
            var profile=new ActorProfiles.Patrol();
            var choice=new PursuitChoice();
            Assert.IsTrue(choice.Choose(profile,true,.01f));
            Assert.IsFalse(choice.Choose(profile,false,.01f));
            Assert.IsFalse(choice.Choose(profile,true,.01f));
            Assert.IsTrue(choice.Choose(profile,true,.4f));
            choice.Reset();
            Assert.Zero(choice.Remaining);
            Assert.IsFalse(choice.Flanking);
        }

        [Test]
        public void EligibilityOverridesScoreAndCommitmentIsPerActor()
        {
            var profile=new ActorProfiles.Patrol();
            var first=new PursuitChoice();
            Assert.IsTrue(first.Choose(profile,true,.01f));
            profile.chaseScore=profile.flankScore;
            Assert.IsFalse(new PursuitChoice().Choose(profile,true,.01f));
            Assert.IsTrue(first.Choose(profile,true,.01f));
            Assert.IsFalse(first.Choose(profile,true,.4f));
            profile.canFlank=false;
            profile.flankScore=10;
            Assert.IsFalse(first.Choose(profile,true,1));
        }

        [Test]
        public void LongDetourFavorsDirectChase()
        {
            var profile=new ActorProfiles.Patrol();
            var choice=new PursuitChoice();
            Assert.IsFalse(choice.Choose(profile,true,.01f,1));
            Assert.IsTrue(choice.Choose(profile,true,.5f,.1f));
        }

        [Test]
        public void DepositPreviewMatchesExplicitTarget()
        {
            var bag=new Backpack();
            bag.AddDuffle(1000);
            bag.AddDuffle(500);
            Assert.IsTrue(bag.Withdraw(1));
            Assert.IsFalse(bag.CanDeposit(-1,1));
            Assert.IsFalse(bag.CanDeposit(2,0));
            Assert.IsFalse(bag.MoveToDuffle(2,0));
            Assert.IsTrue(bag.CanDeposit(2,1));
            Assert.IsTrue(bag.MoveToDuffle(2,1));
            Assert.AreEqual(1500,bag.Value);
        }
    }
}
