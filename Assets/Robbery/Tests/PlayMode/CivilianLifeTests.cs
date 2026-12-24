using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class CivilianLifeTests
    {
        const float Step=.05f;
        static void Advance(Store shop,int frames)
        {
            for(int i=0;i<frames;i++)
            {
                foreach(var w in shop.Witnesses)
                    if (!w.Gone && !w.Health.Incapacitated) w.Actor.GetComponent<Animator>().Update(Step);
                Physics.SyncTransforms();
                shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,Step);
            }
        }

        static void Simulate(Store shop,int frames)
        {
            for (int i=0;i<frames;i++)
            {
                Advance(shop,1);
                shop.UpdateDrawer(shop.DrawerOpened,0,Step);
            }
        }

        static void MovePlayer(Store shop, Vector3 pos)
        {
            var player=shop.GetComponentInParent<CharacterController>();
            player.enabled=false;
            player.transform.position=pos;
            player.enabled=true;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator KnifeUsesCloseRangeForSightAndOrdersAndCanInterruptACall()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                var w=shop.Witnesses[1];
                w.Mind.Blend(Disposition.Ordinary,0,0,1);
                w.Pivot.SetPositionAndRotation(new Vector3(0,0,-1.25f),Quaternion.identity);
                MovePlayer(shop,new Vector3(0,0,-3.8f));
                shop.ObserveWeapon(WeaponType.Knife,shop.transform.position,.25f);
                Assert.Zero(w.Vision.Suspicion);
                Assert.IsTrue(shop.CanIntimidate(w,WeaponType.Pistol));
                shop.Threaten(w,0,WeaponType.Knife);
                Assert.IsFalse(w.Call.Panicked);
                MovePlayer(shop,new Vector3(0,0,-3.7f));
                Assert.IsFalse(shop.CanIntimidate(w,WeaponType.Fists));
                shop.ObserveWeapon(WeaponType.Knife,shop.transform.position,.25f);
                Assert.Greater(w.Vision.Suspicion,0);
                w.Alarm();
                Assert.IsTrue(w.Call.Calling);
                shop.Threaten(w,0,WeaponType.Knife);
                Assert.IsFalse(w.Call.Calling);
                Assert.AreEqual(Store.WitnessActivity.Surrendered,w.Activity);
                w.Call.Threaten(.1f);
                shop.Threaten(w,0,WeaponType.Knife);
                Assert.Greater(w.Call.Compliance,1);
                var clerk=shop.Witnesses[0];
                clerk.Mind.Blend(Disposition.Defiant,0,0,1);
                MovePlayer(shop,clerk.Pivot.position+Vector3.back);
                shop.Threaten(clerk,0,WeaponType.Knife);
                Assert.IsTrue(clerk.Refusing);
                shop.Threaten(clerk,0,WeaponType.Knife);
                Assert.IsTrue(shop.Directed);
            }
            finally { GameSession.Selected=saved; }
        }

        [UnityTest]
        public IEnumerator ActiveTieFreezesOnlyItsTargetAndConsumesOneOnCompletion()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                var game=shop.GetComponent<Robbery>();
                var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                typeof(Robbery).GetField("hasFocus",flags).SetValue(game,true);
                var bag=(Backpack)typeof(Robbery).GetField("bag",flags).GetValue(game);
                if (bag.ZipTieIndex<0) Assert.IsTrue(bag.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
                int Count() => bag.ZipTieIndex<0 ? 0 : bag.ItemAt(bag.ZipTieIndex).Quantity;
                int start=Count();
                var w=shop.Witnesses[1];
                w.Pivot.SetPositionAndRotation(new Vector3(0,0,-2.4f),Quaternion.identity);
                MovePlayer(shop,new Vector3(0,0,-3.7f));
                w.Surrender(0);
                w.Call.Threaten(.01f);
                var other=shop.Witnesses[2];
                other.Alarm();
                Physics.SyncTransforms();
                shop.transform.LookAt(w.Body.bounds.center);
                game.Tick(.1f,false,false);
                Assert.IsFalse(w.BeingTied);
                game.Tick(.1f,true,true);
                Assert.IsTrue(w.BeingTied);
                Advance(shop,20);
                Assert.Greater(other.Call.RingProgress,0);
                Assert.AreEqual(.01f,w.Call.Compliance);
                Assert.IsFalse(w.Actor.Recovering || w.Call.Calling);
                game.Tick(.1f,false,false);
                Assert.IsFalse(w.BeingTied);
                Assert.AreEqual(start,Count());
                Advance(shop,4);
                Assert.AreNotEqual(Store.WitnessActivity.Surrendered,w.Activity);
                w.Surrender(0);
                w.Call.Threaten(.01f);
                Physics.SyncTransforms();
                shop.transform.LookAt(w.Body.bounds.center);
                game.Tick(1.9f,true,true);
                Assert.IsTrue(w.BeingTied);
                Assert.IsFalse(w.Restrained);
                Advance(shop,38);
                game.Tick(.15f,false,true);
                Assert.IsTrue(w.Restrained);
                Assert.IsFalse(w.BeingTied);
                Assert.AreEqual(start-1,Count());
            }
            finally {GameSession.Selected=saved;}
        }

        [UnityTest]
        public IEnumerator RestrictedRoomsFollowShopLayoutAndPublicAreasStayOpen()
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
                    bool Private(float x,float z) => shop.Restricted(new Vector3(x,1.5f,z));
                    Assert.IsFalse(Private(0,0));
                    Assert.IsFalse(Private(0,-6));
                    Assert.IsFalse(Private(-5,8));
                    if (job==GameSession.Job.Corner)
                    {
                        Assert.IsTrue(Private(4,6));
                        Assert.IsFalse(Private(4,4.5f));
                        MovePlayer(shop,new Vector3(4.08f,0,5.5f));
                        var observer=shop.Witnesses[1];
                        observer.Pivot.SetPositionAndRotation(new Vector3(4.08f,0,6.8f),Quaternion.identity);
                        Physics.SyncTransforms();
                        shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.3f);
                        Assert.Greater(observer.Vision.Suspicion,0);
                        MovePlayer(shop,new Vector3(4.08f,0,4));
                        shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.5f);
                        Assert.Zero(observer.Vision.Suspicion);
                        continue;
                    }
                    float shift=job==GameSession.Job.Royale ? -1 : 0;
                    Assert.IsTrue(Private(7+shift,9));
                    Assert.IsTrue(Private(3.8f+shift,9));
                    Assert.AreEqual(shop.Royale,Private(shift,6));
                    Assert.AreEqual(shop.Royale,Private(.4f+shift,9));
                }
            }
            finally {GameSession.Selected=saved;}
        }

        [UnityTest]
        public IEnumerator SuspicionRequiresSightButBreakingGlassIsAudibleBehindTheWitness()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                var w=shop.Witnesses[1];
                MovePlayer(shop,new Vector3(0,0,-3.8f));
                w.Pivot.SetPositionAndRotation(new Vector3(0,0,-1.8f),Quaternion.identity);
                Physics.SyncTransforms();
                shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.45f,true);
                Assert.Greater(w.Vision.Suspicion,0);
                shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.6f);
                Assert.Zero(w.Vision.Suspicion);
                w.Pivot.rotation=Quaternion.Euler(0,180,0);
                Physics.SyncTransforms();
                shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.5f,true);
                Assert.Zero(w.Vision.Suspicion);
                shop.ReactToAttack(false,shop.transform.position);
                Assert.IsFalse(w.Call.Panicked,"A swing behind a witness is silent.");
                var attention=typeof(Store.Witness).GetField("attentionTime",BindingFlags.NonPublic|BindingFlags.Instance);
                float before=(float)attention.GetValue(w);
                var game=shop.GetComponent<Robbery>();
                typeof(Robbery).GetMethod("BeginPick",BindingFlags.NonPublic|BindingFlags.Instance)
                    .Invoke(game,new object[]{LockPuzzle.Roll()});
                Assert.AreEqual(before,attention.GetValue(w),"Starting a pick never turns an NPC toward its sound");
                Assert.IsFalse(w.Call.Panicked);
                shop.EmitSound(Store.SoundEvent.Glass,shop.transform.position);
                Assert.IsTrue(w.Call.Panicked);
                Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            }
            finally {GameSession.Selected=saved;}
        }

        [UnityTest]
        public IEnumerator DoorCrossingImmediatelyReportsOnceWithoutResettingHigherHeat()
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
                    MovePlayer(shop,new Vector3(7,0,-10));
                    int escaped=0;
                    foreach(var w in shop.Witnesses)
                    {
                        if (w.Mind.Staff) continue;
                        w.Pivot.position=new Vector3(0,0,-4.45f);
                        w.Surrender(0);
                        var bag=new Backpack();
                        bag.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
                        Assert.IsTrue(w.Restrain(bag));
                        w.Release();
                        float clock=shop.Dispatch.Remaining;
                        for (int frame=0;frame<70 && !w.Gone;frame++)
                        {
                            Advance(shop,1);
                            if (shop.Inside(w.Pivot.position))
                            {
                                Assert.IsFalse(w.Gone);
                                if(escaped==0) Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                            }
                            else Assert.IsTrue(w.Gone);
                        }
                        Assert.IsTrue(w.Gone);
                        Assert.IsFalse(w.Pivot.gameObject.activeSelf);
                        if (escaped++==0)
                        {
                            Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
                            Assert.AreEqual(10f,shop.Dispatch.Remaining,.001f);
                            shop.Dispatch.Report(Crime.Assault);
                        }
                        else
                        {
                            Assert.AreEqual(Crime.Assault,shop.Dispatch.Heat);
                            Assert.Less(shop.Dispatch.Remaining,clock);
                        }
                    }
                    Assert.GreaterOrEqual(escaped,2);
                }
            }
            finally { GameSession.Selected=saved; }
        }

        [UnityTest]
        public IEnumerator DefiantClerkResumesAfterOneRefusalAndOnePartialTransfer()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                MovePlayer(shop,new Vector3(7,0,-10));
                var clerk=shop.Witnesses[0];
                clerk.Mind.Blend(Disposition.Defiant,.2f,.4f,1);
                shop.Threaten(clerk,0);
                Assert.IsTrue(clerk.Refusing);
                Assert.IsFalse(shop.Directed);
                Simulate(shop,8);
                shop.Threaten(clerk,0);
                Assert.IsFalse(clerk.Refusing);
                Assert.IsTrue(shop.Directed);
                for(int i=0;i<600 && !shop.Stalling;i++) Simulate(shop,1);
                Assert.IsTrue(shop.Stalling,$"placed {shop.CounterStacks} of {shop.RegisterStacks}");
                Assert.Greater(shop.CounterStacks,0);
                Assert.Less(shop.CounterStacks,shop.RegisterStacks);
                shop.CollectCounterStack();
                int left=shop.CounterStacks;
                shop.Threaten(clerk,1);
                Assert.IsFalse(shop.Stalling);
                Assert.AreEqual(left,shop.CounterStacks);
                for(int i=0;i<600 && shop.CounterStacks+1<shop.RegisterStacks;i++) Simulate(shop,1);
                Assert.AreEqual(shop.RegisterStacks,shop.CounterStacks+1);
            }
            finally { GameSession.Selected=saved; }
        }

        [UnityTest]
        public IEnumerator DeceptiveClerkReachesForAlarmIfLeftAlone()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Market;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                MovePlayer(shop,new Vector3(7,0,-10));
                var clerk=shop.Witnesses[0];
                clerk.Mind.Blend(Disposition.Deceptive,.3f,.4f,1);
                foreach(var w in shop.Witnesses) if(w!=clerk)
                {
                    w.Surrender(0);
                    var pack=new Backpack();
                    pack.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
                    Assert.IsTrue(w.Restrain(pack));
                }
                shop.Threaten(clerk,0);
                for(int i=0;i<600 && shop.Dispatch.Heat==Crime.None;i++) Simulate(shop,1);
                Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
                Assert.IsTrue(shop.Stalling);
                var partial=shop.CounterStacks;
                Simulate(shop,200);
                Assert.IsFalse(shop.Directed);
                Assert.AreEqual(partial,shop.CounterStacks);
            }
            finally { GameSession.Selected=saved; }
        }

        [UnityTest]
        public IEnumerator WatchedWitnessStaysDownThenRecoversWhenLeftAlone()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                MovePlayer(shop,new Vector3(0,0,-3.8f));
                var w=shop.Witnesses[1];
                w.Pivot.SetPositionAndRotation(new Vector3(0,0,-1.8f),Quaternion.identity);
                w.Surrender(0);
                var anim=w.Actor.GetComponent<Animator>();
                for(int i=0;i<440;i++)
                {
                    anim.Update(Step);
                    Physics.SyncTransforms();
                    shop.transform.LookAt(w.Head.position);
                    shop.ObserveWeapon(WeaponType.Pistol,shop.transform.position,Step);
                }
                Assert.AreEqual(Store.WitnessActivity.Surrendered,w.Activity);
                MovePlayer(shop,new Vector3(7,0,-10));
                Advance(shop,480);
                Assert.AreNotEqual(Store.WitnessActivity.Surrendered,w.Activity);
            }
            finally {GameSession.Selected=saved;}
        }

        [UnityTest]
        public IEnumerator ProtectorCanFreeNearbyPeerAndThreatInterruptsHelp()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                MovePlayer(shop,new Vector3(7,0,-10));
                var peer=shop.Witnesses[1];
                var helper=shop.Witnesses[2];
                peer.Pivot.position=new Vector3(0,0,-3);
                helper.Pivot.SetPositionAndRotation(new Vector3(0,0,-1.6f),Quaternion.identity);
                helper.Mind.Blend(Disposition.Protector,0,0,1);
                peer.Surrender(0);
                var bag=new Backpack();
                bag.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
                Assert.IsTrue(peer.Restrain(bag));
                // Test secondary behavior once the immediate call is covered.
                helper.Call.Acknowledge(Crime.Robbery);
                helper.Alarm();
                helper.Mind.Sense(2,false,Vector3.zero,false,true);
                Advance(shop,1);
                Physics.SyncTransforms();
                Assert.IsTrue(helper.TryAssist(shop,Step));
                shop.Threaten(helper,0);
                Advance(shop,55);
                Assert.IsTrue(peer.Restrained);
                Assert.IsFalse(helper.TryAssist(shop,Step));
                // Resolve and fear change how long the order lasts. Measure the rescue
                // from recovery, separately from the time spent obeying the threat.
                for(int i=0;i<700 && helper.Activity==Store.WitnessActivity.Surrendered;i++)
                    Advance(shop,1);
                Assert.AreNotEqual(Store.WitnessActivity.Surrendered,helper.Activity);
                for(int i=0;i<120 && peer.Restrained;i++) Advance(shop,1);
                Assert.IsFalse(peer.Restrained,$"{helper.Mind.Type} {helper.Activity} {helper.Mind.Choice}, calling={helper.Call.Calling}");
            }
            finally {GameSession.Selected=saved;}
        }

        [UnityTest]
        public IEnumerator OpportunistReturnsSameDroppedCashWhenStopped()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                var player=shop.GetComponentInParent<CharacterController>();
                MovePlayer(shop,new Vector3(0,0,-3));
                var cash=ItemInstance.Loot(ItemDefinition.Cash,100);
                Assert.IsTrue(shop.Drop(player,cash));
                var drop=Object.FindAnyObjectByType<DroppedItem>();
                var body=drop.GetComponent<Rigidbody>();
                body.isKinematic=true;
                body.position=new Vector3(0,.09f,-2.8f);
                drop.enabled=false;
                MovePlayer(shop,new Vector3(7,0,-10));
                var w=shop.Witnesses[1];
                w.Pivot.SetPositionAndRotation(new Vector3(0,0,-2),Quaternion.identity);
                w.Mind.Blend(Disposition.Opportunist,.1f,.2f,1);
                // Test secondary behavior once the immediate call is covered.
                w.Call.Acknowledge(Crime.Robbery);
                w.Alarm();
                w.Mind.Sense(2,false,Vector3.zero,false,true);
                Advance(shop,1);
                for (int i=0;i<30 && !w.Fleeing;i++) Assert.IsTrue(w.TryAssist(shop,Step));
                Assert.IsTrue(w.Fleeing);
                Assert.IsFalse(drop.gameObject.activeSelf);
                shop.Threaten(w,0);
                Assert.IsTrue(drop.gameObject.activeSelf);
                Assert.AreSame(cash,drop.Content);
            }
            finally {GameSession.Selected=saved;}
        }

        static void Escape(Store shop,Crime crime)
        {
            shop.Dispatch.Report(crime);
            foreach(var w in shop.Witnesses) w.Call.Acknowledge(crime);
            shop.Dispatch.Advance(PoliceDispatch.ResponseSeconds);
            float duration=0;
            for(var level=shop.Dispatch.Heat;level>Crime.None;level--) duration+=PoliceDispatch.QuietSeconds(level);
            shop.Dispatch.UpdatePursuit(true,false,false,duration-.01f);
            Advance(shop,1);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat,$"{GameSession.Selected} arrest {shop.Arrest.Progress} guard {shop.GuardHostile} seen {shop.Security?.SeesPlayer}");
        }

        [UnityTest]
        public IEnumerator ShoppingAndVoluntaryShelterCanBeInterrupted()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                var clerk=shop.Witnesses[0];
                var shopper=shop.Witnesses[1];
                // This scenario exercises voluntary shelter, not a runner choosing an open door.
                var guard=shop.GetComponentInParent<CharacterController>();
                guard.enabled=false;
                guard.transform.position=new Vector3(0,0,-4.55f);
                guard.enabled=true;
                bool inspected=false;
                for (int i=0;i<600 && !inspected;i++)
                {
                    Advance(shop,1);
                    inspected=shopper.Inspecting;
                }
                Assert.IsTrue(inspected,"Customer never inspected the stocked aisle");
                // This scenario starts with an existing response so shoppers can shelter.
                shop.Dispatch.Report(Crime.Assault);
                foreach (var w in shop.Witnesses) w.Call.Acknowledge(Crime.Assault);
                shop.ReactToAttack(true,shop.transform.position);
                Assert.IsFalse(shopper.Inspecting);
                Advance(shop,115);
                Assert.AreEqual(Store.WitnessActivity.Sheltering,clerk.Activity);
                Assert.AreEqual(Store.WitnessActivity.Sheltering,shopper.Activity);
                var bag=new Backpack();
                bag.Receive(ItemInstance.Create(ItemDefinition.ZipTie));
                Assert.IsFalse(shopper.Restrain(bag));
                shop.Threaten(shopper,0);
                Assert.IsTrue(shopper.Restrain(bag));
                shop.Threaten(clerk,0);
                Assert.AreEqual(Store.WitnessActivity.Scripted,clerk.Activity);
                for(int i=0;i<240 && !shop.DrawerOpened;i++)
                {
                    Advance(shop,1);
                    shop.UpdateDrawer(false,0,Step);
                }
                Assert.IsTrue(shop.DrawerOpened,"The sheltered cashier must still accept the first order");
            }
            finally { GameSession.Selected=saved; }
        }

        [UnityTest]
        public IEnumerator AllShopsRecoverWithoutRepeatingTheSameReport()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            var random=Random.state;
            try
            {
                foreach(var job in new[]{GameSession.Job.Corner,GameSession.Job.Market,GameSession.Job.Royale})
                {
                    Random.InitState(176);
                    GameSession.Selected=job;
                    yield return SceneManager.LoadSceneAsync("Prototype");
                    yield return null;
                    var shop=Object.FindAnyObjectByType<Store>();
                    var player=shop.GetComponentInParent<CharacterController>();
                    player.enabled=false;
                    player.transform.position=new Vector3(7,0,-10);
                    player.enabled=true;
                    shop.ReactToAttack(true,player.transform.position);
                    // Break sight immediately. Royale security can respond before dispatch.
                    if (shop.Security!=null) MovePlayer(shop,new Vector3(-10,0,12));
                    Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                    // Simulate a completed assault report for this recovery scenario.
                    shop.Dispatch.Report(Crime.Assault);
                    foreach (var w in shop.Witnesses) w.Call.Acknowledge(Crime.Assault);
                    Advance(shop,125);
                    Assert.AreEqual(Crime.Assault,shop.Dispatch.Heat);
                    int sheltered=0;
                    foreach(var w in shop.Witnesses)
                        if (w.Activity==Store.WitnessActivity.Sheltering) sheltered++;
                    Assert.Greater(sheltered,0);
                    Escape(shop,Crime.Assault);
                    Advance(shop,440);
                    Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                    int gone=0;
                    foreach(var w in shop.Witnesses)
                    {
                        Assert.IsFalse(w.Call.Calling);
                        if (w.Actor==shop.Cashier || w.Actor.JewelryWorker)
                        {
                            Assert.IsFalse(w.Call.Panicked || w.Actor.IsPanicked || w.Vision.Confirmed);
                            Assert.IsFalse(w.Gone);
                        }
                        else
                        {
                            Assert.IsTrue(w.Gone,$"{job} {w.Pivot.name} {w.Activity} at {w.Pivot.position}");
                            gone++;
                        }
                    }
                    Debug.Log($"CIVILIAN {job} sheltered={sheltered} exited={gone} staff={shop.Witnesses.Length-gone}");
                    shop.ReactToAttack(true,player.transform.position);
                    Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                    Assert.IsTrue(shop.Witnesses[0].Call.Pending);
                    for (int i=0;i<440 && shop.Dispatch.Heat==Crime.None;i++) Advance(shop,1);
                    Assert.AreEqual(shop.Security==null ? Crime.Robbery : Crime.Assault,shop.Dispatch.Heat);
                }
            }
            finally { GameSession.Selected=saved; Random.state=random; }
        }

        [UnityTest]
        public IEnumerator WitnessedKillingMakesStaffLeaveAndFreshThreatStopsFlight()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                var clerk=shop.Witnesses[0];
                var fallen=shop.Witnesses[1];
                var customer=shop.Witnesses[2];
                fallen.Health.Hit(StrikeKind.Bullet,false,true);
                fallen.Body.enabled=false;
                var evidence=shop.RegisterBody(fallen);
                clerk.Recognize(shop,evidence,fallen.Head.position);
                customer.Recognize(shop,evidence,fallen.Head.position);
                shop.ReportBody(evidence,fallen.Head.position);
                Escape(shop,Crime.Killing);
                Assert.IsTrue(evidence.Incident.Resolved);
                Advance(shop,57);
                Assert.IsTrue(clerk.Fleeing);
                Assert.IsTrue(customer.Fleeing);
                Advance(shop,2);
                // This case tests an unreported threat. A surviving patrol that
                // sees it would correctly acknowledge the customer's report.
                foreach(var cop in shop.patrol)
                    cop.Pivot.rotation=Quaternion.LookRotation(cop.Pivot.position-customer.Pivot.position);
                Physics.SyncTransforms();
                shop.Threaten(customer,0);
                Assert.AreEqual(Store.WitnessActivity.Surrendered,customer.Activity);
                Assert.Greater(customer.Call.Compliance,0);
                Assert.IsTrue(customer.Call.Pending);
                Assert.AreEqual(Crime.Robbery,customer.Call.Known);
                Assert.IsFalse(customer.Call.Calling);
                Assert.AreEqual(1,customer.Actor.GetComponent<Animator>().speed);
            }
            finally { GameSession.Selected=saved; }
        }

        [UnityTest]
        public IEnumerator ClearPreservesOrdersRestraintAndHigherPendingCrime()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.Corner;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var shop=Object.FindAnyObjectByType<Store>();
                var clerk=shop.Witnesses[0];
                var tied=shop.Witnesses[1];
                var caller=shop.Witnesses[2];
                clerk.Surrender(0);
                tied.Surrender(0);
                var bag=new Backpack();
                Assert.IsTrue(bag.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
                Assert.IsTrue(tied.Restrain(bag));
                caller.Alarm(Crime.Assault);
                // The lower incident covers this restraint, not the pending assault.
                shop.ReportBody(tied.Evidence,tied.Head.position);
                Escape(shop,Crime.Robbery);
                Advance(shop,20);
                Assert.AreEqual(Store.WitnessActivity.Scripted,clerk.Activity);
                Assert.Greater(clerk.Call.Compliance,0);
                Assert.IsTrue(tied.Restrained);
                Assert.AreEqual(Crime.Assault,caller.Call.Known);
                Assert.IsTrue(caller.Call.Pending);
                // Check at the report. Responding cops may legitimately rescue
                // the restrained witness later in the new incident.
                for(int i=0;i<260 && shop.Dispatch.Heat==Crime.None;i++) Advance(shop,1);
                Assert.AreEqual(Crime.Assault,shop.Dispatch.Heat);
                Assert.IsTrue(tied.Restrained);
            }
            finally { GameSession.Selected=saved; }
        }
    }
}
