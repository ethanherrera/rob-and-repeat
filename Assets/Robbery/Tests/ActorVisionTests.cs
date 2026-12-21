using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class ActorVisionTests
    {
        [Test]
        public void SuspicionDrainsAndCanBuildAgainWithoutResettingOnBriefCover()
        {
            var vision = new ActorVision();
            Assert.IsFalse(vision.Advance(true, .75f));
            Assert.AreEqual(.5f, vision.Suspicion);
            vision.Advance(false, .2f);
            Assert.AreEqual(.3f, vision.Suspicion, .001f);
            vision.Advance(true, 0);
            Assert.AreEqual(.3f, vision.Suspicion, .001f);
            vision.Advance(false, 1);
            Assert.AreEqual(0, vision.Suspicion);
            Assert.IsFalse(vision.Confirmed);
        }

        [Test]
        public void ConfirmationFiresOnceAndOutlastsTheAlert()
        {
            var vision = new ActorVision();
            Assert.IsTrue(vision.Advance(true, 1.5f));
            Assert.AreEqual(1, vision.AlertRemaining);
            Assert.IsFalse(vision.Advance(false, .5f));
            vision.Confirm();
            Assert.AreEqual(.5f, vision.AlertRemaining);
            Assert.IsFalse(vision.Advance(true, 3));
            Assert.IsTrue(vision.Confirmed);
            Assert.AreEqual(0, vision.AlertRemaining);
            Assert.AreEqual(0, vision.Suspicion);
        }

        [Test]
        public void OnlyUnobstructedTargetsInTheForwardConeAreVisible()
        {
            var eyes = Vector3.up * 100;
            bool Visible(Vector3 offset) => ActorVision.CanSee(eyes, Vector3.forward, eyes + offset, null);
            var wall = new GameObject("Vision test cover");
            try
            {
                var box = wall.AddComponent<BoxCollider>();
                wall.transform.position = eyes + Vector3.forward * 2;
                Physics.SyncTransforms();
                Assert.IsFalse(Visible(Vector3.back));
                Assert.IsFalse(Visible(Vector3.right));
                Assert.IsFalse(Visible(Vector3.forward * 13));
                Assert.IsTrue(Visible(Vector3.forward + Vector3.right));
                Assert.IsFalse(Visible(Vector3.forward * 4));
                box.isTrigger = true;
                Assert.IsTrue(Visible(Vector3.forward * 4));
            }
            finally { Object.DestroyImmediate(wall); }
        }
    }
}
