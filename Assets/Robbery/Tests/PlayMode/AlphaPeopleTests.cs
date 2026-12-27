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

        static float ShoeLead(Robbery.AlphaActor person)
        {
            var limbs=person.Rig.Limbs;
            return Vector3.Dot(limbs[2].position-limbs[8].position,person.Facing);
        }

        static void CheckArms(Robbery.AlphaActor person)
        {
            var limbs=person.Rig.Limbs;
            var left=limbs[5].position-limbs[3].position;
            var right=limbs[11].position-limbs[9].position;
            string name=person.Spec.name;
            Assert.Less(Mathf.Max(left.y,right.y),-.39f,name+" raised wrist");
            Assert.Greater(Mathf.Min(limbs[5].forward.y,limbs[11].forward.y),.83f,name+" fingers");
            float lead=ShoeLead(person);
            float swing=Vector3.Dot(right-left,person.Facing);
            if (Mathf.Abs(lead)>.22f)
                Assert.Greater(Mathf.Sign(lead)*swing,.07f,name+" arm should follow the opposite shoe");
            if (Mathf.Abs(lead)<.03f) Assert.Less(Mathf.Abs(swing),.04f,name+" stopped");
        }

        void SideView(Robbery.AlphaActor guard,string level)
        {
            // Same evaluated stride, camera and lighting on either side of
            // the arm correction. Run the existing calm face pass for both.
            foreach (var person in game.alphaPeople) person.Rig.Actor.SendMessage("LateUpdate");
            var camera=game.GetComponent<Camera>();
            var feet=guard.Pivot.position;
            var side=level=="hotel" ? Vector3.right : Vector3.back;
            var position=feet+side*2.18f;
            var aim=Quaternion.LookRotation(feet+.96f*Vector3.up-position-1.62f*Vector3.up).eulerAngles;
            game.PlaceVisitor(position,aim.y,aim.x);
            Physics.SyncTransforms();
            AlphaLevelTests.Capture(camera,"walk-"+level+"-before",warm:true);
            foreach (var person in game.alphaPeople) person.PosePatrol();
            AlphaLevelTests.Capture(camera,"walk-"+level+"-after",warm:true);
        }

        [UnityTest]
        public IEnumerator CalmPatrolArmsFollowShoesOnEveryMap()
        {
            const float dt=1f/30;
            for (int map=0;map<AlphaLevel.Maps.Length;map++)
            {
                game.EnterAlphaJob(map,1234);
                var level=game.LiveJob.id;
                var guard=Guard();
                var animators=game.alphaPeople.ConvertAll(p=>p.Rig.Actor.GetComponent<Animator>());
                foreach (var animator in animators) animator.Update(0);
                foreach (var person in game.alphaPeople) person.Pause=0;
                game.TickAlphaPeople(dt);
                bool left=false,right=false;
                bool proof=level=="hotel" || level=="train";
                for (int frame=0;frame<29;frame++)
                {
                    foreach (var animator in animators) animator.Update(dt);
                    float lead=ShoeLead(guard);
                    left|=lead>.34f;
                    right|=lead<-.34f;
                    if (proof && frame>=6 && Mathf.Abs(lead)>.43f)
                    {
                        SideView(guard,level);
                        proof=false;
                    }
                    game.TickAlphaPeople(dt);
                    foreach (var person in game.alphaPeople) CheckArms(person);
                }
                Assert.True(left && right && !proof,level+" needs both sides of a walk cycle");
                game.AlphaHold(guard);
                for (int frame=0;frame<9;frame++)
                {
                    foreach (var animator in animators) animator.Update(dt);
                    game.TickAlphaPeople(dt);
                    CheckArms(guard);
                }
                Assert.Less(Mathf.Abs(ShoeLead(guard)),.06f,level+" idle");
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        static bool Fits(Vector3 p)
        {
            const int mask=Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction solid=QueryTriggerInteraction.Ignore;
            return Physics.Raycast(p+Vector3.up*.15f,Vector3.down,.24f,mask,solid) &&
                !Physics.CheckCapsule(p+Vector3.up*.385f,p+Vector3.up*1.425f,.375f,mask,solid);
        }

        static void Clear(Vector3 point,string name)
        {
            if (!Fits(point)) Assert.Fail($"{name} lacks a supported 0.75 m passage at {point:F3}");
        }

        static void CheckPath(AlphaJob.Person person,bool opened)
        {
            var points=person.route;
            Clear(points[0],person.name+" open="+opened);
            for (int i=1;i<points.Length;i++)
            {
                int steps=Mathf.CeilToInt(Vector3.Distance(points[i-1],points[i])/.1f);
                for (int k=1;k<=steps;k++)
                    Clear(Vector3.Lerp(points[i-1],points[i],(float)k/steps),person.name);
            }
        }

        [UnityTest]
        public IEnumerator GuardPatrolsHaveSupportedClearanceWithFixturesOpenAndShut()
        {
            for (int map=0;map<AlphaLevel.Maps.Length;map++)
            {
                game.EnterAlphaJob(map,1234);
                var body=game.GetComponentInParent<CharacterController>();
                body.enabled=false;
                try
                {
                    foreach (bool opened in new[]{false,true})
                    {
                        foreach (var action in game.Visiting.actions) action.Reset(opened);
                        Physics.SyncTransforms();
                        foreach (var actor in game.alphaPeople)
                        {
                            if (!actor.Spec.guard) continue;
                            Assert.Greater(actor.Spec.route.Length,1,actor.Spec.name);
                            CheckPath(actor.Spec,opened);
                        }
                    }
                }
                finally { body.enabled=true; }
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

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
                game.AlphaReport(approach);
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

        [UnityTest]
        public IEnumerator CalmGuardRespondsToVisiblePistolWithoutAnAlarm()
        {
            for (int map=0;map<AlphaLevel.Maps.Length;map++)
            {
                game.EnterAlphaJob(map,1234);
                var guard=Guard();
                var feet=guard.Pivot.position+guard.Facing*Mathf.Min(2.4f,
                    Vector3.Distance(guard.Pivot.position,guard.Spec.route[1])-.15f);
                var look=Quaternion.LookRotation(guard.Rig.Head.position-(feet+Vector3.up*1.62f)).eulerAngles;
                game.PlaceVisitor(feet,look.y,Mathf.DeltaAngle(0,look.x));
                Physics.SyncTransforms();
                var weapons=game.GetComponentInChildren<WeaponView>();
                weapons.Select(WeaponType.Pistol);
                for(int i=0;i<35;i++) weapons.AdvancePose(.02f);
                Assert.True(weapons.HasGunEquipped);
                Assert.False(guard.Alert);
                Advance(56);
                Assert.True(guard.Rig.Resistance.Revealed,game.LiveJob.id+" "+guard.Rig.Resistance.Phase);
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        [Test]
        public void GuardCanSeeAGunAboveCoverWithoutShootingThroughSolidWalls()
        {
            game.EnterAlphaJob(Train,1234);
            var guard=Guard();
            var feet=guard.Pivot.position+guard.Facing*2.4f;
            game.PlaceVisitor(feet,Quaternion.LookRotation(-guard.Facing).eulerAngles.y);
            var cover=new GameObject("Counter").AddComponent<BoxCollider>();
            cover.transform.SetParent(game.AlphaRoot);
            cover.transform.position=feet-guard.Facing*.45f+Vector3.up*.689f;
            cover.transform.rotation=Quaternion.LookRotation(guard.Facing);
            cover.size=new Vector3(1.8f,1.378f,.08f);
            Physics.SyncTransforms();
            Assert.False(guard.Sees(feet+Vector3.up*1.296f));
            Assert.True(guard.Sees(game.transform.position));
            var weapons=game.GetComponentInChildren<WeaponView>();
            weapons.Select(WeaponType.Pistol);
            for(int i=0;i<35;i++) weapons.AdvancePose(.02f);
            Advance(48);
            Assert.True(guard.Rig.Resistance.Revealed,guard.Rig.Resistance.Phase.ToString());
            int rounds=guard.Rig.Resistance.Rounds;
            cover.size=new Vector3(2,3,.08f);
            Physics.SyncTransforms();
            Advance(90);
            Assert.AreEqual(rounds,guard.Rig.Resistance.Rounds);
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

        [UnityTest]
        public IEnumerator ImpactSettingsAndSearchableBodiesOnEveryMap()
        {
            var original=DisplaySettings.Gore;
            try
            {
                foreach (int level in new[]{2,1,0})
                foreach (var map in AlphaLevel.Maps)
                {
                    DisplaySettings.Change(4,level-DisplaySettings.Gore);
                    game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id==map.id),1234);
                    var carrier=Carrier();
                    var root=game.AlphaRoot;
                    var head=carrier.Rig.Head.GetComponent<MeshRenderer>().bounds.center;
                    var ray=new Ray(head-carrier.Facing*.34f,carrier.Facing);
                    Assert.True(game.AlphaStrike(ray,StrikeKind.Bullet),map.id);
                    Assert.True(carrier.Rig.Health.Dead,map.id);
                    var body=carrier.Inventory.Body;
                    Assert.True(body && carrier.Anchor && carrier.Rig.CarriesCredential,map.id);
                    var fx=root.GetComponent<BloodEffects>();
                    Assert.AreEqual(level>0,fx!=null,map.id+" blood");
                    Assert.AreEqual(level==2,body.BurstOrigin.HasValue,map.id+" separation");
                    Assert.AreEqual(level==2,body.GetComponent<HeadSections>()!=null,map.id);
                    Assert.IsNull(RaidFacts.Active);
                    yield return null;
                    if (level>0)
                    {
                        var stains=root.Find("Blood stains").GetComponent<MeshFilter>();
                        Assert.Greater(stains.sharedMesh.vertexCount,0,map.id);
                    }
                    game.LeaveAlphaLevel();
                    yield return null;
                    Assert.False(root || fx || body,map.id+" cleanup");
                }
            }
            finally { DisplaySettings.Change(4,original-DisplaySettings.Gore); }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void HotelGuardUsesStoreLimbThreshold(int level)
        {
            var original=DisplaySettings.Gore;
            try
            {
                DisplaySettings.Change(4,level-original);
                game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="hotel"),1234);
                var actor=Guard();
                var rig=actor.Rig;
                var arm=rig.Limbs[3].GetComponent<MeshRenderer>();
                var inward=(rig.Limbs[9].position-rig.Limbs[3].position).normalized;
                var ray=new Ray(arm.bounds.center-inward*.35f,inward);
                Assert.True(game.AlphaStrike(ray,StrikeKind.Bullet));
                Assert.True(rig.Health.Disarmed);
                Assert.True(arm.enabled);
                Assert.True(game.AlphaStrike(ray,StrikeKind.Bullet));
                Assert.AreEqual(ActorHealth.LimbThreshold,rig.Health.DamageAt(HitZone.LeftArm));
                Assert.False(rig.Health.Incapacitated);
                Assert.AreEqual(level!=2,arm.enabled);
                Assert.AreEqual(level==2,game.AlphaRoot.Find("Loose LeftArm")!=null);
                Assert.AreEqual(level>0,game.AlphaRoot.GetComponent<BloodEffects>()!=null);
            }
            finally { DisplaySettings.Change(4,original-DisplaySettings.Gore); }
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
