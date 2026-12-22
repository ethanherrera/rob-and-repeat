using NUnit.Framework;

namespace RobAndRepeat.Tests
{
    public class CivilianMindTests
    {
        [Test]
        public void PanicStartsTheVisibleRingImmediately()
        {
            var call=new WitnessCall(1,1);
            call.Alarm();
            Assert.IsTrue(call.Calling);
            Assert.IsFalse(call.Tick(call.Duration/2,false));
            Assert.AreEqual(.5f,call.RingProgress,.001f);
            Assert.IsTrue(call.Tick(call.Duration/2,false));
            call.Threaten(10);
            call.Tick(9,false);
            Assert.IsFalse(call.Calling);
            Assert.AreEqual(1,call.Compliance);
        }

        [Test]
        public void AllRolesReactToTheirOwnTraits()
        {
            foreach(CivilianRole role in System.Enum.GetValues(typeof(CivilianRole)))
            {
                var shy=new CivilianMind(role,.1f,.5f);
                var caller=new CivilianMind(role,.6f,.5f);
                var frozen=new CivilianMind(role,.8f,.5f);
                var calm=new CivilianMind(role,.95f,.5f);
                Assert.AreEqual(Intent.Hide,shy.Decide(1,true,true,false,1));
                Assert.AreEqual(Intent.Report,caller.Decide(1,true,true,false,1));
                Assert.AreEqual(Intent.Freeze,frozen.Decide(1,true,true,false,1));
                Assert.AreNotEqual(Intent.Freeze,frozen.Decide(4,true,true,false,1));
                Assert.AreEqual(Intent.Report,calm.Decide(1,true,true,false,1));
                Assert.AreEqual(Intent.Hide,calm.Decide(3,true,true,true,1));
            }
        }

        [Test]
        public void HiddenMovementCannotUpdateMemoryOrGaze()
        {
            var m=new CivilianMind(CivilianRole.Shopper,.8f,.3f);
            m.Hear(UnityEngine.Vector3.right);
            Assert.IsTrue(m.Remembers);
            m.Sense(.1f,true,UnityEngine.Vector3.left,true,true);
            Assert.IsTrue(m.Watched);
            m.Sense(.5f,false,UnityEngine.Vector3.forward,true,true);
            Assert.AreEqual(UnityEngine.Vector3.left,m.LastDanger);
            Assert.IsFalse(m.Watched);
            m.Sense(10,false,UnityEngine.Vector3.zero,false,false);
            Assert.IsFalse(m.Remembers);
            Assert.AreEqual(0,m.Fear);
        }

        [Test]
        public void PresetsAndBlockedRoute()
        {
            var counts=new int[5];
            for(int i=0;i<100;i++) counts[(int)new CivilianMind(CivilianRole.Shopper,(i+.5f)/100,.5f).Type]++;
            CollectionAssert.AreEqual(new[]{30,25,20,15,10},counts);
            var runner=new CivilianMind(CivilianRole.Shopper,.4f,.5f);
            Assert.AreEqual(Intent.Escape,runner.Decide(1,true,true,false,1));
            Assert.AreEqual(Intent.Hide,runner.Decide(1.1f,true,false,true,1));
            Assert.AreEqual(Intent.Hide,runner.Decide(1.2f,true,true,false,1));
            Assert.AreEqual(Intent.Escape,runner.Decide(3,true,true,false,1));
            foreach(var role in new[]{CivilianRole.Cashier,CivilianRole.Associate})
            {
                var worker=new CivilianMind(role,.4f,.5f);
                Assert.AreEqual(role==CivilianRole.Cashier,worker.CanServe);
                Assert.AreNotEqual(Intent.Escape,worker.Decide(1,true,true,false,1));
            }
        }
    }
}
