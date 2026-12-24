using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AudioPlaybackTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        static T Read<T>(object owner, string name) => (T)owner.GetType().GetField(name, Fields).GetValue(owner);

        [UnityTest]
        public IEnumerator FinalContractUsesTheSuccessTrackOnceEvenWithoutCash()
        {
            if(Application.productName!="RobAndRepeatRegression")Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Selected;
            var old=GameSession.Current;
            var random=Random.state;
            try
            {
                var data=GameSaveData.NewCareer();
                var progress=data.progress;
                progress.Award(Objective.Till);
                progress.Award(Objective.TwoStores);
                foreach(var id in MissionCareer.Chapter)if(id!=Objective.Fingers)progress.Award(id);
                GameSession.Reattach(data);
                GameSession.Selected=GameSession.Job.MissionBend;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Object.FindAnyObjectByType<Robbery>();
                foreach(var cue in new[]{Cue.SecurityBypass,Cue.TrackerPlacement,Cue.TrackerActivation})
                {
                    var source=SpatialSound.PlayAt(cue,game.transform.position);
                    Assert.AreSame(cue.Clip(),source.clip);
                    Assert.AreEqual(1,source.spatialBlend);
                    Assert.False(source.loop);
                }
                Read<JobTravel>(game,"travel").Release();
                var staffKey=ItemInstance.Create(ItemDefinition.StaffKey);
                Assert.True(Read<Backpack>(game,"bag").Receive(staffKey));
                RaidFacts.Active.lifted.Add(staffKey.uuid);
                game.EndJob(JobOutcome.Escaped);
                Assert.True(progress.ChapterComplete);
                var music=Read<AudioSource>(game,"shopMusic");
                Assert.AreSame(Cue.ExitWithCash.Clip(),music.clip);
                Assert.False(music.loop);
                game.EndJob(JobOutcome.Escaped);
                Assert.AreEqual(1,progress.raids);
                Assert.AreEqual(1,System.Array.FindAll(game.GetComponents<AudioSource>(),s=>s.clip==music.clip).Length);
            }
            finally
            {
                GameSession.Selected=previous;
                GameSession.Reattach(old);
                Random.state=random;
                Time.timeScale=1;
            }
        }

        [UnityTest]
        public IEnumerator MissionBendLoopsItsOwnMusicUntilGarageReturn()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.MissionBend;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Object.FindAnyObjectByType<Robbery>();
                var music=Read<AudioSource>(game,"shopMusic");
                Assert.AreSame(Cue.MissionBendMusic.Clip(),music.clip);
                Assert.IsTrue(music.loop && music.isPlaying);
                Assert.AreEqual(0f,music.spatialBlend);
                Assert.AreEqual(SceneMusic.SavedLevel*SceneMusic.Gain,music.volume,.0001f);
                typeof(Robbery).GetProperty("MusicLevel",Fields).SetValue(game,.25f);
                Assert.AreEqual(.25f*SceneMusic.Gain,music.volume,.0001f);
                music.time=music.clip.length-.15f;
                yield return new WaitForSecondsRealtime(.5f);
                Assert.IsTrue(music.isPlaying);
                Assert.Less(music.time,2f);
                var solo=System.Array.Find(game.GetComponents<AudioSource>(),s=>s.clip==Cue.MissionBendSolo.Clip());
                Assert.IsTrue(solo.loop && !solo.isPlaying);
                Assert.AreEqual(0f,solo.spatialBlend);
                var mix=Read<SceneMusic.AlternatingLoops>(game,"districtMusic");
                mix.Advance(119f-Read<float>(mix,"elapsed"));
                Assert.IsFalse(solo.isPlaying);
                mix.Advance(3);
                Assert.IsTrue(music.isPlaying && solo.isPlaying);
                Assert.AreEqual(.25f*SceneMusic.Gain/Mathf.Sqrt(2),solo.volume,.0001f);
                Assert.AreEqual(music.volume,solo.volume,.0001f);
                var slider=typeof(Robbery).GetProperty("MusicLevel",Fields);
                slider.SetValue(game,0f);
                Assert.AreEqual(0f,music.volume+solo.volume);
                slider.SetValue(game,.6f);
                mix.Advance(2);
                Assert.IsTrue(solo.isPlaying && !music.isPlaying);
                Assert.AreEqual(.6f*SceneMusic.Gain,solo.volume,.0001f);
                mix.Advance(118);
                Assert.IsTrue(solo.isPlaying && music.isPlaying);
                Assert.AreEqual(music.volume,solo.volume,.0001f);
                mix.Advance(2);
                Assert.IsTrue(music.isPlaying && !solo.isPlaying);
                Assert.AreEqual(.6f*SceneMusic.Gain,music.volume,.0001f);
                yield return SceneManager.LoadSceneAsync("Garage");
                yield return null;
                Assert.IsTrue(music==null && solo==null);
                var home=Object.FindAnyObjectByType<Robbery>();
                Assert.AreSame(Cue.GarageMusic.Clip(),Read<AudioSource>(home,"shopMusic").clip);
            }
            finally { GameSession.Selected=previous; }
        }

        [UnityTest]
        public IEnumerator HeatOverridesBothMusicTracksUntilFullyClear()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Selected;
            try
            {
                foreach (GameSession.Job job in System.Enum.GetValues(typeof(GameSession.Job)))
                {
                    GameSession.Selected=job;
                    yield return SceneManager.LoadSceneAsync("Prototype");
                    yield return null;
                    var game=Object.FindAnyObjectByType<Robbery>();
                    var dispatch=Read<Store>(game,"store").Dispatch;
                    var mix=Read<SceneMusic.AlternatingLoops>(game,"districtMusic");
                    var first=Read<AudioSource>(mix,"current");
                    var second=Read<AudioSource>(mix,"next");
                    var drums=Read<AudioSource>(mix,"drums");
                    Assert.False(drums.isPlaying);
                    mix.Advance(122-Read<float>(mix,"elapsed"));
                    Assert.True(first.isPlaying && second.isPlaying);
                    dispatch.Report(Crime.Robbery,true);
                    yield return null;
                    Assert.True(drums.isPlaying && drums.loop);
                    Assert.False(first.isPlaying || second.isPlaying);
                    mix.Level=.32f;
                    Assert.AreEqual(.32f*SceneMusic.Gain,drums.volume,.0001f);
                    drums.time=2;
                    dispatch.Report(Crime.Assault);
                    yield return null;
                    Assert.Greater(drums.time,1f);
                    dispatch.UpdatePursuit(false,false,false,PoliceDispatch.QuietSeconds(Crime.Assault));
                    yield return null;
                    Assert.True(dispatch.Cooling && drums.isPlaying);
                    Assert.AreEqual(122,Read<float>(mix,"elapsed"),.001f);
                    dispatch.UpdatePursuit(false,false,false,PoliceDispatch.QuietSeconds(Crime.Robbery));
                    yield return null;
                    Assert.False(drums.isPlaying);
                    Assert.True(first.isPlaying && second.isPlaying);
                    dispatch.Report(Crime.Robbery,true);
                    yield return null;
                    Assert.True(drums.isPlaying);
                    mix.Stop();
                    Assert.False(drums.isPlaying || first.isPlaying || second.isPlaying);
                }
            }
            finally { GameSession.Selected=previous; }
        }

        [UnityTest]
        public IEnumerator FleeingStepsBrakeAndCoverAreLocalOneShots()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop=Object.FindAnyObjectByType<Store>();
            var w=shop.Witnesses[1];
            var other=shop.Witnesses[2];
            AudioSource Find(Transform owner,Cue cue) => System.Array.Find(owner.GetComponents<AudioSource>(),a=>a.clip==cue.Clip());
            void Check(AudioSource source,Cue cue)
            {
                Assert.IsNotNull(source, cue+" missing source");
                Assert.IsTrue(source.isPlaying, cue+" did not play");
                Assert.AreEqual(1f,source.spatialBlend);
                Assert.AreEqual(8f,source.maxDistance);
                Assert.IsFalse(source.loop);
                Assert.AreEqual(SpatialSound.Effects*cue.Gain(),source.volume,.001f);
            }
            var player=shop.GetComponentInParent<CharacterController>();
            player.enabled=false;
            player.transform.position=new Vector3(7,0,-10);
            player.enabled=true;
            var start=new Vector3(0,0,-3);
            w.Pivot.position=start;
            Physics.SyncTransforms();
            w.Alarm();
            typeof(Store).GetMethod("RefreshNavigation",Fields).Invoke(shop,null);
            typeof(Store.Witness).GetMethod("BeginFlight",Fields).Invoke(w,new object[]{false});
            for(int i=0;i<7;i++) w.Flee(shop,.05f);
            Assert.Greater(Vector3.Distance(w.Pivot.position,start),.66f,$"Runner must take a full stride at {w.Pivot.position}, recovering={w.Actor.Recovering}");
            var foot=Find(w.Pivot,Cue.Footstep);
            Assert.IsNotNull(foot);
            // PlayOneShot may not register until the audio thread consumes the request.
            for(int frame=0;frame<5 && !foot.isPlaying;frame++) yield return null;
            Check(foot,Cue.Footstep);
            Assert.IsNull(Find(other.Pivot,Cue.Footstep));
            w.Surrender(0);
            var brake=System.Array.Find(Object.FindObjectsByType<AudioSource>(),a=>a.clip==Cue.ShoeSqueak.Clip());
            Check(brake,Cue.ShoeSqueak);
            Assert.AreEqual(w.Pivot.position,brake.transform.position);
            var rustle=Find(w.Body.transform,Cue.ClothRustle);
            Check(rustle,Cue.ClothRustle);
            brake.Stop();
            rustle.Stop();
            w.Surrender(0);
            Assert.IsFalse(brake.isPlaying || rustle.isPlaying);
            other.TakeCover(true);
            Check(Find(other.Body.transform,Cue.ClothRustle),Cue.ClothRustle);
        }

        [UnityTest]
        public IEnumerator FemaleRigsInterruptSuspicionWithGaspAndHit()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            void Check(ActorSounds voice,GameObject head)
            {
                var vision=new ActorVision();
                voice.Listen(vision);
                bool Playing(Cue cue) => System.Array.Exists(head.GetComponents<AudioSource>(),
                    a=>a.clip==cue.Clip() && a.isPlaying && a.spatialBlend==1f);
                vision.Advance(true,.1f);
                Assert.IsTrue(Playing(Cue.WomanNpcSuspicion));
                voice.Gasp();
                Assert.IsFalse(Playing(Cue.WomanNpcSuspicion));
                Assert.IsTrue(Playing(Cue.WomanNpcGasp));
                voice.Hit();
                Assert.IsFalse(Playing(Cue.WomanNpcGasp));
                Assert.IsTrue(Playing(Cue.WomanHitGrunt));
            }
            foreach (string name in new[]{"CashierWoman","CustomerWomanA","CustomerWomanB","CustomerWomanC",
                "RoyaleAssociateWomanA","RoyaleAssociateWomanB"})
            {
                var actor=Object.Instantiate(Resources.Load<GameObject>(name));
                var reactions=actor.GetComponent<CashierReactions>();
                Assert.IsTrue(reactions.CarryPoint);
                var animator=actor.GetComponent<Animator>();
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                foreach (string state in new[]{"Idle","Walk","Happy","Gasp","Panic","Hide","OpenRegister","TransferLeft"})
                {
                    animator.Play("Base Layer."+state,0,.5f);
                    animator.Update(.01f);
                    Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer."+state),name+" "+state);
                }
                Check(reactions.Voice,actor.transform.Find("Torso/Head").gameObject);
                Object.Destroy(actor);
            }
            var root=new GameObject("Voice test");
            for(int i=0;i<2;i++)
            {
                var officer=new Store.Officer(root.transform,true,i,new ArrestMeter(2));
                Check(officer.Voice,officer.Head.GetChild(0).gameObject);
            }
            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator GunshotStaysAtMuzzleWhileNearMissTravelsPastListener()
        {
            if (Application.productName != "RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var listener=Object.FindAnyObjectByType<AudioListener>().transform;
            var ray=new Ray(listener.position+listener.right*.5f-listener.forward*10,listener.forward);
            var shot=SpatialSound.PlayAt(Cue.PistolShot,ray.origin);
            Assert.AreEqual(1f,shot.spatialBlend);
            Assert.AreEqual(24f,shot.maxDistance);
            var flyby=Store.FlyBy(ray,10,11);
            Assert.IsTrue(flyby.MoveNext());
            var whiz=System.Array.Find(Object.FindObjectsByType<AudioSource>(),s=>s.clip==Cue.BulletWhiz.Clip() && s.isPlaying);
            Assert.IsNotNull(whiz);
            Assert.AreEqual(1f,whiz.spatialBlend);
            Assert.AreEqual(1,whiz.clip.channels);
            Assert.Greater(listener.InverseTransformPoint(whiz.transform.position).x,0);
            whiz.time=.25f;
            Assert.IsFalse(flyby.MoveNext());
            Assert.Less(Vector3.Distance(ray.GetPoint(11),whiz.transform.position),.001f);
            Assert.AreEqual(ray.origin,shot.transform.position);
        }

        [UnityTest]
        public IEnumerator DamageAudioTracksQuartersPauseAndDeath()
        {
            if (Application.productName != "RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            Read<JobTravel>(game,"travel").Release();
            typeof(Robbery).GetMethod("OnApplicationFocus",Fields).Invoke(game,new object[]{true});
            void Mode(string value) => typeof(Robbery).GetMethod("SetMode",Fields).Invoke(game,
                new[] { System.Enum.Parse(Read<object>(game,"mode").GetType(),value) });
            void Hit(int amount) => game.TakeDamage(amount,Vector3.right);
            AudioSource Source(Cue cue) => System.Array.Find(game.GetComponents<AudioSource>(),s=>s.clip==cue.Clip());
            foreach (int threshold in new[] {150,100,50})
            {
                Hit(49);
                Assert.IsTrue(Source(Cue.PlayerImpact).isPlaying);
                Assert.IsFalse(Source(Cue.PlayerPain)?.isPlaying ?? false);
                Assert.IsNull(Source(Cue.PlayerHeartbeat));
                Hit(1);
                Assert.AreEqual(threshold,game.Health);
                Assert.IsTrue(Source(Cue.PlayerPain).isPlaying);
                Source(Cue.PlayerPain).Stop();
            }
            var beat=Source(Cue.PlayerHeartbeat);
            Assert.IsTrue(beat.loop && beat.isPlaying);
            Hit(1);
            Assert.AreEqual(1,System.Array.FindAll(game.GetComponents<AudioSource>(),s=>s.clip==beat.clip).Length);
            Mode("Pause");
            Assert.IsFalse(beat.isPlaying);
            Mode("Playing");
            Assert.IsTrue(beat.isPlaying);
            Hit(49);
            Assert.IsFalse(beat.isPlaying);
            Assert.IsFalse(Source(Cue.PlayerPain).isPlaying);
            Assert.IsFalse(Source(Cue.PlayerImpact).isPlaying);
            Assert.IsTrue(Source(Cue.ExitEmpty).isPlaying);
        }

        [UnityTest]
        public IEnumerator BulletHitsPlayOneSpatialRecordingAtTheContactPoint()
        {
            if (Application.productName != "RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Garage");
            var target=GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.transform.position=new Vector3(0,50,0);
            Physics.SyncTransforms();
            var ray=new Ray(target.transform.position-Vector3.forward*2, Vector3.forward);
            Assert.IsTrue(target.GetComponent<Collider>().Raycast(ray,out var hit,3f));
            foreach (var (name,clip,seconds) in new[] {
                ("Window","ImpactGlass",1.835f), ("Shutter","ImpactMetal",.706f),
                ("Counter","ImpactWood",1.375f), ("Wall","ImpactConcrete",.128f) })
            {
                target.name=name;
                BulletImpacts.Hit(target,hit);
                var sources=System.Array.FindAll(Object.FindObjectsByType<AudioSource>(),
                    a=>a.isPlaying && a.clip && a.clip.name==clip);
                Assert.AreEqual(1,sources.Length,clip);
                var source=sources[0];
                Assert.AreEqual(hit.point,source.transform.position);
                Assert.AreEqual(seconds,source.clip.length,.002f);
                Assert.AreEqual(1f,source.pitch);
                Assert.AreEqual(1f,source.spatialBlend);
                Assert.IsFalse(source.loop);
                Assert.AreEqual(SpatialSound.Effects*CombatSounds.Surface(BulletImpacts.Classify(name)).Gain(),
                    source.volume,.001f);
            }
            Object.Destroy(target);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EmptyTriggerClicksOnceAndHeldFireStaysSilent()
        {
            if (Application.productName != "RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            var view=Object.FindAnyObjectByType<WeaponView>();
            var ammo=Read<PistolAmmo>(Object.FindAnyObjectByType<Robbery>(),"ammo");
            while (ammo.Fire()) { }
            int remaining=ammo.Total;
            typeof(WeaponView).GetMethod("Select",Fields).Invoke(view,new object[]{WeaponType.Pistol});
            Assert.IsFalse(view.Attack(false));
            var click=Read<AudioSource>(view,"dryFire");
            Assert.AreEqual("PistolDryFire",click.clip.name);
            Assert.AreEqual(0f,click.spatialBlend);
            Assert.IsTrue(click.isPlaying);
            click.Stop();
            Assert.IsFalse(view.TryFire());
            Assert.IsFalse(click.isPlaying);
            Assert.AreEqual(remaining,ammo.Total);
            Assert.IsFalse(Read<bool>(view,"firing"));
        }

        [UnityTest]
        public IEnumerator OfficerHitsDistinguishLiveFleshKillAndRagdoll()
        {
            if (Application.productName != "RobAndRepeatRegression") Assert.Ignore("Use make test-play for isolated saves.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop = Object.FindAnyObjectByType<Store>();
            var team = Read<System.Array>(shop, "patrol");
            var cop = team.GetValue(0);
            string gruntName=shop.patrol[0].Female ? "WomanHitGrunt" : "HitGrunt";
            var pivot = Read<Transform>(cop, "Pivot");
            pivot.gameObject.SetActive(true);
            pivot.SetPositionAndRotation(new Vector3(1, 0, -9), Quaternion.identity);
            Physics.SyncTransforms();
            var center = Read<Transform>(cop, "Torso").GetComponent<Renderer>().bounds.center;
            var ray = new Ray(center + Vector3.forward, Vector3.back);
            AudioSource Playing(string clip) => System.Array.Find(Object.FindObjectsByType<AudioSource>(),
                source => source.isPlaying && source.clip && source.clip.name == clip);
            Assert.IsTrue(shop.Strike(ray, StrikeKind.Stab, out _));
            Assert.IsNotNull(Playing(gruntName));
            Assert.IsNull(Playing("MeleeContact"));
            Assert.AreEqual(1f, Playing("KnifeHit").spatialBlend);
            Playing("KnifeHit").Stop();
            Assert.IsTrue(shop.Strike(ray, StrikeKind.Stab, out _));
            Assert.IsNotNull(Playing("BackstabKill"));
            Assert.IsNull(Playing("KnifeHit"));
            Playing("BackstabKill").Stop();
            Playing(gruntName).Stop();
            Assert.IsTrue(shop.Strike(ray, StrikeKind.Swing, out _));
            Assert.IsNotNull(Playing("KnifeHit"));
            Assert.IsNull(Playing(gruntName));
            Assert.IsNull(Playing("BackstabKill"));
            Assert.IsNull(Playing("MeleeContact"));

            var second = Read<Transform>(team.GetValue(1), "Pivot");
            second.gameObject.SetActive(true);
            second.SetPositionAndRotation(new Vector3(-.5f, 0, -9), Quaternion.identity);
            Physics.SyncTransforms();
            var headshot = new Ray(second.position + Vector3.up * 1.84f + Vector3.forward, Vector3.back);
            Assert.IsTrue(shop.Strike(headshot, StrikeKind.Bullet, out _));
            Assert.AreEqual(0f, Playing("GunKill").spatialBlend);
        }

        [UnityTest]
        public IEnumerator GarageStashAndBackpackShareOneWorkingChannel()
        {
            if (Application.productName != "RobAndRepeatRegression") Assert.Ignore("Use make test-play for isolated saves.");
            yield return SceneManager.LoadSceneAsync("Garage");
            yield return null;
            var game = Object.FindAnyObjectByType<Robbery>();
            var stash = Read<object>(game, "stash");
            var actions = Read<object>(game, "inventoryActions");
            Assert.IsNotNull(actions);
            Assert.AreSame(actions, Read<object>(stash, "actions"));
            var channel = Read<AudioSource>(game, "pickupSound");
            var bag = new Backpack();
            bag.Pack();
            bool Move(Vector2Int cell) => (bool)actions.GetType().GetMethod("Place", Fields)
                .Invoke(actions, new object[] { bag, 0, bag, cell, false });
            Assert.IsTrue(Move(bag[0].position));
            Assert.IsFalse(channel.isPlaying);
            Assert.IsTrue(Move(new Vector2Int(0, 1)));
            Assert.AreEqual(0f, channel.spatialBlend);
            Assert.IsTrue(channel.isPlaying);
            channel.Stop();
            var ammoPack=GameSaveData.NewCareer().inventory.pack;
            bool Separate(int index) => ((IInventoryActions)actions).Separate(ammoPack,index);
            Assert.IsFalse(Separate(0));
            Assert.IsFalse(channel.isPlaying);
            Assert.IsTrue(Separate(3));
            // PlayOneShot does not assign AudioSource.clip. The resolver is checked in Edit Mode.
            Assert.AreEqual(0f,channel.spatialBlend);
            Assert.IsTrue(channel.isPlaying);
            Assert.AreEqual("GarageMusic", Read<AudioSource>(game, "shopMusic").clip.name);
        }

        [UnityTest]
        public IEnumerator ShopSourcesFollowActorsAndRegisterMovement()
        {
            if (Application.productName != "RobAndRepeatRegression") Assert.Ignore("Use make test-play for isolated saves.");
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var shop = Object.FindAnyObjectByType<Store>();
            var register = Read<AudioSource>(shop, "registerSound");
            Assert.AreEqual("RegisterOpen", register.clip.name);
            Assert.AreEqual(1f, register.spatialBlend);
            shop.UpdateDrawer(true, 0, .05f);
            Assert.IsTrue(register.isPlaying);
            register.Stop();
            shop.UpdateDrawer(true, 0, .05f);
            Assert.IsFalse(register.isPlaying);
            var people = Object.FindObjectsByType<CashierReactions>();
            Assert.GreaterOrEqual(people.Length, 2);
            foreach (var person in people)
            {
                var head = person.transform.Find("Torso/Head");
                string prefix=person.name.Contains("Woman") ? "Woman" : "";
                var grunt = System.Array.Find(head.GetComponents<AudioSource>(), s => s.clip && s.clip.name == prefix+"HitGrunt");
                Assert.IsNotNull(grunt);
                Assert.AreEqual(1f, grunt.spatialBlend);
                Assert.AreEqual(8f, grunt.maxDistance);
                person.Threaten(direct: true);
                Assert.IsTrue(System.Array.Exists(head.GetComponents<AudioSource>(), s => s.clip && s.clip.name == prefix+"NpcGasp" && s.isPlaying));
            }
            foreach (var cop in Read<System.Array>(shop, "patrol"))
            {
                var head = Read<Transform>(cop, "Head");
                string prefix=Read<bool>(cop,"Female") ? "Woman" : "";
                var sources = head.GetComponentsInChildren<AudioSource>(true);
                Assert.IsTrue(System.Array.Exists(sources, s => s.clip && s.clip.name == prefix+"HitGrunt" && s.spatialBlend == 1f));
                Assert.IsTrue(System.Array.Exists(sources, s => s.clip && s.clip.name == prefix+"NpcSuspicion"));
            }
        }
    }
}
