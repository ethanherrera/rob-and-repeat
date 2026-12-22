using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    // Isolate weapon pressure from navigation, detection and the rendering frame rate.
    public sealed class CombatBenchmarks
    {
        const int Trials=500, Hz=60, Frames=Hz*30;

        [TestCase(1,5,false,false)]
        [TestCase(2,5,false,false)]
        [TestCase(2,5,true,false)]
        [TestCase(2,12,false,false)]
        [TestCase(2,12,true,false)]
        [TestCase(2,5,false,true)]
        [TestCase(2,5,true,true)]
        [TestCase(2,12,false,true)]
        [TestCase(2,12,true,true)]
        public void ExposedPlayer(int count,int metres,bool copsMoving,bool singleSlot)
        {
            var saved=Random.state;
            try
            {
                var times=new int[Trials];
                var guns=new CopPistol[count];
                for (int i=0;i<count;i++) guns[i]=new CopPistol();
                int shots=0,hits=0,early=0,survived=0;
                for (int seed=0;seed<Trials;seed++)
                {
                    Random.InitState(seed);
                    for (int i=0;i<count;i++) guns[i].Reset(i*CopPistol.PartnerDelay);
                    int health=Robbery.MaxHealth;
                    int frame=0;
                    CopPistol owner=null;
                    while (health>0 && frame<Frames)
                    {
                        frame++;
                        foreach (var gun in guns)
                        {
                            // Experimental policy only. Free the slot after the burst,
                            // while the previous shooter cools down or reloads independently.
                            bool fired=gun.Advance(1f/Hz,!singleSlot || owner==null || owner==gun);
                            if (singleSlot && gun.Tracking) owner=gun;
                            else if (owner==gun) owner=null;
                            if (!fired) continue;
                            shots++;
                            if (Random.value>=CopPistol.Accuracy(metres,copsMoving)) continue;
                            hits++;
                            health-=CopPistol.Damage;
                            if (health<=0) break;
                        }
                    }
                    times[seed]=frame;
                    if (health>0) survived++;
                    else if (frame<=2*Hz) early++;
                }
                System.Array.Sort(times);
                float Seconds(int percentile) => times[Trials*percentile/100-1]/(float)Hz;
                Debug.Log(System.FormattableString.Invariant($"COMBAT cops={count} metres={metres} moving={copsMoving} slot={singleSlot} trials={Trials} p10={Seconds(10):F2} median={Seconds(50):F2} p90={Seconds(90):F2} deadBy2s={early} aliveAt30s={survived} shots={shots} hits={hits}"));
                Assert.Greater(shots,0);
                Assert.Greater(hits,0);
            }
            finally { Random.state=saved; }
        }
    }
}
