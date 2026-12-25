using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class BuildingAlarmTests
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        Store shop;
        PoliceDispatch dispatch;
        T Read<T>(string name) => (T)typeof(Store).GetField(name,Private).GetValue(shop);
        void Invoke(string name,object value) => typeof(Store).GetMethod(name,Private).Invoke(shop,new[]{value});

        [UnitySetUp]
        public IEnumerator LoadShop()
        {
            if (Application.productName!="RobAndRepeatRegression")
                Assert.Ignore("Use make test-play to isolate career files.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            shop=Object.FindAnyObjectByType<Store>();
            dispatch=Read<PoliceDispatch>("Dispatch");
            Assert.IsFalse(Read<bool>("alarmTriggered"));
            Assert.AreEqual(Crime.None,dispatch.Heat);
        }

        [UnityTest]
        public IEnumerator FirstSafeOpeningStartsOneCountdownEvenAfterReopening()
        {
            var player=shop.GetComponentInParent<CharacterController>();
            Physics.SyncTransforms();
            var point=Read<BoxCollider>("safeDoor").bounds.center;
            var ray=new Ray(point-Vector3.forward,Vector3.forward);
            Store.OfficeTarget Use() => shop.UpdateOffice(ray,true,0,player);
            Assert.AreEqual(Store.OfficeTarget.PickSafe,Use());
            Assert.IsFalse(Read<bool>("alarmTriggered"));
            var puzzle=new LockPuzzle(LockPuzzle.Game.SweetSpot);
            typeof(Store).GetField("safeLock",Private).SetValue(shop,puzzle);
            var pack=new Backpack();
            Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.Lockpick)));
            for (int i=0;i<puzzle.Length;i++)
            {
                puzzle.Advance(.3f);
                float delta=puzzle.Target-puzzle.Angle;
                puzzle.Move(delta>0?1:-1,Mathf.Abs(delta)/110);
                puzzle.Press(pack);
            }
            Assert.IsTrue(puzzle.Solved);
            Assert.IsFalse(Read<bool>("alarmTriggered"));
            Assert.AreEqual(Store.OfficeTarget.CloseSafe,Use());
            Invoke("AdvanceAlarm",6f);
            Assert.AreEqual(Store.OfficeTarget.OpenSafe,Use());
            Assert.AreEqual(Store.OfficeTarget.CloseSafe,Use());
            Invoke("AdvanceAlarm",0f);
            Invoke("AdvanceAlarm",3.75f);
            Assert.IsNull(Read<AudioSource>("alarmSound"));
            Assert.AreEqual(Crime.None,dispatch.Heat);
            Invoke("AdvanceAlarm",.25f);
            Assert.AreEqual(Crime.Robbery,dispatch.Heat);
            Assert.AreEqual(2,dispatch.Requested);
            Assert.AreEqual(PoliceDispatch.ResponseSeconds,dispatch.Remaining);
            var sound=Read<AudioSource>("alarmSound");
            Assert.AreEqual("BuildingAlarm",sound.clip.name);
            Assert.AreEqual(5f,sound.clip.length,.01f);
            Assert.AreEqual(0f,sound.spatialBlend);
            Assert.IsFalse(sound.loop);
            var dial=Read<AudioSource>("dial");
            Assert.AreEqual(dial.volume*.75f,sound.volume,.0001f);
            var setEffects=typeof(Store).Assembly.GetType("RobAndRepeat.SpatialSound").GetMethod("SetEffects");
            float saved=dial.volume;
            try
            {
                setEffects.Invoke(null,new object[]{.4f});
                Assert.AreEqual(.3f,sound.volume,.0001f);
                Assert.AreEqual(.4f,dial.volume,.0001f);
            }
            finally { setEffects.Invoke(null,new object[]{saved}); }
            Assert.IsFalse(Read<AudioSource>("heatSiren").isPlaying);
            Assert.IsNull(typeof(Store).GetProperty("DispatchNotice",Private).GetValue(shop));
            dispatch.Advance(PoliceDispatch.ResponseSeconds);
            dispatch.UpdatePursuit(true,false,false,6);
            Assert.AreEqual(Crime.None,dispatch.Heat);
            Invoke("TriggerAlarm",Vector3.zero);
            Invoke("AdvanceAlarm",11f);
            Assert.AreSame(sound,Read<AudioSource>("alarmSound"));
            Assert.AreEqual(Crime.None,dispatch.Heat);
            yield break;
        }

        [UnityTest]
        public IEnumerator ExistingHeatKeepsItsClockAndLead()
        {
            foreach (var crime in new[]{Crime.Robbery,Crime.Assault,Crime.Killing})
            {
                dispatch.Report(crime);
                dispatch.Advance(2);
                Invoke("TriggerAlarm",Vector3.one);
                Invoke("AdvanceAlarm",10f);
                Assert.IsNotNull(Read<AudioSource>("alarmSound"));
                Assert.AreEqual(crime,dispatch.Heat);
                Assert.AreEqual(PoliceDispatch.ResponseSeconds-2,dispatch.Remaining);
                Assert.AreEqual(0f,Read<float>("leadTime"));
                if (crime!=Crime.Killing) yield return LoadShop();
            }
        }
    }
}
