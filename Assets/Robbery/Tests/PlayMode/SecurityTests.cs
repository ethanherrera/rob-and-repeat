using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public class SecurityTests
    {
        GameSession.Job previous;
        Random.State previousRandom;
        Store shop;
        CharacterController player;
        [UnitySetUp]
        public IEnumerator Load()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            previous=GameSession.Selected;
            GameSession.Selected=GameSession.Job.Royale;
            // Browsing delays are also rolled during Step, after the scene loads.
            previousRandom=Random.state;
            Random.InitState(176);
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            shop=Object.FindAnyObjectByType<Store>();
            player=shop.GetComponentInParent<CharacterController>();
            Physics.SyncTransforms();
        }
        [TearDown] public void Restore()
        {
            if (Application.productName!="RobAndRepeatRegression") return;
            Random.state=previousRandom;
            GameSession.Selected=previous;
        }
        void Step(WeaponType weapon=WeaponType.Fists)
        {
            const float dt=.05f;
            Physics.SyncTransforms();
            shop.UpdateOffice(new Ray(Vector3.up*20,Vector3.up),false,dt,player);
            shop.ObserveWeapon(weapon,shop.transform.position,dt);
        }
        [Test]
        public void EveryCarrierStaysOnThePublicFloorUntilTheLastCredentialLeaves()
        {
            int credentials=0;
            foreach(var w in shop.Witnesses)
            {
                for(int i=0;i<w.Inventory.Grid.Count;i++)if(w.Inventory.Grid.ItemAt(i).UnlocksLocation)credentials++;
                if(!w.CarriesCredential)continue;
                Assert.True(w.AllowedInRoom(shop,w.Pivot.position));
                Assert.False(w.AllowedInRoom(shop,new Vector3(6,0,8.65f)));
                Assert.False(w.AllowedInRoom(shop,new Vector3(0,0,-6)));
            }
            Assert.AreEqual(2,credentials);
            for(int i=0;i<1000;i++)
            {
                Step();
                foreach(var w in shop.Witnesses)
                    if(w.CarriesCredential)Assert.True(!w.Gone && w.AllowedInRoom(shop,w.Pivot.position));
            }
            var holder=System.Array.Find(shop.Witnesses,w=>w.CarriesCredential);
            var grid=holder.Inventory.Grid;
            if(grid.UnitsOf(ItemDefinition.StaffKey)==0)holder.Inventory.Give(ItemDefinition.StaffKey);
            if(grid.UnitsOf(ItemDefinition.StaffCard)==0)holder.Inventory.Give(ItemDefinition.StaffCard);
            var destination=new Backpack();
            foreach(var id in new[]{ItemDefinition.StaffKey,ItemDefinition.StaffCard})
            {
                for(int i=grid.Count-1;i>=0;i--)
                    if(grid.ItemAt(i).definitionId==id)Assert.True(grid.QuickTransfer(i,destination));
                Assert.AreEqual(id==ItemDefinition.StaffKey,holder.CarriesCredential);
            }
            Assert.True(holder.AllowedInRoom(shop,new Vector3(6,0,8.65f)));
        }

        [Test]
        public void BackroomRoundsReturnToSalesAndConversationsAlternate()
        {
            // Free both staff to exercise their complete patrol after the keys are taken.
            foreach(var w in shop.Witnesses)
                for(int i=w.Inventory.Grid.Count-1;i>=0;i--)
                    if(w.Inventory.Grid.ItemAt(i).UnlocksLocation)w.Inventory.Grid.Discard(i);
            var guard=shop.Security;
            bool office=false,returned=false,service=false,shoppers=false,reply=false;
            int staff=0,back=0;
            Store.Witness first=null;
            for(int i=0;i<1600;i++)
            {
                Step();
                var pos=guard.Pivot.position;
                if (pos.z>8 && pos.x>4.3f) office=true;
                if (office && pos.z<4) returned=true;
                for(int j=0;j<shop.Witnesses.Length;j++)
                {
                    var w=shop.Witnesses[j];
                    if (!w.Mind.Staff) Assert.IsFalse(shop.Restricted(w.Pivot.position));
                    else if (w.Pivot.position.z>5.65f) staff|=1<<j;
                    else if (w.Pivot.position.z<4.6f) back|=staff & (1<<j);
                }
                var speaker=shop.Speaker;
                if (speaker!=null)
                {
                    if (speaker.Mind.Staff || shop.Listener.Mind.Staff) service=true;
                    else shoppers=true;
                    if (first==null) first=speaker;
                    else if (first==shop.Listener) reply=true;
                }
                if (returned && back==3 && service && shoppers && reply) break;
            }
            Assert.IsTrue(office && returned,"Guard must visit the office and return");
            Assert.AreEqual(3,back,$"Visits {staff}, positions {shop.Witnesses[0].Pivot.position} and {shop.Witnesses[1].Pivot.position}");
            Assert.IsTrue(service && shoppers && reply,"Both pair types take turns");
            Assert.IsFalse(shop.Puzzle(Store.OfficeTarget.PickDoor).Solved);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
        }
        [UnityTest]
        public IEnumerator AllStoresHaveBothConversationsAndDangerInterrupts()
        {
            foreach(var job in new[]{GameSession.Job.Corner,GameSession.Job.Market,GameSession.Job.Royale})
            {
                GameSession.Selected=job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                shop=Object.FindAnyObjectByType<Store>();
                player=shop.GetComponentInParent<CharacterController>();
                Assert.AreEqual(job==GameSession.Job.Royale,shop.Security!=null);
                bool service=false,shoppers=false;
                for(int i=0;i<1300;i++)
                {
                    if (i%2==0) foreach(var w in shop.Witnesses) w.Actor.GetComponent<Animator>().Update(.1f);
                    Step();
                    if (shop.Speaker==null) continue;
                    if (shop.Speaker.Mind.Staff || shop.Listener.Mind.Staff) service=true;
                    else shoppers=true;
                    if (service && shoppers) break;
                }
                Assert.IsTrue(service && shoppers,$"{job} service {service}, customers {shoppers}");
                shop.ReactToAttack(true,shop.transform.position);
                Step();
                Assert.IsNull(shop.Speaker);
            }
        }

        [Test]
        public void GuardWarnsBeforeEscalationAndInvestigatesNearbyNoise()
        {
            var g=shop.Security;
            player.enabled=false;
            player.transform.position=new Vector3(3,0,6.15f);
            player.enabled=true;
            g.Pivot.SetPositionAndRotation(new Vector3(1,0,6.15f),Quaternion.LookRotation(Vector3.right));
            Step();
            Assert.IsTrue(shop.Warning);
            Assert.IsFalse(shop.GuardHostile);
            player.enabled=false;
            player.transform.position=new Vector3(0,0,-9);
            player.enabled=true;
            for(int i=0;i<25;i++) Step();
            Assert.IsFalse(shop.Warning);
            Assert.IsFalse(shop.GuardHostile);
            shop.EmitSound(Store.SoundEvent.Sprint,g.Pivot.position+Vector3.right*2);
            Step();
            Assert.AreEqual(Store.Duty.Investigate,g.Assignment);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
        }

        [TestCase(6.1f,7.2f)]
        [TestCase(6.07f,5.2f)]
        [TestCase(-1.82f,5.2f)]
        [TestCase(-.82f,5.2f)]
        public void ExitRequiresNoKeyAndDoesNotSolveLock(float x,float z)
        {
            var inside=new Ray(new Vector3(x,1,z+.6f),Vector3.back);
            var outside=new Ray(new Vector3(x,1,z-.6f),Vector3.forward);
            Assert.AreEqual(Store.OfficeTarget.PickDoor,shop.UpdateOffice(outside,false,0,player));
            var puzzle=shop.Puzzle(Store.OfficeTarget.PickDoor);
            Assert.AreEqual(Store.OfficeTarget.OpenDoor,shop.UpdateOffice(inside,false,0,player));
            Assert.AreEqual(Store.OfficeTarget.CloseDoor,shop.UpdateOffice(inside,true,0,player));
            Assert.False(puzzle.Solved);
            Assert.AreEqual(Store.OfficeTarget.OpenDoor,shop.UpdateOffice(inside,true,0,player));
            Assert.AreEqual(Store.OfficeTarget.PickDoor,shop.UpdateOffice(outside,false,0,player));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GuardRespondsBeforeRadioReportAndCanBeInterrupted(bool interrupt)
        {
            foreach (var witness in shop.Witnesses) witness.Health.Hit(StrikeKind.Bash,true,false);
            shop.Security.Pivot.position=new Vector3(0,0,2);
            shop.ThreatenSecurity();
            Assert.True(shop.GuardHostile && shop.GuardCalling);
            for (int i=0;i<40;i++) Step();
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            Assert.Greater(shop.GuardCall.RingProgress,.5f);
            if (interrupt) shop.Security.Health.Hit(StrikeKind.Bash,true,false);
            for (int i=0;i<26;i++) Step();
            Assert.False(shop.GuardCalling);
            Assert.AreEqual(interrupt ? Crime.None : Crime.Robbery,shop.Dispatch.Heat);
        }

        [Test]
        public void GuardStopsInsideAndCannotTaseOrArrestOnStreet()
        {
            player.enabled=false;
            player.transform.position=new Vector3(0,0,-6);
            player.enabled=true;
            var guard=shop.Security;
            guard.Pivot.SetPositionAndRotation(new Vector3(0,0,-4),Quaternion.Euler(0,180,0));
            shop.ThreatenSecurity();
            for (int i=0;i<145;i++)
            {
                Step();
                Assert.True(shop.Inside(guard.Pivot.position));
                Assert.AreNotEqual(Store.SecuritySlot,shop.Taser.Owner);
                Assert.Zero(shop.Arrest.Progress);
            }
            Assert.False(shop.GuardHostile);
        }

        [Test]
        public void GuardUsesSharedTaserAndIsNotACopLoss()
        {
            var g=shop.Security;
            g.Pivot.SetPositionAndRotation(new Vector3(1,0,6.15f),Quaternion.LookRotation(Vector3.right));
            player.enabled=false;
            player.transform.position=new Vector3(4,0,6.15f);
            player.enabled=true;
            Physics.SyncTransforms();
            bool charged=false;
            for(int i=0;i<45;i++)
            {
                g.Pivot.position=new Vector3(1,0,6.15f);
                Step(WeaponType.Pistol);
                charged|=shop.Taser.Owner==Store.SecuritySlot;
            }
            Assert.IsTrue(charged,$"hostile={shop.GuardHostile} sight={g.SeesPlayer} player={shop.transform.position}");
            Assert.IsTrue(shop.GuardHostile);
            Physics.SyncTransforms();
            Assert.IsTrue(shop.Strike(new Ray(g.Body.bounds.center+Vector3.up*2,Vector3.down),StrikeKind.Bullet,out _));
            Assert.IsTrue(g.Health.Dead);
            Assert.AreNotEqual(Store.SecuritySlot,shop.Taser.Owner);
            Assert.False(shop.GuardCalling);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            shop.Dispatch.Report(Crime.Robbery);
            shop.Dispatch.OfficerDown();
            Assert.AreEqual(Crime.Killing,shop.Dispatch.Heat);
        }

        [Test]
        public void ThreatFailsAndGuardCanArrestBeforeCopsArrive()
        {
            player.enabled=false;
            player.transform.position=new Vector3(0,0,-3);
            player.enabled=true;
            var guard=shop.Security;
            guard.Pivot.SetPositionAndRotation(player.transform.position+Vector3.forward*1.1f,Quaternion.Euler(0,180,0));
            Physics.SyncTransforms();
            shop.AimAtActor(new Ray(guard.Body.bounds.center-Vector3.forward*.8f,Vector3.forward),out bool aimed);
            Assert.IsTrue(aimed);
            shop.ComplimentSecurity();
            Step();
            Assert.IsFalse(shop.GuardHostile);
            shop.ThreatenSecurity();
            Assert.IsTrue(shop.GuardHostile);
            for(int i=0;i<12;i++) Step();
            Assert.Greater(shop.Arrest.Progress,0);
            guard.Health.Hit(StrikeKind.Swing,false,false);
            Assert.Zero(shop.Arrest.Progress);
            for(int i=0;i<42;i++) Step();
            Assert.IsTrue(shop.Arrest.Busted);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            Assert.IsFalse(shop.Dispatch.OnScene);
        }
    }
}
