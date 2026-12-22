using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class SwarmBenchmarks
    {
        [Test]
        public void TrackingMatchesAcrossFrameRates()
        {
            foreach (int hz in new[]{30,60,120})
            {
                var aim=new CopAim();
                for (int i=0;i<=hz;i++)
                    aim.Observe(Vector3.right*(i*5.6f/hz),true,1f/hz);
                Assert.AreEqual(5.6f*(1-CopAim.Lag),aim.Point.x,.0001f);
            }
        }

        [Test]
        public void CapsuleRejectsMissesAndTracksLivePosition()
        {
            var ray=new Ray(Vector3.zero,Vector3.forward);
            Assert.AreEqual(4.72f,CopAim.Entry(ray,Vector3.forward*5,.28f,1.8f),.001f);
            Assert.IsTrue(float.IsInfinity(CopAim.Entry(ray,new Vector3(.31f,0,5),.28f,1.8f)));
            Assert.IsTrue(float.IsInfinity(CopAim.Entry(ray,new Vector3(0,1,5),.28f,1.8f)));
            Assert.Less(CopAim.Entry(ray,new Vector3(0,.8f,5),.28f,1.8f),5);
            var aim=new CopAim();
            aim.Observe(Vector3.zero,true,.02f);
            aim.Observe(Vector3.right,true,.02f);
            Assert.That(aim.Point.x,Is.InRange(.01f,.99f));
            aim.Observe(Vector3.right,false,.02f);
            aim.Observe(Vector3.left,true,.02f);
            Assert.AreEqual(Vector3.left,aim.Point);
        }

        [Test]
        public void PermissionRotatesAndRecoversAfterDamageAndCover()
        {
            var saved=Random.state;
            try
            {
                var team=new CopFireControl();
                var guns=new CopPistol[16];
                var clear=new bool[16];
                var shots=new int[16];
                for (int i=0;i<16;i++) { guns[i]=new(); clear[i]=true; }
                team.Step(guns,clear,.02f);
                guns[0].Interrupt();
                team.Step(guns,clear,.02f);
                Assert.IsTrue(guns[1].Tracking);
                clear[1]=false;
                team.Step(guns,clear,.16f);
                team.Step(guns,clear,.02f);
                Assert.IsTrue(guns[2].Tracking);
                for (int tick=0;tick<3500;tick++)
                {
                    int index=team.Step(guns,clear,.02f);
                    if (index>=0) shots[index]++;
                    int tracking=0;
                    foreach (var gun in guns) if (gun.Tracking) tracking++;
                    Assert.LessOrEqual(tracking,1);
                }
                for (int i=0;i<16;i++) Assert.AreEqual(clear[i],shots[i]>0);
            }
            finally { Random.state=saved; }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        [TestCase(8)]
        [TestCase(16)]
        public void Measure(int size)
        {
            var saved=Random.state;
            try
            {
                foreach (var policy in new[]{"legacy","slot","normal"})
                foreach (var route in new[]{"still","movingCops","strafe","sprint","cover","far"})
                    Run(size,policy,route,60);
                if (size==2)
                {
                    foreach (var variant in new[]{"short","medium","fast","slow"})
                        foreach (var route in new[]{"still","sprint"}) Run(size,variant,route,60);
                    foreach (int hz in new[]{30,120}) Run(size,"normal","sprint",hz);
                }
            }
            finally { Random.state=saved; }
        }

        static void Run(int size,string policy,string route,int hz)
        {
            var guns=new CopPistol[size];
            var clear=new bool[size];
            for (int i=0;i<size;i++) guns[i]=new();
            var team=new CopFireControl();
            float dt=1f/hz;
            float lag=policy=="slot" ? 0 : policy=="fast" ? .045f : policy=="slow" ? .13f : CopAim.Lag;
            float gap=policy=="short" ? 0 : policy=="medium" ? .32f : CopFireControl.Handoff;
            bool legacy=policy=="legacy", moving=route=="movingCops";
            float speed=route=="sprint" ? PlayerMotion.SprintSpeed : route=="strafe" ? PlayerMotion.WalkSpeed : 0;
            var origin=Vector3.up*1.46f;
            var rows=new System.Text.StringBuilder();
            for (int seed=0;seed<500;seed++)
            {
                Random.InitState(seed);
                team.Reset();
                foreach (var gun in guns) gun.Reset(0);
                if (legacy) for (int i=0;i<size;i++) guns[i].Reset(i%2*CopPistol.PartnerDelay);
                var aim=new CopAim();
                int hp=Robbery.MaxHealth,frame=0,shots=0,hits=0;
                while (hp>0 && frame<30*hz)
                {
                    frame++;
                    bool visible=route!="cover" || frame%(4*hz)<2*hz;
                    float x=speed==0 ? 0 : Mathf.PingPong(2+speed*frame*dt,4)-2;
                    var center=new Vector3(x,.91f,route=="far" ? 12 : 5);
                    var target=center+Vector3.up*.27f;
                    aim.Observe(target,visible,dt,lag);
                    if (legacy)
                    {
                        foreach (var gun in guns)
                        {
                            if (!gun.Advance(dt,visible)) continue;
                            shots++;
                            if (Random.value>=CopPistol.Accuracy(Vector3.Distance(origin,target),moving)) continue;
                            hits++;
                            hp-=CopPistol.Damage;
                            if (hp<=0) break;
                        }
                        continue;
                    }
                    System.Array.Fill(clear,visible);
                    int shooter=team.Step(guns,clear,dt,gap);
                    if (shooter<0) continue;
                    Assert.IsTrue(visible);
                    shots++;
                    var ray=new Ray(origin,aim.Shot(origin,moving)-origin);
                    if (float.IsInfinity(CopAim.Entry(ray,center,.28f,1.8f))) continue;
                    hits++;
                    hp-=CopPistol.Damage;
                }
                rows.Append(seed).Append(',').Append(frame).Append(',').Append(shots).Append(',').Append(hits).Append(',').Append(hp>0?1:0).AppendLine();
                if (seed%100==99)
                {
                    Debug.Log($"SWARM {size},{policy},{route},{hz}\n{rows}ENDSWARM");
                    rows.Clear();
                }
            }
        }
    }
}
