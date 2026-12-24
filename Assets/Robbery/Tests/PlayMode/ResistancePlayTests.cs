using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace RobAndRepeat.Tests
{
    public class ResistancePlayTests
    {
        Store shop;
        GameSession.Job previous;
        [UnitySetUp] public IEnumerator Load()
        {
            if(Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            previous=GameSession.Selected;
            GameSession.Selected=GameSession.Job.Corner;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            shop=Object.FindAnyObjectByType<Store>();
            Physics.SyncTransforms();
        }
        [TearDown] public void Restore() => GameSession.Selected=previous;
        Store.Witness Encounter(WeaponType type,float range)
        {
            var game=shop.GetComponent<Robbery>();
            ((JobTravel)typeof(Robbery).GetField("travel",System.Reflection.BindingFlags.Instance|
                System.Reflection.BindingFlags.NonPublic).GetValue(game)).Release();
            var player=shop.GetComponentInParent<CharacterController>();
            player.enabled=false;
            player.transform.position=new Vector3(0,0,-10);
            player.enabled=true;
            var w=shop.Witnesses[1];
            w.Pivot.SetPositionAndRotation(new Vector3(0,0,-10+range),Quaternion.identity);
            w.AssignResistance(type);
            Physics.SyncTransforms();
            w.Alarm();
            return w;
        }

        [TestCase(WeaponType.Knife,true)]
        [TestCase(WeaponType.Fists,false)]
        [TestCase(WeaponType.Knife,false)]
        public void ContactChecksThePlayerAtImpact(WeaponType type,bool dodge)
        {
            var w=Encounter(type,1);
            var game=shop.GetComponent<Robbery>();
            int before=game.Health;
            w.Fight(shop,.1f,WeaponType.Fists);
            Assert.False(w.Fighting,"A report alone cannot identify a target");
            w.Identify();
            for(int i=0;i<65 && w.Resistance.Phase!=ResistancePhase.Strike;i++) w.Fight(shop,.05f,WeaponType.Fists);
            Assert.AreEqual(ResistancePhase.Strike,w.Resistance.Phase);
            if (dodge)
            {
                var player=shop.GetComponentInParent<CharacterController>();
                player.enabled=false;
                player.transform.position+=Vector3.left*2;
                player.enabled=true;
                Physics.SyncTransforms();
            }
            for(int i=0;i<16;i++) w.Fight(shop,.05f,WeaponType.Fists);
            Assert.AreEqual(before-(dodge?0:w.Resistance.Damage),game.Health);
            w.Surrender(0);
            Assert.False(w.Fighting);
            Assert.True(w.BeginRestraint());
        }

        [Test] public void WoundedArmCancelsAimedCivilianShot()
        {
            var w=Encounter(WeaponType.Pistol,4);
            w.Identify();
            for(int i=0;i<100 && w.Resistance.Phase!=ResistancePhase.Aim;i++)
                w.Fight(shop,.05f,WeaponType.Fists);
            Assert.AreEqual(ResistancePhase.Aim,w.Resistance.Phase);
            var arm=w.Limbs[3];
            var point=arm.GetComponent<MeshRenderer>().bounds.center;
            Assert.True(shop.Strike(new Ray(point-arm.forward*.35f,arm.forward),StrikeKind.Bullet,out _));
            Assert.True(w.Health.Disarmed);
            for(int i=0;i<120;i++) w.Fight(shop,.05f,WeaponType.Fists);
            Assert.False(w.Fighting);
            Assert.AreEqual(4,w.Resistance.Rounds);
            Assert.AreEqual(4,w.Health.Remaining);
        }

        [Test] public void PistolChecksCoverAndConsumesOnlyRealRounds()
        {
            var w=Encounter(WeaponType.Pistol,4);
            w.Identify();
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                wall.transform.position=new Vector3(0,1,-8);
                wall.transform.localScale=new Vector3(3,3,.14f);
                Physics.SyncTransforms();
                for(int i=0;i<80;i++) w.Fight(shop,.05f,WeaponType.Fists);
                Assert.AreEqual(4,w.Resistance.Rounds);
                wall.SetActive(false);
                Physics.SyncTransforms();
                for(int i=0;i<100 && w.Resistance.Rounds==4;i++) w.Fight(shop,.05f,WeaponType.Fists);
                Assert.AreEqual(3,w.Resistance.Rounds);
                Assert.AreEqual(ResistancePhase.Recoil,w.Resistance.Phase);
                Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                w.FightPose();
                Assert.True(w.HeldProp.Find("Grip/MuzzleFlash").gameObject.activeSelf);
                var inventory=w.Inventory.Grid;
                Assert.True(inventory.QuickTransfer(inventory.SmallestStack(ItemDefinition.Pistol),new Backpack()));
                for(int i=0;i<20;i++) w.Fight(shop,.05f,WeaponType.Fists);
                Assert.False(w.Fighting);
                Assert.False(w.HeldProp.gameObject.activeSelf);
                Assert.AreEqual(3,w.Resistance.Rounds);
            }
            finally {Object.Destroy(wall);}
        }

        [Test] public void DamageCancelsTheStrikeAndDeathLeavesTheOriginalInPockets()
        {
            var w=Encounter(WeaponType.Knife,1);
            w.Identify();
            for(int i=0;i<60 && w.Resistance.Phase!=ResistancePhase.Strike;i++) w.Fight(shop,.05f,WeaponType.Fists);
            w.FightPose();
            var original=w.Resistance.CarriedWeapon;
            Assert.True(w.HeldProp.gameObject.activeSelf);
            w.InterruptFight();
            Assert.AreNotEqual(ResistancePhase.Strike,w.Resistance.Phase);
            w.Health.Hit(StrikeKind.Bullet,false,true);
            w.InterruptFight();
            Assert.False(w.Fighting);
            Assert.False(w.HeldProp.gameObject.activeSelf);
            Assert.AreSame(original,w.Resistance.CarriedWeapon);
        }

        [Test] public void GivingUpPlacesOneRecoverableWeapon()
        {
            var w=Encounter(WeaponType.Knife,1.9f);
            w.Identify();
            for(int i=0;i<36;i++) w.Fight(shop,.05f,WeaponType.Fists);
            w.FightPose();
            var original=w.Resistance.CarriedWeapon;
            Assert.NotNull(original);
            w.Surrender(0);
            Assert.IsNull(w.Resistance.CarriedWeapon);
            int count=0;
            foreach(var drop in Object.FindObjectsByType<DroppedItem>())
                if (drop.Content==original) count++;
            Assert.AreEqual(1,count);
        }

        [Test] public void AlertThroughOrdinaryUpdateAndConsoleAssignment()
        {
            var game=shop.GetComponent<Robbery>();
            var w=shop.Witnesses[1];
            var player=shop.GetComponentInParent<CharacterController>();
            w.Pivot.SetPositionAndRotation(player.transform.position+Vector3.forward*2,Quaternion.identity);
            Physics.SyncTransforms();
            var career=GameSession.Current;
            bool old=career.DebugTainted;
            try
            {
                StringAssert.Contains("ready",game.ExecuteDebug("resistance knife"));
                Assert.NotNull(w.Resistance);
                Assert.False(w.HeldProp);
                for(int i=0;i<80;i++) shop.ObserveWeapon(WeaponType.Knife,shop.transform.position,.05f);
                Assert.True(w.Fighting);
                Assert.True(w.HeldProp.gameObject.activeSelf);
            }
            finally {career.DebugTainted=old;}
        }

        [Test] public void AuthoredClipsAndConcealedPropsFitTheRig()
        {
            foreach(string clip in new[]{"Raise","DrawKnife","DrawPistol","Guard","Blade","Aim","Jab","Cross",
                "Heavy","Slash","Thrust","Recoil","Reload","Yield","Retreat"})
            for(int i=0;i<=24;i++)
            {
                var key=ResistancePose.Sample(clip,i/24f);
                Assert.That(key.rh.magnitude,Is.InRange(.08f,.59f),clip);
                Assert.That(key.lh.magnitude,Is.InRange(.08f,.59f),clip);
            }
            for(int i=0;i<2;i++)
            {
                var w=shop.Witnesses[i];
                w.AssignResistance(i==0?WeaponType.Knife:WeaponType.Pistol);
                Assert.False(w.HeldProp);
                for(int j=0;j<19;j++) w.Resistance.Tick(.1f,true,true,true,false,2,1,true);
                w.FightPose();
                Assert.True(w.HeldProp.gameObject.activeInHierarchy);
                var wrist=w.Actor.transform.Find("Torso/HandR");
                var mesh=w.HeldProp.GetComponentInChildren<MeshRenderer>();
                Assert.Less(Vector3.Distance(mesh.bounds.center,wrist.position),.4f);
                w.HideProp();
                Assert.False(w.HeldProp.gameObject.activeSelf);
            }
        }
    }
}
