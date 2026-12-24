using System;
using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class WeaponLoadoutTests
    {
        [Test]
        public void AnimatedPistolSuppliesThePlayerRuntimeSampler()
        {
            var model=UnityEngine.Object.Instantiate(Resources.Load<GameObject>(WeaponLoadout.PistolModel));
            try
            {
                WeaponLoadout.PrepareProp(model.transform);
                WeaponLoadout.PrepareAnimatedWeapon(model);
                Assert.IsTrue(model.GetComponent<Animator>().isActiveAndEnabled);
                foreach (var clip in Resources.LoadAll<AnimationClip>(WeaponLoadout.PistolModel))
                    if (clip.name=="Fire" || clip.name=="ReloadPartial")
                        clip.SampleAnimation(model,clip.length*.5f);
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
        }

        [Test]
        public void DefaultArtAndBindingsResolve()
        {
            var gear=new WeaponLoadout(Resources.Load<TextAsset>("WeaponLoadout").text);
            Assert.AreEqual(3,gear.Find(WeaponType.Fists).Key);
            foreach (var item in gear.Items) Assert.IsNotNull(item.Icon);
        }

        [Test]
        public void EmptyLoadoutKeepsFists()
        {
            var gear=new WeaponLoadout("{\"weapons\":[]}");
            Assert.AreEqual("3",gear.Bindings);
            Assert.AreEqual("Fists",gear.Names);
        }

        const string Blade=@"{""key"":2,""name"":""Utility"",""type"":""Knife"",""icon"":""JobUI/KitchenKnife"",""model"":""KitchenKnife""}";

        [Test]
        public void ReplacementKeepsAssignedKeyWhenFirstSlotIsEmpty()
        {
            var gear=new WeaponLoadout("{\"weapons\":["+Blade+"]}");
            Assert.AreEqual("2 / 3",gear.Bindings);
            Assert.AreEqual("UTILITY",gear.Items[0].Label);
            Assert.IsNull(gear.Find(WeaponType.Pistol));
        }

        [Test]
        public void CatalogAlternativesOnlyAppearWhenEquipped()
        {
            var old=Blade.Replace("Utility","Old").Replace("{","{\"id\":\"old\",");
            var replacement=Blade.Replace("{","{\"id\":\"new\",");
            var gear=new WeaponLoadout("{\"starter\":[\"new\"],\"weapons\":["+old+","+replacement+"]}");
            Assert.AreEqual("Utility / Fists",gear.Names);
        }

        [Test]
        public void RejectsDuplicateAndReservedKeys()
        {
            Assert.Throws<ArgumentException>(()=>new WeaponLoadout("{\"weapons\":["+Blade+","+Blade+"]}"));
            Assert.Throws<ArgumentException>(()=>new WeaponLoadout("{\"weapons\":["+Blade.Replace(":2",":3")+"]}"));
        }
    }
}
