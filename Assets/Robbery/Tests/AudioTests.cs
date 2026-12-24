using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class AudioTests
    {
        [Test]
        public void GoodsUseTheirHandlingSoundAcrossInventorySurfaces()
        {
            foreach(var (kind,cue) in new[]{("energy",Cue.CanHandling),("cigarettes",Cue.PlasticWrap),
                ("chocolate",Cue.PlasticWrap),("parcel",Cue.PlasticWrap),("alcohol",Cue.GlassBottle),
                ("records",Cue.PaperDocument),("board",Cue.ElectronicPart),("module",Cue.ElectronicPart)})
                foreach(var action in new[]{ItemAction.Collect,ItemAction.Move,ItemAction.Drop})
                    Assert.AreEqual(cue,ItemSounds.Resolve(kind,action),kind);
            Assert.That(Cue.PlasticWrap.Clip().length,Is.EqualTo(1).Within(.01f));
            foreach(var cue in new[]{Cue.MissionComplete,Cue.TradeComplete,Cue.TradeDenied})
                Assert.AreEqual(AudioRoute.Hud,cue.Route());
        }

        [Test]
        public void IncomingShotsPassOnTheCorrectSideAndRespectCover()
        {
            Assert.AreEqual(24f,Cue.PistolShot.Range());
            Assert.AreEqual(8f,Cue.HitGrunt.Range());
            Assert.AreEqual(AudioRoute.World,Cue.PistolShot.Route());
            Assert.AreEqual(AudioRoute.World,Cue.BulletWhiz.Route());
            foreach (float x in new[] { -.5f, .5f })
            {
                var ray=new Ray(new Vector3(x,0,-5),Vector3.forward);
                Assert.IsTrue(Store.NearMiss(ray,Vector3.zero,.28f,1.8f,6,out var pass));
                Assert.AreEqual(new Vector3(x,0,0),ray.GetPoint(pass));
                Assert.IsFalse(Store.NearMiss(ray,Vector3.zero,.28f,1.8f,4,out _));
            }
            foreach (float x in new[] { 0f, 1f })
                Assert.IsFalse(Store.NearMiss(new Ray(new Vector3(x,0,-5),Vector3.forward),
                    Vector3.zero,.28f,1.8f,10,out _));
        }

        [TestCase("Window", "Glass")]
        [TestCase("Shutter", "Metal")]
        [TestCase("Till body", "Metal")]
        [TestCase("Counter", "Wood")]
        [TestCase("Wall", "Stone")]
        public void SurfaceImpactsAreSpatialAndDryFireIsCentered(string target,string expected)
        {
            var kind=BulletImpacts.Classify(target);
            Assert.AreEqual(expected,kind.ToString());
            var sound=CombatSounds.Surface(kind);
            Assert.AreEqual(AudioRoute.World,sound.Route());
            Assert.AreEqual(expected=="Stone" ? "ImpactConcrete" : "Impact"+expected,sound.ToString());
            Assert.IsFalse(sound.Loops());
            Assert.AreEqual(AudioRoute.Hud,Cue.PistolDryFire.Route());
            Assert.IsFalse(Cue.PistolDryFire.Loops());
        }

        [Test]
        public void HitsUseTheOutcomeAndNeverPlayAnObjectThudOnPeople()
        {
            foreach (var strike in new[] { StrikeKind.Stab, StrikeKind.Swing })
            {
                Assert.AreEqual(Cue.MeleeContact, CombatSounds.Impact(strike, Contact.Solid));
                Assert.AreEqual(Cue.KnifeMiss, CombatSounds.Impact(strike, Contact.Miss));
                Assert.AreEqual(Cue.KnifeHit, CombatSounds.Impact(strike, Contact.Flesh));
                Assert.AreEqual(Cue.BackstabKill, CombatSounds.Impact(strike, Contact.Kill));
            }
            Assert.AreEqual(Cue.Silent, CombatSounds.Impact(StrikeKind.Bullet, Contact.Flesh));
            Assert.AreEqual(Cue.GunKill, CombatSounds.Impact(StrikeKind.Bullet, Contact.Kill));
            Assert.AreEqual(AudioRoute.Hud, Cue.GunKill.Route());
            Assert.AreEqual(AudioRoute.World, Cue.HitGrunt.Route());
            Assert.AreEqual(Cue.Silent, CombatSounds.Equip(WeaponType.Fists));
            Assert.AreEqual(Cue.PistolSwitch, CombatSounds.Equip(WeaponType.Pistol));
            Assert.AreEqual(Cue.KnifeSwitch, CombatSounds.Equip(WeaponType.Knife));
        }

        [Test]
        public void SuspicionPlaysOncePerEpisodeAndSkipsInstantAlerts()
        {
            var sight = new ActorVision();
            int starts = 0;
            sight.SuspicionStarted += () => starts++;
            sight.Advance(true, .2f);
            sight.Advance(true, .2f);
            Assert.AreEqual(1, starts);
            sight.Advance(false, 1f);
            sight.Advance(true, .1f);
            Assert.AreEqual(2, starts);
            sight.ResetSight();
            Assert.IsTrue(sight.Advance(true, 2f));
            Assert.AreEqual(2, starts);
        }

        [Test]
        public void RoutingAndLoopsPreserveTheMix()
        {
            foreach (Cue cue in System.Enum.GetValues(typeof(Cue)))
            {
                bool loop = cue is Cue.PlayerHeartbeat or Cue.GarageMusic or Cue.CornerStoreMusic or Cue.MissionBendMusic or Cue.MissionBendSolo or Cue.TaserStun or Cue.PhoneDial or Cue.LockpickTurn or Cue.JewelryLoot;
                Assert.AreEqual(loop, cue.Loops(), cue.ToString());
                bool music = cue is Cue.GarageMusic or Cue.CornerStoreMusic or Cue.MissionBendMusic or Cue.MissionBendSolo or Cue.ExitEmpty or Cue.ExitWithCash;
                Assert.AreEqual(music, cue.Route() == AudioRoute.Music, cue.ToString());
            }
            foreach (var cue in new[] { Cue.PlayerImpact, Cue.PlayerPain, Cue.PlayerHeartbeat })
                Assert.AreEqual(AudioRoute.Hud, cue.Route());
            Assert.AreEqual(.1f, Cue.PlayerImpact.Gain());
            Assert.AreEqual(AudioRoute.Hud, Cue.PlayerAlert.Route());
            Assert.AreEqual(AudioRoute.World, Cue.NpcSuspicion.Route());
            Assert.AreEqual(.5f, Cue.LockDigit.Gain());
            Assert.AreEqual(.75f, Cue.SafeDoorOpen.Gain());
            Assert.AreEqual(.1f, Cue.Footstep.Gain());
            Assert.AreEqual(.12f,Cue.ShoeSqueak.Gain());
            Assert.AreEqual(.28f,Cue.ClothRustle.Gain());
            foreach(var cue in new[]{Cue.Footstep,Cue.ShoeSqueak,Cue.ClothRustle})
            {
                Assert.AreEqual(AudioRoute.World,cue.Route());
                Assert.AreEqual(8f,cue.Range());
            }
            Assert.AreEqual(.2f * Cue.TaserAim.Gain(), Cue.TaserStun.Gain(), .0001f);
        }

        [Test]
        public void FemaleReactionsAreLocalOneShots()
        {
            foreach (var cue in new[]{Cue.WomanNpcGasp,Cue.WomanHitGrunt,Cue.WomanNpcSuspicion})
            {
                Assert.AreEqual(AudioRoute.World,cue.Route());
                Assert.AreEqual(8f,cue.Range());
                Assert.IsFalse(cue.Loops());
            }
        }

        [Test]
        public void UnityCatalogMatchesImportedClips()
        {
            var names = new List<string>();
            foreach (Cue cue in System.Enum.GetValues(typeof(Cue)))
            {
                if (cue == Cue.Silent) continue;
                Assert.Greater(cue.Clip().length, 0f, cue.ToString());
                names.Add(cue.ToString());
            }
            CollectionAssert.AreEquivalent(names, System.Array.ConvertAll(Resources.LoadAll<AudioClip>("Audio"), clip => clip.name));
        }

        [Test]
        public void ItemsInheritUnlessTheActionHasAnOverride()
        {
            Assert.AreEqual(Cue.ItemPickup, ItemSounds.Resolve("future", ItemAction.Move));
            Assert.AreEqual(Cue.Silent, ItemSounds.Resolve("future", ItemAction.Use));
            Assert.AreEqual(Cue.DuffleFull, ItemSounds.Resolve(ItemDefinition.ZipTie, ItemAction.Use));
            Assert.AreEqual(Cue.ItemPickup, ItemSounds.Resolve(ItemDefinition.Duffle, ItemAction.Move));
            Assert.AreEqual(Cue.DuffleFull, ItemSounds.Resolve(ItemDefinition.Duffle, ItemAction.Drop));
            Assert.AreEqual(Cue.MeleeContact, ItemSounds.Resolve(ItemDefinition.Lockpick, ItemAction.Drop));
            Assert.AreEqual(Cue.MeleeContact, ItemSounds.Resolve(ItemDefinition.Cutters, ItemAction.Drop));
            Assert.AreEqual(Cue.ItemPickup, ItemSounds.Resolve(ItemDefinition.Cutters, ItemAction.Collect));
            Assert.AreEqual(Cue.IbuprofenBottleOpen,ItemSounds.Resolve(ItemDefinition.Ibuprofen,ItemAction.Use));
            Assert.AreEqual(Cue.IbuprofenBottleDrop,ItemSounds.Resolve(ItemDefinition.Ibuprofen,ItemAction.Drop));
            Assert.AreEqual(Cue.AdrenalineInjection,ItemSounds.Resolve(ItemDefinition.Adrenaline,ItemAction.Use));
            Assert.AreEqual(Cue.AdrenalineSyringeDrop,ItemSounds.Resolve(ItemDefinition.Adrenaline,ItemAction.Drop));
            foreach (var cue in new[]{Cue.IbuprofenBottleOpen,Cue.AdrenalineInjection,Cue.AdrenalineActivation})
                Assert.AreEqual(AudioRoute.Hud,cue.Route());
            foreach (var cue in new[]{Cue.IbuprofenBottleDrop,Cue.AdrenalineSyringeDrop})
                Assert.AreEqual(AudioRoute.World,cue.Route());
        }

        [Test]
        public void StaffKeyJinglesOnCollectionAndDropOnly()
        {
            Assert.AreEqual(Cue.StaffKeyPickup,ItemSounds.Resolve(ItemDefinition.StaffKey,ItemAction.Collect));
            Assert.AreEqual(Cue.StaffKeyPickup,ItemSounds.Resolve(ItemDefinition.StaffKey,ItemAction.Drop));
            Assert.AreEqual(Cue.ItemPickup,ItemSounds.Resolve(ItemDefinition.StaffCard,ItemAction.Collect));
            Assert.AreEqual(Cue.ItemPickup,ItemSounds.Resolve(ItemDefinition.StaffCard,ItemAction.Drop));
            Assert.AreEqual(Cue.KeycardAccess,ItemSounds.Resolve(ItemDefinition.StaffCard,ItemAction.Use));
            Assert.AreEqual(Cue.LockpickSuccess,ItemSounds.Resolve(ItemDefinition.StaffKey,ItemAction.Use));
            Assert.AreEqual(AudioRoute.World,Cue.KeycardAccess.Route());
            Assert.False(Cue.KeycardAccess.Loops());
            Assert.AreEqual(Cue.MenuClick,ItemSounds.Resolve(ItemDefinition.StaffKey,ItemAction.Discard));
            var cues=new List<Cue>();
            var actions=new InventoryActions(cues.Add);
            var pockets=Backpack.Pockets();
            var pack=new Backpack();
            Assert.True(pockets.Receive(ItemInstance.Create(ItemDefinition.StaffKey)));
            Assert.False(actions.Place(pockets,0,pack,Vector2Int.left,false));
            Assert.IsEmpty(cues);
            Assert.True(actions.Place(pockets,0,pack,Vector2Int.zero,false));
            Assert.True(actions.Place(pack,0,pack,Vector2Int.right,false));
            Assert.True(pockets.Receive(ItemInstance.Create(ItemDefinition.StaffKey)));
            Assert.True(actions.Quick(pockets,0,pack));
            CollectionAssert.AreEqual(new[]{Cue.StaffKeyPickup,Cue.ItemPickup,Cue.StaffKeyPickup},cues);
        }

        [Test]
        public void OnlyChangedPlacementsPlayAndBatchPlaysOnce()
        {
            var cues = new List<Cue>();
            var actions = new InventoryActions(cues.Add);
            var bag = new Backpack();
            var stash = Backpack.Stash();
            bag.Pack();
            Assert.IsTrue(actions.Place(bag, 0, bag, bag[0].position, false));
            Assert.IsFalse(actions.Place(bag, 0, bag, new Vector2Int(-1, 0), false));
            Assert.IsEmpty(cues);
            Assert.IsTrue(actions.Place(bag, 0, bag, bag[0].position, true));
            Assert.IsTrue(actions.Place(bag, 0, bag, new Vector2Int(2, 0), false));
            Assert.IsTrue(actions.Quick(bag, 0, stash));
            Assert.IsTrue(actions.Place(stash, 0, bag, Vector2Int.zero, false));
            bag.Pack();
            bag.Pack(); // Two loose slots after stacking.
            Assert.AreEqual(2, actions.StashAll(bag, stash));
            Assert.AreEqual(0, actions.StashAll(bag, stash));
            Assert.AreEqual(5, cues.Count);
            Assert.IsTrue(cues.TrueForAll(c => c == Cue.ItemPickup));
        }

        [Test]
        public void PartialMergePlaysOnceAndRejectedRetryIsSilent()
        {
            var cues = new List<Cue>();
            var actions = new InventoryActions(cues.Add);
            var bag = new Backpack();
            var target = ItemInstance.Create(ItemDefinition.ZipTie);
            var source = ItemInstance.Create(ItemDefinition.ZipTie);
            while (target.Quantity < ItemInstance.StackLimit - 1) target.extraIds.Add(System.Guid.NewGuid().ToString());
            source.extraIds.Add(System.Guid.NewGuid().ToString());
            bag.Import(new RectInt(0, 0, 1, 1), target);
            bag.Import(new RectInt(1, 0, 1, 1), source);
            Assert.IsTrue(actions.Place(bag, 1, bag, Vector2Int.zero, false));
            Assert.AreEqual(1, source.Quantity);
            Assert.IsFalse(actions.Place(bag, 1, bag, Vector2Int.zero, false));
            CollectionAssert.AreEqual(new[] { Cue.ItemPickup }, cues);
        }

        [Test]
        public void MergesAndDuffleTransactionsEmitOneCueEach()
        {
            var cues = new List<Cue>();
            var actions = new InventoryActions(cues.Add);
            var bag = new Backpack();
            bag.Import(new RectInt(0,0,1,1), ItemInstance.Create(ItemDefinition.Lockpick));
            bag.Import(new RectInt(1,0,1,1), ItemInstance.Create(ItemDefinition.Lockpick));
            Assert.IsTrue(actions.Place(bag, 1, bag, Vector2Int.zero, false));
            Assert.AreEqual(2, bag.ItemAt(0).Quantity);
            bag.AddDuffle(1000);
            int full = 0;
            bag.DuffleFilled += () => full++;
            Assert.IsTrue(actions.Cash(bag, 1));
            Assert.IsFalse(actions.Cash(bag, 2, 0));
            Assert.IsTrue(actions.Cash(bag, 2, 1));
            Assert.AreEqual(1, full);
            actions.Discard(bag, 0);
            CollectionAssert.AreEqual(new[] { Cue.ItemPickup, Cue.ItemPickup, Cue.ItemPickup, Cue.MenuClick }, cues);
        }
    }
}
