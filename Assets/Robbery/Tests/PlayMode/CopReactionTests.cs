using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class CopReactionTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        static void Call(object o,string name,params object[] args) =>
            o.GetType().GetMethod(name,Private).Invoke(o,args);

        [Test]
        public void PressureRequiresRepeatedMissesAndRecoversWithoutRetriggering()
        {
            var pressure=new CombatPressure();
            Assert.IsFalse(pressure.Add(.45f));
            pressure.Advance(.2f);
            Assert.IsTrue(pressure.Add(.45f));
            Assert.IsFalse(pressure.Add(.45f));
            pressure.Advance(.75f);
            Assert.IsTrue(pressure.Pinned);
            pressure.Advance(.3f);
            Assert.IsFalse(pressure.Pinned);
        }

        [UnityTest]
        public IEnumerator OnlyWipedPatrolsAreReplacedAcrossAllStores()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                foreach(var job in new[]{GameSession.Job.Corner,GameSession.Job.Market,GameSession.Job.Royale})
                {
                    GameSession.Selected=job;
                    yield return SceneManager.LoadSceneAsync("Prototype");
                    yield return null;
                    var shop=Object.FindAnyObjectByType<Store>();
                    void Step(int count)
                    {
                        for(int tick=0;tick<count;tick++)
                        {
                            Call(shop,"AdvancePolice",.05f);
                            Physics.SyncTransforms();
                        }
                    }
                    Call(shop,"ReportCrime",Crime.Killing);
                    Step(201);
                    foreach(int size in new[]{2,3,4})
                    {
                        var squad=shop.patrol;
                        Assert.AreEqual(size,squad.Length,job.ToString());
                        foreach(var cop in squad) Assert.IsTrue(cop.Ready,job+" wave "+size);
                        for(int i=0;i<size;i++)
                        {
                            var cop=squad[i];
                            cop.Pivot.position=new Vector3(-3+i*1.8f,0,-7);
                            Physics.SyncTransforms();
                            var origin=cop.Body.bounds.center+Vector3.up*2;
                            Assert.IsTrue(shop.Strike(new Ray(origin,Vector3.down),StrikeKind.Bullet,out _));
                            Assert.IsTrue(cop.Health.Dead);
                            Step(1);
                            Assert.AreEqual(i==size-1,shop.Dispatch.Replacement);
                            Assert.AreSame(squad,shop.patrol);
                        }
                        Assert.IsFalse(shop.ExitBlocked);
                        Assert.IsTrue(shop.Dispatch.Cooling);
                        Assert.AreEqual(size==2 ? Crime.Manhunt : Crime.Lockdown,shop.Dispatch.Heat);
                        int seconds=size==2 ? 25 : 20;
                        Step(seconds*20-2);
                        Assert.AreSame(squad,shop.patrol);
                        Step(3);
                        Assert.AreNotSame(squad,shop.patrol);
                        Assert.IsTrue(shop.Dispatch.OnScene);
                    }
                }
            }
            finally { GameSession.Selected=saved; }
        }

        [UnityTest]
        public IEnumerator FreeWitnessesDialTogetherAndOneThreatDoesNotStopTheOthers()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Market;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                Assert.GreaterOrEqual(shop.Witnesses.Length,3);
                foreach (var w in shop.Witnesses) w.Alarm();
                shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.1f);
                foreach (var w in shop.Witnesses)
                {
                    Assert.IsTrue(w.Call.Calling);
                    Assert.Greater(w.Call.RingProgress,0);
                }
                shop.Witnesses[1].Surrender(0);
                Assert.IsFalse(shop.Witnesses[1].Call.Calling);
                float first=float.PositiveInfinity;
                foreach(var w in shop.Witnesses)
                    if(w.Call.Calling) first=Mathf.Min(first,w.Call.Duration);
                float elapsed=.1f;
                while(elapsed+.1f<first-.01f)
                {
                    shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.1f);
                    elapsed+=.1f;
                }
                Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                Assert.IsTrue(shop.Witnesses[2].Call.Calling);
                shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,first-elapsed+.01f);
                Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
                foreach(var w in shop.Witnesses) Assert.IsFalse(w.Call.Calling);
            }
            finally { GameSession.Selected=saved; }
        }

        [UnityTest]
        public IEnumerator GunfireAloneNeverDispatchesOrUpgradesAnExistingResponse()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            foreach(var w in shop.Witnesses) w.Surrender(0);
            shop.ReactToAttack(false,shop.transform.position);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            shop.ReactToAttack(true,shop.transform.position);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            Assert.Zero(shop.Dispatch.Requested);
            Assert.Zero(shop.Dispatch.Remaining);
            shop.Dispatch.Report(Crime.Robbery);
            shop.Dispatch.Advance(3);
            shop.ReactToAttack(true,shop.transform.position);
            Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
            Assert.AreEqual(PoliceDispatch.ResponseSeconds-3,shop.Dispatch.Remaining);
            shop.Dispatch.Report(Crime.Killing);
            shop.ReactToAttack(true,shop.transform.position);
            Assert.AreEqual(Crime.Killing,shop.Dispatch.Heat);
        }

        [UnityTest]
        public IEnumerator IndoorGunfireAlertsTheWholeShopAndPatrolBeyondOutdoorRange()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                foreach(var job in new[]{GameSession.Job.Corner,GameSession.Job.Market,GameSession.Job.Royale})
                {
                    GameSession.Selected=job;
                    yield return SceneManager.LoadSceneAsync("Prototype");
                    yield return null;
                    var shop=Object.FindAnyObjectByType<Store>();
                    Call(shop,"ReportCrime",Crime.Assault);
                    shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
                    // Exaggerate the separation so even small layouts exercise the range limit.
                    foreach(var cop in shop.patrol)
                    {
                        typeof(Store.Officer).GetField("elapsed",Private).SetValue(cop,4f);
                        cop.Pivot.gameObject.SetActive(true);
                        cop.Pivot.position=new Vector3(40,0,-7);
                    }
                    shop.ReactToAttack(true,new Vector3(0,1,-6));
                    Assert.IsFalse(shop.Dispatch.Pursued);
                    var inside=job==GameSession.Job.Corner ? new Vector3(4,1,6) :
                        job==GameSession.Job.Royale ? new Vector3(0,1,6) : new Vector3(0,1,0);
                    Assert.IsTrue(shop.Inside(inside));
                    shop.ReactToAttack(true,inside);
                    Assert.IsTrue(shop.Dispatch.Pursued);
                    foreach(var cop in shop.patrol) Assert.IsTrue(cop.Vision.Confirmed);
                    foreach(var w in shop.Witnesses)
                    {
                        Assert.IsTrue(w.Call.Panicked);
                        Assert.AreEqual(inside,w.Mind.LastDanger);
                    }
                }
            }
            finally {GameSession.Selected=saved;}
        }

        [UnityTest]
        public IEnumerator OnlyGroundedSprintStepsGiveNearbyPatrolALead()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            var actor=shop.GetComponent<Robbery>();
            Call(shop,"ReportCrime",Crime.Robbery);
            shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            var cop=shop.patrol[0];
            typeof(Store.Officer).GetField("elapsed",Private).SetValue(cop,4f);
            cop.Pivot.gameObject.SetActive(true);
            cop.Pivot.position=new Vector3(0,0,-7);
            float Move(bool crouch,bool sprint)
            {
                player.enabled=false;
                player.transform.position=new Vector3(-1,0,-9);
                player.enabled=true;
                Physics.SyncTransforms();
                player.Move(Vector3.down*.1f);
                var motion=new PlayerMotion();
                for(int i=0;i<20;i++)
                    motion.Move(player,Vector3.right*2,false,.05f,actor,crouch,sprint);
                Assert.Greater(player.transform.position.x,.75f);
                return (float)typeof(Store).GetField("leadTime",Private).GetValue(shop);
            }
            Assert.Zero(Move(false,false));
            Assert.Zero(Move(true,false));
            Assert.Greater(Move(false,true),0);
            Assert.IsFalse(cop.Vision.Confirmed);
        }

        [UnityTest]
        public IEnumerator GunfireBehindPatrolAlertsBothBeforeDamageAndDoesNotGrantSight()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            player.enabled=false;
            player.transform.position=new Vector3(0,0,-11);
            player.enabled=true;
            Call(shop,"ReportCrime",Crime.Assault);
            shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            var cop=shop.patrol[0];
            var partner=shop.patrol[1];
            foreach(var actor in shop.patrol)
            {
                typeof(Store.Officer).GetField("elapsed",Private).SetValue(actor,4f);
                actor.Pivot.gameObject.SetActive(true);
                actor.Pivot.SetPositionAndRotation(new Vector3(actor==cop ? 0 : 2,0,-7),Quaternion.identity);
            }
            Physics.SyncTransforms();
            float LeadTime() => (float)typeof(Store).GetField("leadTime",Private).GetValue(shop);
            shop.ReactToAttack(false,new Vector3(0,1,-8));
            Assert.Zero(LeadTime(),"An unseen melee swing must not redirect even a nearby cop.");
            shop.EmitSound(Store.SoundEvent.Sprint,new Vector3(0,0,-10.1f));
            Assert.Zero(LeadTime());
            shop.EmitSound(Store.SoundEvent.Sprint,new Vector3(0,0,-9.9f));
            Assert.Greater(LeadTime(),0);
            Assert.IsFalse(shop.Dispatch.Pursued || partner.Vision.Confirmed);
            int alerts=0;
            partner.Vision.Alerted+=()=>alerts++;
            var origin=player.bounds.center;
            Assert.IsTrue(shop.Strike(new Ray(origin,cop.Pivot.position+Vector3.up-origin),StrikeKind.Bullet,out _));
            Assert.IsTrue(shop.Dispatch.Pursued && cop.Vision.Confirmed && partner.Vision.Confirmed);
            Assert.AreEqual(Crime.Killing,shop.Dispatch.Heat);
            Assert.Zero(LeadTime());
            // A lethal follow-up must leave the surviving partner pursuing the source.
            Assert.IsTrue(shop.Strike(new Ray(origin,cop.Head.position+Vector3.up*.04f-origin),StrikeKind.Bullet,out _));
            Assert.IsTrue(cop.Health.Dead);
            player.Move(Vector3.right);
            Physics.SyncTransforms();
            Call(shop,"AdvancePolice",.02f);
            Assert.IsFalse(partner.SeesPlayer || partner.FacingTarget);
            Assert.AreEqual(Store.Duty.Chase,partner.Assignment);
            Assert.Less(Vector3.Distance(new Vector3(origin.x,0,origin.z),partner.Destination),.01f);
            Assert.IsFalse(shop.Dispatch.UpdatePursuit(true,false,false,2.9f));
            shop.ReactToAttack(true,shop.transform.position);
            Assert.AreEqual(1,alerts);
            Assert.IsFalse(shop.Dispatch.UpdatePursuit(true,false,false,25.99f));
            Assert.IsTrue(shop.Dispatch.UpdatePursuit(true,false,false,.02f));
        }

        [UnityTest]
        public IEnumerator StreetSearchUsesObservedMotionAndInjuryCreatesDistance()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            var player=shop.GetComponentInParent<CharacterController>();
            player.enabled=false;
            player.transform.position=new Vector3(-1.35f,0,-10.8f);
            player.enabled=true;
            Call(shop,"ReportCrime",Crime.Killing);
            shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            var cop=shop.patrol[0];
            var partner=shop.patrol[1];
            foreach (var actor in shop.patrol)
            {
                typeof(Store.Officer).GetField("elapsed",Private).SetValue(actor,4f);
                actor.Pivot.gameObject.SetActive(true);
                actor.Vision.Confirm(0);
                actor.Pivot.SetPositionAndRotation(new Vector3(actor==cop ? -1.35f : 1.5f,0,-7),Quaternion.Euler(0,180,0));
            }
            void Step()
            {
                Physics.SyncTransforms();
                Call(shop,"AdvancePolice",.02f);
            }
            for (int i=0;i<8;i++) { player.Move(Vector3.right*.08f); Step(); }
            var seen=player.transform.position;
            seen.y=0;
            cop.Pivot.rotation=partner.Pivot.rotation=Quaternion.identity;
            player.Move(Vector3.left*.8f);
            Step();
            Assert.IsFalse(cop.SeesPlayer || partner.SeesPlayer);
            Assert.Less(Vector3.Distance(seen,cop.Destination),.05f);
            Assert.Greater(partner.Destination.x,seen.x+.5f);
            cop.Pivot.rotation=Quaternion.Euler(0,180,0);
            cop.Health.Hit(StrikeKind.Bullet,false,false);
            cop.Health.Hit(StrikeKind.Bullet,false,false);
            Assert.IsTrue(cop.Wounded);
            float before=Vector3.Distance(cop.Pivot.position,player.transform.position);
            for (int i=0;i<10;i++) Step();
            Assert.Greater(Vector3.Distance(cop.Pivot.position,player.transform.position),before);
        }

        [UnityTest]
        public IEnumerator CornerCheckoutAllowsSuppressionRecoveryAndPeek()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            var random=Random.state;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                var player=shop.GetComponentInParent<CharacterController>();
                player.enabled=false;
                player.transform.position=new Vector3(3.28f,.07f,-2);
                player.enabled=true;
                Call(shop,"ReportCrime",Crime.Killing);
                shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
                var cop=shop.patrol[0];
                var partner=shop.patrol[1];
                foreach (var actor in shop.patrol)
                {
                    typeof(Store.Officer).GetField("elapsed",Private).SetValue(actor,4f);
                    actor.Pivot.gameObject.SetActive(true);
                }
                cop.Pivot.SetPositionAndRotation(new Vector3(3.28f,0,1.23f),Quaternion.Euler(0,180,0));
                partner.Pivot.SetPositionAndRotation(new Vector3(-5.8f,0,-7),Quaternion.identity);
                void Step()
                {
                    Physics.SyncTransforms();
                    Call(shop,"AdvancePolice",.02f);
                }
                Physics.SyncTransforms();
                var ray=new Ray(new Vector3(3.88f,1.5f,-2),Vector3.forward);
                Call(shop,"IncomingShot",ray,1f,null,false);
                Assert.AreEqual(0,cop.pressure.Level,"A stopped shot cannot suppress behind a wall.");
                Call(shop,"IncomingShot",ray,3.5f,null,true);
                Assert.IsFalse(cop.pressure.Pinned);
                Call(shop,"IncomingShot",ray,3.5f,null,true);
                Assert.IsTrue(cop.pressure.Pinned);
                Assert.IsFalse(cop.Vision.Confirmed);
                Assert.AreEqual(new Vector3(3.88f,0,1.5f),
                    (Vector3)typeof(Store).GetField("lead",Private).GetValue(shop));
                Assert.IsFalse((bool)typeof(Store).GetField("playerLead",Private).GetValue(shop));
                cop.Vision.Confirm(0);
                bool down=false,up=false;
                for (int i=0;i<265;i++)
                {
                    Step();
                    if (cop.duck>.95f)
                    {
                        down=true;
                        Assert.Less(cop.Body.size.y,1.09f);
                        Assert.Less(cop.Eyes.y,1.09f);
                        Assert.AreEqual(15,cop.Gun.Rounds);
                    }
                    if (down && cop.duck==0 && cop.SeesPlayer) up=true;
                    Assert.IsFalse(cop.Gun.Tracking && partner.Gun.Tracking);
                    if (up && cop.Gun.Rounds<15) break;
                }
                Assert.IsTrue(down,"Never used checkout cover");
                Assert.IsTrue(up,"Did not reacquire on the peek");
                Assert.Less(cop.Gun.Rounds,15);
                partner.Pivot.position=cop.Pivot.position+cop.Pivot.forward*.95f;
                partner.Health.Hit(StrikeKind.Bullet,false,true);
                partner.Body.enabled=false;
                Physics.SyncTransforms();
                Call(shop,"ObservePartner",cop,partner);
                Assert.IsTrue(cop.partnerLost);
                Assert.IsTrue(cop.pressure.Pinned);
                cop.pressure.Advance(2);
                Call(shop,"ObservePartner",cop,partner);
                Assert.IsFalse(cop.pressure.Pinned);
                cop.EndPursuit();
                Assert.IsFalse(cop.partnerLost);
                Assert.AreEqual(1.86f,cop.Body.size.y);
            }
            finally { GameSession.Selected=saved; Random.state=random; }
        }
    }
}
