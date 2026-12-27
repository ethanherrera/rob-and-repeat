#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed partial class AlphaPeopleTests : AlphaVisitTests
    {
        Robbery game;
        Random.State previous;
        int Train => System.Array.FindIndex(AlphaLevel.Maps,map=>map.id=="train");

        [UnitySetUp]
        public IEnumerator FromTitle()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            previous=Random.state;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            Assert.NotNull(game);
        }

        [TearDown]
        public void Leave()
        {
            if (game && game.Visiting!=null) game.LeaveAlphaLevel();
            if (Application.productName=="RobAndRepeatRegression") Random.state=previous;
        }

        void Stand(Vector3 feet)
        {
            game.PlaceVisitor(feet,0);
            Physics.SyncTransforms();
        }

        void Advance(int ticks)
        {
            for (int i=0;i<ticks;i++) game.TickAlphaPeople(.05f);
        }

        Robbery.AlphaActor Guard() => game.alphaPeople.Find(a=>a.Spec.guard);
        Robbery.AlphaActor Carrier() => game.alphaPeople.Find(a=>a.Spec.credential==ItemDefinition.StaffCard);

        [UnityTest]
        public IEnumerator EachLevelPatrolsAndAClearGuardCanDamageThePlayer()
        {
            for (int index=0;index<AlphaLevel.Maps.Length;index++)
            {
                game.EnterAlphaJob(index,1234);
                string level=game.LiveJob.id;
                Assert.AreEqual(game.LiveJob.people.Length,game.alphaPeople.Count,level);
                var guard=Guard();
                var start=guard.Pivot.position;
                var facing=guard.Facing;
                var first=guard.Spec.route[1]-start;
                Assert.Greater(Vector3.Dot(facing,first.normalized),.95f,level);
                foreach (var person in game.alphaPeople)
                {
                    Assert.True(person.Pivot.IsChildOf(game.AlphaRoot),person.Spec.name);
                    Assert.True(person.Rig.Actor.GetComponent<Animator>().isActiveAndEnabled,person.Spec.name);
                    Assert.False(person.Alert || person.Down,person.Spec.name);
                }
                Advance(58);
                Assert.Greater((guard.Pivot.position-start).magnitude,.1f,level+" patrol");
                Assert.False(game.AlphaAlerted,level+" unarmed arrival");
                game.LeaveAlphaLevel();
                Assert.IsEmpty(game.alphaPeople);
                yield return null;

                game.EnterAlphaJob(index,1234);
                guard=Guard();
                var approach=start+facing*Mathf.Min(2.4f,first.magnitude-.15f);
                Stand(approach);
                Assert.True(guard.Sees(game.transform.position),level+" guard approach "+approach);
                Assert.True(game.AlphaWitnessed(approach),level+" sight");
                int full=game.Health;
                game.AlphaReport(approach,"Theft");
                Assert.True(guard.Alert,level);
                Advance(18);
                Assert.AreEqual(full,game.Health,level+" needs a draw and aim window");
                Random.InitState(133);
                for (int i=0;i<330 && game.Health==full;i++) game.TickAlphaPeople(.05f);
                Assert.Less(game.Health,full,level+" guard never dealt damage at "+approach);
                Assert.Less(guard.Rig.Resistance.Rounds,4,level+" no rounds spent");
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        [Test]
        public void CoachWallStopsSightAndGuardReusesTheSameWeaponAfterSearching()
        {
            game.EnterAlphaJob(Train,1234);
            var guard=Guard();
            var apron=guard.Pivot.position+guard.Facing*2.4f;
            Stand(apron);
            var weapon=guard.Rig.Resistance.CarriedWeapon;
            game.AlphaDispatch(apron);
            Advance(34);
            var prop=guard.Rig.HeldProp;
            Assert.True(prop && prop.gameObject.activeSelf,"Guard must draw before losing sight");
            int rounds=guard.Rig.Resistance.Rounds;
            Stand(new Vector3(-17.16f,.04f,0));
            Assert.False(guard.Sees(game.transform.position),"Observation wall");
            Advance(135);
            Assert.False(guard.Alert);
            Assert.False(prop.gameObject.activeSelf,"Holster after searching");
            Assert.AreEqual(rounds,guard.Rig.Resistance.Rounds,"Fired through the coach");
            Assert.AreSame(weapon,guard.Rig.Resistance.CarriedWeapon);
            var fresh=guard.Pivot.position+guard.Facing*2f;
            Stand(fresh);
            game.AlphaDispatch(fresh);
            Advance(35);
            Assert.True(guard.Rig.Vision.Confirmed);
            Assert.AreSame(prop,guard.Rig.HeldProp);
            Assert.True(prop.gameObject.activeSelf,"Second incident must get a fresh draw");
        }

        [Test]
        public void RearFocusHoldsPublicStaffAndVisibleWeaponsCausePanic()
        {
            game.EnterAlphaJob(Train,1234);
            var person=Carrier();
            var origin=person.Pivot.position;
            Stand(origin-person.Facing*1.2f);
            Assert.False(person.Sees(game.transform.position));
            Assert.False(game.AlphaWitnessed(origin-person.Facing*1.2f));
            game.AlphaHold(person);
            Advance(70);
            Assert.AreEqual(origin,person.Pivot.position);
            Stand(origin+person.Facing*1.5f);
            var weapons=game.GetComponentInChildren<WeaponView>();
            weapons.Select(WeaponType.Pistol);
            for (int i=0;i<35;i++) weapons.AdvancePose(.02f);
            Assert.True(weapons.HasGunEquipped);
            Advance(4);
            Assert.Greater(person.Rig.Vision.Suspicion,0);
            Assert.False(person.Alert);
            Advance(45);
            Assert.True(person.Alert && person.Sheltering && person.Rig.Actor.IsPanicked);
            Assert.True(game.AlphaAlerted);
            Assert.AreEqual(origin,person.Pivot.position);
            Assert.True(person.Rig.CarriesCredential);
        }

        [Test]
        public void AnimatedHitsRespectCoverAndFallenCarrierKeepsSearchableInventory()
        {
            game.EnterAlphaJob(Train,1234);
            var person=Carrier();
            var pack=person.Inventory;
            var rig=person.Rig;
            Stand(person.Pivot.position-person.Facing*1.16f);
            var head=rig.Head.GetComponent<MeshRenderer>().bounds.center;
            var ray=new Ray(game.transform.position,head-game.transform.position);
            var obstruction=new GameObject("Closed panel");
            try
            {
                obstruction.transform.position=ray.GetPoint(.50f);
                obstruction.AddComponent<BoxCollider>().size=Vector3.one*.2f;
                Physics.SyncTransforms();
                Assert.IsNull(game.AlphaTarget(ray,2));
                Assert.False(game.AlphaStrike(ray,StrikeKind.Bullet));
                Assert.AreEqual(ActorHealth.Maximum,rig.Health.Remaining);
            }
            finally { Object.DestroyImmediate(obstruction); }
            Physics.SyncTransforms();
            Assert.True(game.AlphaStrike(ray,StrikeKind.Bullet));
            Assert.True(rig.Health.Dead,"Headshot");
            Assert.AreSame(pack,person.Inventory);
            Assert.True(pack.Body && person.Anchor);
            var chest=new Ray(game.transform.position,pack.Body.Center-game.transform.position);
            Assert.AreSame(person,game.AlphaTarget(chest,2));
            for (int i=pack.Grid.Count-1;i>=0;i--)
                if (pack.Grid.ItemAt(i).UnlocksLocation) pack.Grid.Discard(i);
            Advance(1);
            Assert.False(person.Anchor);
            Assert.False(rig.CarriesCredential);
        }

        [Test]
        public void NarrowGapBetweenEntranceLeavesDoesNotExposeWitnessOrPlayer()
        {
            game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,map=>map.id=="museum"),1234);
            var guard=Guard();
            var door=game.Visiting.actions[0];
            var feet=new Vector3(0,.03f,-14.8f);
            guard.Pivot.SetPositionAndRotation(new Vector3(0,.03f,-11.5f),Quaternion.identity);
            Stand(feet);
            var eye=feet+Vector3.up*1.3f;
            var ray=new Ray(eye,Vector3.forward);
            Assert.False(guard.Sees(eye),"Closed pair");
            Assert.IsNull(game.AlphaTarget(ray,5));
            door.Reset(true);
            Physics.SyncTransforms();
            Assert.True(guard.Sees(eye),"Open entrance");
            Assert.AreSame(guard,game.AlphaTarget(ray,5));
        }

        [Test]
        public void MarkersStayClearOfJobHudAtBothAspectRatios()
        {
            foreach (var size in new[]{new Vector2(720,405),new Vector2(720,540)})
            {
                float w=size.x,h=size.y;
                Assert.False(Robbery.AlphaMarkerSpace(new Vector2(150-w,220-h),w,h,false),"Compass");
                Assert.False(Robbery.AlphaMarkerSpace(new Vector2(0,130-h),w,h,false),"Security");
                Assert.False(Robbery.AlphaMarkerSpace(new Vector2(w-150,165-h),w,h,true),"Bag toast");
                Assert.False(Robbery.AlphaMarkerSpace(new Vector2(160-w,h-120),w,h,false),"Health");
                Assert.True(Robbery.AlphaMarkerSpace(new Vector2(125,-48),w,h,true),"Clear actor");
            }
        }

        [Test]
        public void StolenGuardWeaponCannotBeDrawnOrFired()
        {
            game.EnterAlphaJob(Train,1234);
            var guard=Guard();
            var grid=guard.Inventory.Grid;
            var gun=guard.Rig.Resistance.CarriedWeapon;
            for (int i=0;i<grid.Count;i++)
                if (grid.ItemAt(i)==gun) { grid.Discard(i); break; }
            var at=guard.Pivot.position+guard.Facing*2;
            Stand(at);
            int full=game.Health;
            game.AlphaDispatch(at);
            Advance(75);
            Assert.False(guard.Rig.Resistance.Armed);
            Assert.True(guard.Sheltering);
            Assert.False(guard.Rig.HeldProp);
            Assert.AreEqual(full,game.Health);
        }
    }
}
#endif
