using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace RobAndRepeat.Tests
{
    public class PocketTests
    {
        GameSession.Job previous;
        Store shop;
        Robbery game;
        CharacterController player;
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        T Read<T>(string field) => (T)typeof(Robbery).GetField(field,Private).GetValue(game);

        [UnitySetUp]
        public IEnumerator Load()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            previous=GameSession.Selected;
            GameSession.Selected=GameSession.Job.Royale;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            shop=Object.FindAnyObjectByType<Store>();
            game=shop.GetComponent<Robbery>();
            player=shop.GetComponentInParent<CharacterController>();
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator CalmAssociatesCustomersAndSecurityCanRespondToCompliments()
        {
            foreach(var witness in shop.Witnesses)
            {
                if(witness==null)continue;
                var animator=witness.Actor.GetComponent<Animator>();
                animator.Play("Base Layer.Idle",0,0);
                animator.Update(.02f);
                Assert.True(witness.CanCompliment,witness.Actor.name);
                witness.Compliment();
                animator.Update(.18f);
                Assert.True(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Happy"));
                Assert.False(witness.CanCompliment);
            }
            Assert.True(shop.Security.CanCompliment);
            shop.Security.Compliment();
            Assert.Greater(shop.Security.Greeting,0);
            Assert.False(shop.Security.CanCompliment);
            yield return null;
        }

        [Test]
        public void CrossingCiviliansDoNotHideMarkersButWallsBehindThemDo()
        {
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var origin=Vector3.up*20;
                var target=origin+Vector3.forward*6;
                wall.transform.position=origin+Vector3.forward*4;
                foreach (var index in new[]{0,2})
                {
                    var body=shop.Witnesses[index].Body;
                    body.transform.position+=origin+Vector3.forward*2-body.bounds.center;
                    Physics.SyncTransforms();
                    Assert.True(body.bounds.Contains(origin+Vector3.forward*2));
                    wall.SetActive(false);
                    Assert.True(shop.MarkerSight(origin,target));
                    wall.SetActive(true);
                    Physics.SyncTransforms();
                    Assert.False(shop.MarkerSight(origin,target));
                }
            }
            finally { Object.Destroy(wall); }
        }

        [TearDown]
        public void Restore()
        {
            GameSession.Selected=previous;
            Time.timeScale=1;
        }

        static void CheckStorePockets(Store store)
        {
            var people=store.Witnesses;
            var cast=typeof(Store).GetField("cast",Private);
            var stock=typeof(Store).GetMethod("StockPockets",Private);
            var original=cast.GetValue(store);
            var loaded=System.Array.ConvertAll(people,w=>w.Inventory);
            // Cash and holder indices recorded before removing the customer grant.
            // Seed the real roster at the stocking boundary, after the actor rolls.
            void Check(int seed,int[] cash,int key=-1,int card=-1)
            {
                var rng=new System.Random(seed);
                cast.SetValue(store,rng);
                stock.Invoke(store,null);
                Assert.AreEqual(cash.Length,people.Length);
                var stream=new System.Random(seed);
                for(int i=0;i<people.Length;i++)
                {
                    var role=store.Royale && i<2 ? CivilianRole.Associate :
                        i==0 ? CivilianRole.Cashier : CivilianRole.Shopper;
                    var grid=people[i].Inventory.Grid;
                    string context=$"{GameSession.Selected} {role} {i}, seed {seed}";
                    Assert.AreEqual(role,people[i].Mind.Role,context);
                    Assert.Zero(grid.PickCount,context);
                    Assert.AreEqual(cash[i],grid.ItemAt(0).Cash,context);
                    Assert.AreEqual(i==key ? 1 : 0,grid.UnitsOf(ItemDefinition.StaffKey),context);
                    Assert.AreEqual(i==card ? 1 : 0,grid.UnitsOf(ItemDefinition.StaffCard),context);
                    Assert.AreEqual(1+(i==key ? 1 : 0)+(i==card ? 1 : 0),grid.Count,context);
                    stream.Next(); // Cash
                    if(role==CivilianRole.Shopper)stream.Next();
                }
                if(store.Royale) { stream.Next(); stream.Next(); } // Key and card
                Assert.AreEqual(stream.Next(),rng.Next(),"Next cast draw, seed "+seed);
            }
            try
            {
                if(store.Royale)
                {
                    Check(3,new[]{50,100,100,100,50},0,0);
                    Check(45,new[]{50,50,50,100,50},1,1);
                    Check(17,new[]{100,100,100,100,100},0,1);
                    Check(0,new[]{100,100,100,50,100},1,0);
                    Assert.AreEqual(50,store.Security.Inventory.Grid.ItemAt(0).Cash);
                    Assert.Zero(store.Security.Inventory.Grid.PickCount);
                }
                else if(store.Market)
                {
                    Check(2,new[]{100,50,100,50});
                    Check(32,new[]{50,50,50,100});
                }
                else Check(2,new[]{100,50,100});
            }
            finally
            {
                cast.SetValue(store,original);
                for(int i=0;i<people.Length;i++)people[i].Inventory=loaded[i];
            }
            foreach(var inventory in loaded) Assert.Zero(inventory.Grid.PickCount,"Initial spawn");
        }

        [UnityTest]
        public IEnumerator StandaloneAndDistrictPocketsKeepSeededCashAndStaffAccessWithoutLockpicks()
        {
            CheckStorePockets(shop);
            foreach(var job in new[]{GameSession.Job.Corner,GameSession.Job.Market,GameSession.Job.MissionBend})
            {
                GameSession.Selected=job;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var stores=Object.FindObjectsByType<Store>();
                Assert.AreEqual(job==GameSession.Job.MissionBend ? 3 : 1,stores.Length);
                foreach(var store in stores) CheckStorePockets(store);
            }
        }

        [UnityTest]
        public IEnumerator DistrictReentryKeepsSearchedPocketsAndRetryRestocksThem()
        {
            GameSession.Selected=GameSession.Job.MissionBend;
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var city=Object.FindAnyObjectByType<MissionBend>();
            var grid=city.Active.Witnesses[1].Inventory.Grid;
            Assert.True(grid.QuickTransfer(0,new Backpack()));
            Assert.Zero(grid.Count);
            var body=city.GetComponentInParent<CharacterController>();
            foreach(var site in new[]{"market","jewelry","bank","corner"})
            {
                body.enabled=false;
                body.transform.position=city.DebugPoint(site,out float yaw);
                body.enabled=true;
                city.Approach(body,ref yaw);
                Assert.AreEqual(site=="bank",city.Active.AtBank);
                Assert.AreEqual(site=="jewelry",city.Active.Royale);
                Assert.AreEqual(site=="market" || site=="jewelry",city.Active.Market);
                if(site!="bank")continue;
                foreach(var w in city.Active.Witnesses)
                {
                    if(!w.Bank)continue;
                    Assert.Zero(w.Inventory.Grid.PickCount);
                    Assert.AreEqual(50,w.Inventory.Grid.ItemAt(0).Cash);
                    Assert.AreEqual(w.BankGuard ? 1 : 0,w.Inventory.Grid.UnitsOf(ItemDefinition.Pistol));
                }
            }
            Assert.AreSame(grid,city.Active.Witnesses[1].Inventory.Grid);
            Assert.Zero(grid.Count);
            yield return SceneManager.LoadSceneAsync("Prototype");
            yield return null;
            var retry=Object.FindAnyObjectByType<MissionBend>().Active.Witnesses[1].Inventory.Grid;
            Assert.AreNotSame(grid,retry);
            Assert.Zero(retry.PickCount);
            Assert.True(retry.ItemAt(0).IsCash);
        }

        [Test]
        public void EmployeeKeysTransferAndUnlockOnlyMatchingLocks()
        {
            var pack=new Backpack();
            var door=new Ray(new Vector3(6.07f,1,4.5f),Vector3.forward);
            var safe=new Ray(new Vector3(7.12f,.76f,9.1f),Vector3.forward);
            Store.OfficeTarget Use(Ray ray) => shop.UpdateOffice(ray,true,0,player,false,pack);
            Assert.AreEqual(Store.OfficeTarget.PickDoor,Use(door));
            Assert.AreEqual(Store.OfficeTarget.PickSafe,Use(safe));
            foreach (string id in new[]{ItemDefinition.StaffKey,ItemDefinition.StaffCard})
            {
                int found=0;
                foreach (var w in shop.Witnesses)
                {
                    var grid=w.Inventory.Grid;
                    int i=grid.SmallestStack(id);
                    if (i<0) continue;
                    Assert.True(w.Mind.Staff);
                    var item=grid.ItemAt(i);
                    Assert.True(grid.QuickTransfer(i,pack));
                    Assert.AreSame(item,pack.ItemAt(pack.SmallestStack(id)));
                    Assert.AreEqual(-1,grid.SmallestStack(id));
                    Assert.True(Resources.Load<Texture2D>("JobUI/"+item.AccessModel));
                    Assert.True(Resources.Load<GameObject>(item.AccessModel));
                    found++;
                }
                Assert.AreEqual(1,found);
                if (id==ItemDefinition.StaffKey)
                {
                    Assert.AreEqual(Store.OfficeTarget.PickSafe,Use(safe));
                    Assert.AreEqual(Store.OfficeTarget.CloseDoor,Use(door));
                }
            }
            int ReadersPlaying() => System.Array.FindAll(Object.FindObjectsByType<AudioSource>(),
                a=>a.clip==Cue.KeycardAccess.Clip() && a.isPlaying && a.spatialBlend==1f && !a.loop).Length;
            Assert.AreEqual(0,ReadersPlaying());
            Assert.AreEqual(Store.OfficeTarget.CloseSafe,Use(safe));
            Assert.AreEqual(1,ReadersPlaying());
            var opening=(AudioSource)typeof(Store).GetField("safeDoorSound",Private).GetValue(shop);
            Assert.AreSame(Cue.SafeDoorOpen.Clip(),opening.clip);
            Assert.True(opening.isPlaying);
            Assert.AreEqual(Store.OfficeTarget.OpenSafe,Use(safe));
            Assert.AreEqual(Store.OfficeTarget.CloseSafe,Use(safe));
            Assert.AreEqual(1,ReadersPlaying());
            Assert.AreEqual(2,pack.Count);
            var save=GameSaveData.NewCareer();
            Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.Change)));
            string uuid=pack.ItemAt(2).uuid;
            save.CompleteJob(JobOutcome.Escaped,pack,save.equippedMagazine);
            var restored=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(save));
            Assert.True(SaveValidator.Valid(restored));
            Assert.AreEqual(1,restored.inventory.pack.Count);
            Assert.AreEqual(uuid,restored.inventory.pack.ItemAt(0).uuid);
        }

        [Test]
        public void TargetRequiresRearAndVisibilityThenLootReplacesThreaten()
        {
            var w=shop.Witnesses[2];
            var point=new Vector3(0,8,0);
            w.Pivot.SetPositionAndRotation(point,Quaternion.identity);
            player.enabled=false;
            player.transform.position=point+Vector3.forward;
            game.transform.position=point+Vector3.forward+Vector3.up*1.2f;
            game.transform.LookAt(point+Vector3.up);
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            Physics.SyncTransforms();
            Assert.False(Store.CanPickpocket(w,point-Vector3.forward+Vector3.up));
            game.Tick(.02f,false,false);
            Assert.AreSame(w.Inventory,Read<Pockets>("pocketTarget"));
            Assert.True(Read<bool>("stealing"));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position=point+Vector3.forward*.59f+Vector3.up;
            wall.transform.localScale=new Vector3(2,2,.05f);
            Physics.SyncTransforms();
            game.Tick(.02f,false,false,true);
            Assert.IsNull(Read<Pockets>("pocketTarget"));
            wall.SetActive(false);
            w.TakeCover();
            Physics.SyncTransforms();
            game.transform.LookAt(w.Body.bounds.center);
            game.Tick(.02f,false,false,true);
            Assert.AreSame(w.Inventory,Read<Pockets>("pocketTarget"));
            Assert.False(Read<bool>("stealing"));
            Assert.False(Read<bool>("canThreaten"));
            Assert.True(Read<StashScreen>("stash").Open);
            Assert.AreEqual(0,Time.timeScale);
        }

        [Test]
        public void FallenOfficerKeepsTheSameLootAcrossWavesAndCannotBeSearchedThroughCover()
        {
            var cop=shop.patrol[0];
            cop.Spawn(new Vector3(0,8,2),true);
            cop.Health.Hit(StrikeKind.Bullet,false,true);
            cop.Body.enabled=false;
            var center=cop.Torso.GetComponent<MeshRenderer>().bounds.center;
            var ray=new Ray(center-Vector3.forward,Vector3.forward);
            Assert.IsNull(shop.FallenPockets(ray,.1f));
            Assert.AreSame(cop.Inventory,shop.FallenPockets(ray,2));
            var pack=new Backpack();
            Assert.True(cop.Inventory.Grid.QuickTransfer(0,pack));
            Assert.True(pack.ItemAt(0).IsBullet);
            typeof(Store).GetMethod("ReplaceWave",Private).Invoke(shop,new object[]{2});
            Assert.AreSame(cop.Inventory,shop.FallenPockets(ray,2));
            Assert.AreEqual(0,cop.Inventory.Grid.Count);
        }

        [UnityTest]
        public IEnumerator BladeArmHitStopsGuardAndDetachesOnLethalRepeat()
        {
            var guard=shop.Security;
            guard.Pivot.position=new Vector3(4,8,0);
            Physics.SyncTransforms();
            Assert.True(shop.Taser.Begin(Store.SecuritySlot,player.transform.position));
            var arm=guard.Limbs[2];
            var point=arm.GetComponent<MeshRenderer>().bounds.center;
            var ray=new Ray(point-guard.Pivot.forward*.4f,guard.Pivot.forward);
            Assert.True(shop.Strike(ray,StrikeKind.Swing,out _));
            Assert.True(guard.Health.Disarmed);
            Assert.AreEqual(-1,shop.Taser.Owner);
            Assert.False(guard.Weapon.gameObject.activeSelf);
            guard.EquipPistol(false);
            Assert.False(guard.Weapon.gameObject.activeSelf);
            for (int i=0;i<2 && !guard.Health.Dead;i++)
                Assert.True(shop.Strike(ray,StrikeKind.Swing,out _));
            Assert.True(guard.Health.Dead);
            var body=guard.Inventory.Body;
            Assert.True(body);
            Assert.True(body.Detached);
            yield return null;
            Assert.False(body.Detached.GetComponent<CharacterJoint>());
            Assert.True(body.Detached.GetComponent<Collider>());
        }

        [UnityTest]
        public IEnumerator BloodSettlesWithoutAdditionalDamage()
        {
            var w=shop.Witnesses[1];
            w.Pivot.position=new Vector3(0,0,-3);
            Physics.SyncTransforms();
            var arm=w.Limbs[3];
            var point=arm.GetComponent<MeshRenderer>().bounds.center;
            Assert.True(shop.Strike(new Ray(point-arm.forward*.35f,arm.forward),StrikeKind.Bullet,out _));
            Assert.True(w.Health.Disarmed);
            Assert.AreEqual(4,w.Health.Remaining);
            var fx=Object.FindAnyObjectByType<BloodEffects>();
            Assert.True(fx);
            yield return new WaitForSecondsRealtime(.1f);
            Assert.AreEqual(4,w.Health.Remaining);
            Assert.True(fx.transform.Find("Blood stains").GetComponent<MeshFilter>().sharedMesh.vertexCount>0);
        }

        [UnityTest]
        public IEnumerator FullSpillsMoreThanBloodOnlyAndRepeatedHitsSettle()
        {
            int original=DisplaySettings.Gore;
            var floor=new GameObject("Blood test floor");
            floor.transform.position=Vector3.up*50;
            floor.AddComponent<BoxCollider>().size=new Vector3(20,1,20);
            Physics.SyncTransforms();
            var fx=floor.AddComponent<BloodEffects>();
            var mesh=floor.transform.Find("Blood stains").GetComponent<MeshFilter>().sharedMesh;
            void Hit() => fx.Spill(shop,Vector3.up*52,Vector3.forward,null);
            try
            {
                DisplaySettings.Change(4,1-original);
                Hit();
                yield return null;
                int light=mesh.vertexCount;
                Assert.AreEqual(15*8,light);
                DisplaySettings.Change(4,1);
                Hit();
                yield return null;
                Assert.Greater(mesh.vertexCount,2*light);
                for (int wave=0;wave<4;wave++)
                {
                    for (int i=0;i<10;i++) Hit();
                    yield return new WaitForSeconds(1);
                    Assert.LessOrEqual(mesh.vertexCount,5200);
                    Assert.LessOrEqual(mesh.GetIndexCount(0),14400);
                }
                yield return new WaitForSeconds(7);
                Assert.False(fx.enabled);
                Assert.Greater(mesh.vertexCount,0);
                Hit();
                Assert.True(fx.enabled);
            }
            finally
            {
                DisplaySettings.Change(4,original-DisplaySettings.Gore);
                Object.Destroy(floor);
            }
            yield return null;
            yield return null;
            Assert.False(mesh);
        }

        [Test]
        public void PistolHeadshotBurstsWithoutDroppingAnIntactHead()
        {
            var cop=shop.patrol[0];
            cop.Spawn(new Vector3(8,8,0),true);
            Physics.SyncTransforms();
            var head=cop.Head.GetChild(0).GetComponent<MeshRenderer>();
            Assert.True(shop.Strike(new Ray(head.bounds.center+Vector3.up,Vector3.down),StrikeKind.Bullet,out _));
            Assert.True(cop.Health.Dead);
            Assert.False(cop.Inventory.Body.Detached);
            Assert.True(cop.Inventory.Body.BurstOrigin.HasValue);
            var sections=cop.Inventory.Body.GetComponent<HeadSections>();
            Assert.AreSame(sections.Retained,head.GetComponent<MeshFilter>().sharedMesh);
            Assert.True(head.enabled);
        }

        [TestCase("CashierActor")]
        [TestCase("CashierWoman")]
        [TestCase("CustomerWomanA")]
        [TestCase("CustomerWomanB")]
        [TestCase("CustomerWomanC")]
        [TestCase("RoyaleAssociateA")]
        [TestCase("RoyaleAssociateB")]
        [TestCase("RoyaleAssociateWomanA")]
        [TestCase("RoyaleAssociateWomanB")]
        [TestCase("PatrolOfficer")]
        [TestCase("PatrolOfficerWoman")]
        public void PistolSectionsPreserveAllHeadVariants(string model)
        {
            var actor=Object.Instantiate(Resources.Load<GameObject>(model));
            try
            {
                int count=0;
                foreach (var renderer in actor.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.name!="Head" && renderer.name!="HeadA" && renderer.name!="HeadB") continue;
                    var owner=new GameObject("Section test");
                    owner.transform.SetParent(actor.transform,false);
                    var source=renderer.GetComponent<MeshFilter>().sharedMesh;
                    var sections=owner.AddComponent<HeadSections>();
                    sections.Break(renderer.transform,Vector3.forward,player,owner.transform);
                    Assert.AreNotSame(source,sections.Retained);
                    Assert.Greater(sections.Retained.vertexCount,0);
                    Assert.AreEqual(2,owner.GetComponentsInChildren<Rigidbody>().Length);
                    foreach (var part in owner.GetComponentsInChildren<Rigidbody>())
                        Assert.Greater(part.GetComponent<MeshFilter>().sharedMesh.vertexCount,0);
                    count++;
                }
                Assert.AreEqual(model.StartsWith("Patrol") ? 2 : 1,count);
            }
            finally { Object.Destroy(actor); }
        }

        [TestCase(StrikeKind.Swing)]
        [TestCase(StrikeKind.Stab)]
        public void KnifeKeepsHeadWhole(StrikeKind kind)
        {
            var cop=shop.patrol[0];
            cop.Spawn(new Vector3(8,8,0),true);
            Physics.SyncTransforms();
            var head=cop.Head.GetChild(0).GetComponent<MeshRenderer>();
            var source=head.GetComponent<MeshFilter>().sharedMesh;
            var ray=new Ray(head.bounds.center+Vector3.up,Vector3.down);
            for (int i=0;i<3 && !cop.Health.Dead;i++) Assert.True(shop.Strike(ray,kind,out _));
            Assert.True(cop.Health.Dead);
            Assert.True(cop.Inventory.Body.Detached);
            Assert.False(cop.Inventory.Body.BurstOrigin.HasValue);
            Assert.AreSame(source,head.GetComponent<MeshFilter>().sharedMesh);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void GoreOnlyChangesPresentation(int level)
        {
            int original=DisplaySettings.Gore;
            try
            {
                DisplaySettings.Change(4,level-original);
                var officer=shop.patrol[0];
                officer.Spawn(new Vector3(8,8,0),true);
                officer.EquipPistol(true);
                officer.Gun.Advance(.05f,true);
                Assert.True(officer.Gun.Tracking);
                Physics.SyncTransforms();
                var part=officer.Limbs[6];
                var center=part.GetComponent<MeshRenderer>().bounds.center;
                var ray=new Ray(center+officer.Pivot.forward*.4f,-officer.Pivot.forward);
                Assert.True(shop.Strike(ray,StrikeKind.Swing,out _));
                Assert.True(officer.Health.Disarmed);
                Assert.False(officer.Gun.Tracking);
                Assert.False(officer.Health.Incapacitated);
                Assert.True(shop.Strike(ray,StrikeKind.Swing,out _));
                Assert.False(officer.Health.Incapacitated);
                Assert.AreEqual(level!=2,part.GetComponent<MeshRenderer>().enabled);
                Assert.True(officer.Body.enabled);
                Assert.AreEqual(level!=0,Object.FindAnyObjectByType<BloodEffects>()!=null);
            }
            finally { DisplaySettings.Change(4,original-DisplaySettings.Gore); }
        }

        [Test]
        public void RepeatedLimbShotsSeparateBeforeDeathAcrossRoles()
        {
            var cop=shop.patrol[0];
            cop.Spawn(new Vector3(8,8,0),true);
            var guard=shop.Security;
            guard.Pivot.position=new Vector3(4,8,0);
            var customer=shop.Witnesses[2];
            var cashier=shop.Witnesses[0];
            cashier.Pivot.position=new Vector3(-4,8,0);
            customer.Pivot.position=new Vector3(0,8,0);
            Physics.SyncTransforms();

            void Check(ActorHealth health,Transform limb,Collider movement,Pockets inventory)
            {
                var center=limb.GetComponent<MeshRenderer>().bounds.center;
                var ray=new Ray(center-limb.forward*.4f,limb.forward);
                Assert.True(shop.Strike(ray,StrikeKind.Bullet,out _),limb.name);
                Assert.True(limb.GetComponent<MeshRenderer>().enabled);
                Assert.True(shop.Strike(ray,StrikeKind.Bullet,out _),limb.name);
                Assert.AreEqual(2,health.Remaining);
                bool leg=health.Mobility<1;
                Assert.AreEqual(leg,health.KnockedOut);
                Assert.AreEqual(!leg,movement.enabled);
                if (leg) Assert.True(inventory.Body.Detached);
                else Assert.False(limb.GetComponent<MeshRenderer>().enabled,limb.name);
            }
            Check(customer.Health,customer.Actor.transform.Find("ShinL"),customer.Body,customer.Inventory);
            Check(cashier.Health,cashier.Actor.transform.Find("Torso/SleeveR"),cashier.Body,cashier.Inventory);
            Check(guard.Health,guard.Limbs[1],guard.Body,guard.Inventory);
            Check(cop.Health,cop.Limbs[6],cop.Body,cop.Inventory);
            Assert.True(guard.Health.Mobility<1 && cop.Health.Disarmed);
            var fallen=guard.Inventory.Body;
            var chest=guard.Torso.GetComponent<MeshRenderer>().bounds.center;
            Assert.True(shop.Strike(new Ray(chest+guard.Pivot.forward*.4f,-guard.Pivot.forward),
                StrikeKind.Bullet,out _));
            Assert.True(guard.Health.Dead);
            Assert.AreSame(fallen,guard.Inventory.Body);
            Assert.AreEqual(1,guard.Pivot.GetComponents<CashierRagdoll>().Length);
        }

        [Test]
        public void RearBashChecksFacingReachObstaclesAndOriginalTarget()
        {
            var cop=shop.Security;
            cop.Pivot.SetPositionAndRotation(new Vector3(0,8,0),Quaternion.identity);
            Physics.SyncTransforms();
            var center=cop.Body.bounds.center;
            var rear=new Ray(center-Vector3.forward,Vector3.forward);
            Assert.False(shop.Bash(new Ray(center+Vector3.forward,Vector3.back),cop.Body));
            Assert.False(shop.Bash(new Ray(center-Vector3.forward*3,Vector3.forward),cop.Body));
            Assert.False(shop.Bash(rear,shop.Witnesses[0].Body));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position=center-Vector3.forward*.7f;
            wall.transform.localScale=new Vector3(2,2,.05f);
            Physics.SyncTransforms();
            Assert.False(shop.Bash(rear,cop.Body));
            wall.SetActive(false);
            Assert.True(shop.Bash(rear,cop.Body));
            Assert.True(cop.Health.KnockedOut);
            Assert.False(cop.Ready);
            Assert.False(shop.Bash(rear,cop.Body));
        }

        [TestCase(false,false)]
        [TestCase(true,false)]
        [TestCase(false,true)]
        public void DownedWitnessStillRequiresRearButCanBePanicked(bool sheltering,bool restrained)
        {
            var w=shop.Witnesses[2];
            w.Pivot.SetPositionAndRotation(new Vector3(0,8,0),Quaternion.identity);
            w.Alarm();
            Physics.SyncTransforms();
            Ray Rear() => new Ray(w.Body.bounds.center+Vector3.forward,Vector3.back);
            Assert.False(shop.Bash(Rear(),w.Body),"Alert standing witness");
            w.Surrender(0);
            if (sheltering) w.TakeCover(true);
            if (restrained)
            {
                var bag=new Backpack();
                Assert.True(bag.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
                Assert.True(w.Restrain(bag));
            }
            Physics.SyncTransforms();
            Assert.True(w.Down && w.Call.Panicked);
            Assert.False(shop.Bash(new Ray(w.Body.bounds.center-Vector3.forward,Vector3.forward),w.Body));
            Assert.True(shop.Bash(Rear(),w.Body));
            Assert.True(w.Health.KnockedOut && !w.Health.Dead);
            Assert.False(w.Body.enabled);
        }

        [Test]
        public void AlertDuringWindupCancelsContactForGuardAndCop()
        {
            var cop=shop.patrol[0];
            cop.Spawn(new Vector3(0,8,0),true);
            shop.Security.Pivot.position=new Vector3(5,8,0);
            foreach (var target in new[]{shop.Security,cop})
            {
                target.Pivot.rotation=Quaternion.identity;
                Physics.SyncTransforms();
                var ray=new Ray(target.Body.bounds.center-Vector3.forward,Vector3.forward);
                Assert.True(Physics.Raycast(ray,out var hit,2f));
                Assert.True(shop.RearTarget(hit,ray.origin));
                target.Vision.Confirm(1);
                Assert.False(shop.Bash(ray,target.Body));
                Assert.False(target.Health.Incapacitated);
            }
        }

        [Test]
        public void GStartsTheBashAndPauseCancelsBeforeImpact()
        {
            var previousBackground=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var previousEditor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                var w=shop.Witnesses[2];
                var point=new Vector3(0,8,0);
                w.Pivot.SetPositionAndRotation(point,Quaternion.identity);
                player.enabled=false;
                player.transform.position=point+Vector3.forward;
                var floor=new GameObject("Blood test floor");
                floor.transform.position=point-Vector3.up*.5f;
                floor.transform.localScale=new Vector3(5,1,5);
                player.enabled=true;
                game.transform.localPosition=Vector3.up*1.2f;
                typeof(Robbery).GetField("yaw",Private).SetValue(game,180f);
                typeof(Robbery).GetField("pitch",Private).SetValue(game,0f);
                typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
                Physics.SyncTransforms();
                void Press(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                    InputSystem.Update();
                    Assert.True(keyboard[key].wasPressedThisFrame,"No keyboard event for "+key);
                    typeof(Robbery).GetMethod("HandleInput",Private).Invoke(game,new object[]{keyboard,mouse});
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    InputSystem.Update();
                }
                Press(Key.G);
                Assert.True(Read<WeaponView>("weapons").Bashing,
                    $"origin={game.transform.position}, direction={game.transform.forward}, target={w.Body.bounds}, ready={Read<bool>("canBash")}");
                Press(Key.Escape);
                Assert.False(Read<WeaponView>("weapons").Bashing);
                Assert.False(w.Health.Incapacitated);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=previousEditor;
#endif
            }
        }

        [TestCase(WeaponType.Fists)]
        [TestCase(WeaponType.Knife)]
        [TestCase(WeaponType.Pistol)]
        public void RearActionAnimatesAndLeavesSearchableUnconsciousWitness(WeaponType weapon)
        {
            var w=shop.Witnesses[2];
            var point=new Vector3(0,8,0);
            w.Pivot.SetPositionAndRotation(point,Quaternion.identity);
            player.enabled=false;
            player.transform.position=point+Vector3.forward;
            game.transform.position=point+Vector3.forward+Vector3.up*1.2f;
            game.transform.LookAt(point+Vector3.up);
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            Physics.SyncTransforms();
            var view=Read<WeaponView>("weapons");
            typeof(WeaponView).GetMethod("Select",Private).Invoke(view,new object[]{weapon});
            for (int i=0;i<30 && !view.HandsFree;i++) view.AdvancePose(.02f);
            Assert.AreEqual(weapon,view.ThreatWeapon);
            int rounds=view.Ammo.Total;
            game.TickActions(.02f,false,false,false,true,true);
            Assert.True(view.Bashing);
            Assert.False(w.Health.Incapacitated);
            // Advance the weapon alone so navigation cannot turn the test target away.
            for (int i=0;i<30 && view.Bashing;i++) view.AdvancePose(.02f);
            Assert.AreEqual(rounds,view.Ammo.Total);
            Assert.AreEqual(weapon,view.ThreatWeapon);
            Assert.True(w.Health.KnockedOut);
            Assert.False(Read<WeaponView>("weapons").Bashing);
            Assert.True(w.Inventory.Body);
            Assert.False(w.Body.enabled);
        }

        [UnityTest]
        public IEnumerator DragMovesBothOutcomesAndReleasesWithoutChangingLoot()
        {
            game.enabled=false;
            player.enabled=false;
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            var floor=new GameObject("Blood test floor");
            floor.transform.position=new Vector3(0,7.5f,0);
            floor.AddComponent<BoxCollider>().size=new Vector3(20,1,20);
            foreach (bool knockout in new[]{true,false})
            {
                var cop=shop.patrol[knockout ? 0 : 1];
                var pos=new Vector3(knockout ? 0 : 5,8,0);
                cop.Spawn(pos,true);
                cop.Pivot.rotation=Quaternion.identity;
                var original=cop.Inventory.Grid.ItemAt(0);
                Physics.SyncTransforms();
                if (knockout) Assert.True(shop.Bash(new Ray(cop.Body.bounds.center-Vector3.forward,Vector3.forward),cop.Body));
                else Assert.True(shop.Strike(new Ray(cop.Head.GetChild(0).GetComponent<MeshRenderer>().bounds.center+
                    Vector3.up,Vector3.down),StrikeKind.Bullet,out _));
                Assert.AreEqual(knockout,cop.Health.KnockedOut);
                Assert.AreEqual(!knockout,cop.Health.Dead);
                yield return new WaitForSeconds(.85f);
                var body=cop.Inventory.Body;
                var start=body.Center;
                player.transform.SetPositionAndRotation(new Vector3(start.x,8,start.z-1),Quaternion.identity);
                game.transform.position=player.transform.position+Vector3.up*1.25f;
                game.transform.LookAt(start);
                Physics.SyncTransforms();
                Assert.AreEqual(knockout,game.SleepMarker(cop.Health,cop.Inventory,out _));
                game.transform.Rotate(0,180,0);
                Assert.False(game.SleepMarker(cop.Health,cop.Inventory,out _));
                game.transform.LookAt(start);
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position=(game.transform.position+start)*.5f;
                wall.transform.localScale=new Vector3(2,2,.06f);
                Physics.SyncTransforms();
                Assert.False(game.SleepMarker(cop.Health,cop.Inventory,out _));
                game.TickActions(.02f,false,false,false,true,true);
                Assert.IsNull(Read<CashierRagdoll>("dragBody"));
                wall.SetActive(false);
                game.TickActions(.02f,false,false,false,true,true);
                Assert.AreSame(body,Read<CashierRagdoll>("dragBody"));
                for (int i=0;i<35;i++)
                {
                    player.transform.position-=Vector3.forward*.03f;
                    typeof(Robbery).GetMethod("FixedUpdate",Private).Invoke(game,null);
                    yield return new WaitForFixedUpdate();
                }
                Assert.Less(body.Center.z,start.z-.45f);
                Assert.Greater(body.Center.y,7.95f);
                game.TickActions(.02f,false,false,false,false,false);
                Assert.IsNull(Read<CashierRagdoll>("dragBody"));
                Assert.AreSame(original,cop.Inventory.Grid.ItemAt(0));
                game.transform.LookAt(body.Center);
                game.TickActions(.02f,false,false,false,true,true);
                Assert.AreSame(body,Read<CashierRagdoll>("dragBody"));
                typeof(Robbery).GetMethod("OnApplicationFocus",Private).Invoke(game,new object[]{false});
                Assert.IsNull(Read<CashierRagdoll>("dragBody"));
                typeof(Robbery).GetMethod("OnApplicationFocus",Private).Invoke(game,new object[]{true});
            }
        }

        [Test]
        public void DiscoveryRequiresSightAndConfirmationAndDoesNotIdentifyThePlayer()
        {
            var clerk=shop.Witnesses[0];
            var victim=shop.Witnesses[2];
            clerk.Pivot.SetPositionAndRotation(new Vector3(0,8,0),Quaternion.identity);
            victim.Health.Hit(StrikeKind.Bash,true,false);
            victim.Body.enabled=false;
            victim.Pivot.position+=clerk.Head.position-Vector3.forward*3-victim.Head.position;
            var evidence=shop.RegisterBody(victim);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position=clerk.Head.position-Vector3.forward*1.5f;
            wall.transform.localScale=new Vector3(3,4,.1f);
            Physics.SyncTransforms();
            Assert.False(clerk.InspectBody(shop,2));
            wall.SetActive(false);
            Assert.True(clerk.InspectBody(shop,.2f));
            Assert.Greater(clerk.Vision.Suspicion,0);
            Assert.False(clerk.Call.Panicked);
            victim.Pivot.position+=Vector3.forward*6;
            Physics.SyncTransforms();
            clerk.InspectBody(shop,2);
            Assert.False(clerk.Call.Pending);
            Assert.Zero(clerk.Vision.Suspicion);
            victim.Pivot.position-=Vector3.forward*6;
            Physics.SyncTransforms();
            Assert.True(clerk.InspectBody(shop,4));
            Assert.AreEqual(Crime.Assault,clerk.Call.Known);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            Assert.False(clerk.Dialing);
            shop.AdvanceRemote(2);
            shop.AdvanceRemote(10);
            Assert.AreEqual(Crime.Assault,shop.Dispatch.Heat);
            Assert.False(shop.Dispatch.Pursued);
            Assert.False(evidence.Reportable);
            shop.Dispatch.Advance(11);
            shop.Dispatch.UpdatePursuit(false,false,false,60);
            var bystander=shop.Witnesses[1];
            bystander.Recognize(shop,evidence,evidence.Point);
            Assert.True(bystander.Call.Panicked);
            Assert.False(bystander.Call.Pending);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
        }

        [Test]
        public void GuardCanFindRestrainedWitnessWithoutSpottingThePlayer()
        {
            var guard=shop.Security;
            guard.Pivot.SetPositionAndRotation(new Vector3(0,8,0),Quaternion.identity);
            var victim=shop.Witnesses[2];
            var bag=new Backpack();
            Assert.True(bag.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
            victim.Surrender(0);
            Assert.True(victim.Restrain(bag));
            victim.Pivot.position+=guard.Eyes+guard.Head.forward*3-victim.Head.position;
            Physics.SyncTransforms();
            shop.ObserveWeapon(WeaponType.Fists,game.transform.position,.02f);
            Assert.True(shop.GuardCalling);
            Assert.True(victim.Evidence.Reportable);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            shop.AdvanceRemote(2);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
            shop.AdvanceRemote(1.2f);
            Assert.False(shop.GuardCalling);
            Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
            Assert.True(victim.Located);
            Assert.False(shop.GuardHostile || shop.Dispatch.Pursued);
            Assert.False(victim.Evidence.Reportable);
        }

        [Test]
        public void BodyReportCanBeInterruptedAndAnUnreportedDeathCannotRestartResolvedHeat()
        {
            var first=shop.Witnesses[0];
            var second=shop.Witnesses[1];
            var watcher=shop.Witnesses[2];
            first.Health.Hit(StrikeKind.Bash,true,false);
            second.Health.Hit(StrikeKind.Bullet,false,true);
            var ko=shop.RegisterBody(first);
            var death=shop.RegisterBody(second);
            watcher.Recognize(shop,ko,ko.Point);
            watcher.Surrender(0);
            Assert.False(watcher.AdvanceCall(shop,.2f));
            Assert.Null(ko.Incident);
            shop.ReportBody(ko,ko.Point);
            Assert.True(death.Reportable);
            shop.Dispatch.Advance(11);
            Assert.True(shop.Dispatch.UpdatePursuit(false,false,false,60));
            Assert.False(death.Reportable);
            shop.ReportBody(death,death.Point);
            Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
        }

        [Test]
        public void AccessDropsHavePhysicalMeshesAndKeepTheirIds()
        {
            foreach (string id in new[]{ItemDefinition.StaffKey,ItemDefinition.StaffCard})
            {
                var item=ItemInstance.Create(id);
                Assert.True(shop.Drop(player,item));
                var drop=Object.FindAnyObjectByType<DroppedItem>();
                Assert.AreSame(item,drop.Content);
                var sound=drop.GetComponent<AudioSource>();
                Assert.AreSame((id==ItemDefinition.StaffKey ? Cue.StaffKeyPickup : Cue.ItemPickup).Clip(),sound.clip);
                Assert.True(sound.isPlaying);
                Assert.False(sound.loop);
                Assert.AreEqual(1f,sound.spatialBlend);
                var bounds=drop.GetComponentInChildren<MeshRenderer>().bounds;
                Assert.That(bounds.size.magnitude,Is.InRange(.005f,.25f));
                var pack=new Backpack();
                Assert.True(pack.Receive(drop.Content));
                Assert.AreEqual(item.uuid,pack.ItemAt(0).uuid);
                drop.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator PickpocketOpensTheSharedGridAndTransfersOnlyTheSelectedItem()
        {
            var w=shop.Witnesses[0];
            var point=new Vector3(0,8,0);
            player.enabled=false;
            player.transform.position=point+Vector3.forward;
            game.transform.position=point+Vector3.forward+Vector3.up*1.2f;
            w.Pivot.SetPositionAndRotation(point,Quaternion.identity);
            game.transform.LookAt(point+Vector3.up);
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            Physics.SyncTransforms();
            game.Tick(.02f,false,false,true);
            var screen=Read<StashScreen>("stash");
            Assert.True(screen.Open);
            var grid=w.Inventory.Grid;
            int before=grid.Count;
            Assert.True(Read<bool>("stealing"));
            yield return null;
            yield return null;
            int cash=Read<Backpack>("bag").Value+grid.ItemAt(0).Cash;
            var background=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            void InputAt(KeyboardState keys,MouseState buttons,Vector2 position)
            {
                InputSystem.QueueStateEvent(keyboard,keys);
                InputSystem.QueueStateEvent(mouse,buttons);
                InputSystem.Update();
                screen.Tick(keyboard,mouse,position);
            }
            try
            {
                var shift=new KeyboardState(Key.LeftShift);
                var first=new Vector2(26,-138);
                var left=new MouseState().WithButton(MouseButton.Left);
                var original=grid.ItemAt(0);
                InputAt(shift,left,first);
                InputAt(new KeyboardState(Key.Escape),left,first);
                InputAt(default,default,first);
                Assert.True(screen.Open);
                Assert.AreSame(original,grid.ItemAt(0),"Cancelled transfer");
                InputAt(shift,left,first);
                Assert.AreEqual(before,grid.Count);
                InputAt(shift,default,first);
                Assert.AreEqual(before-1,grid.Count);
                Assert.AreEqual(cash,Read<Backpack>("bag").Value);
                InputAt(new KeyboardState(Key.Escape),default,first);
                Assert.False(screen.Open);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
            }
            yield return null;
        }

        [Test]
        public void StartingRestraintBlocksLootUntilTiedThenKeepsTheSamePockets()
        {
            var w=shop.Witnesses[2];
            var point=new Vector3(0,8,0);
            player.enabled=false;
            player.transform.position=point+Vector3.forward;
            game.transform.position=point+Vector3.forward+Vector3.up*1.2f;
            w.Pivot.SetPositionAndRotation(point,Quaternion.identity);
            w.Surrender(0);
            Physics.SyncTransforms();
            game.transform.LookAt(w.Body.bounds.center);
            typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
            var pack=Read<Backpack>("bag");
            if (pack.ZipTieIndex<0) Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.ZipTie)));
            game.Tick(.1f,true,true);
            Assert.True(w.BeingTied);
            game.Tick(.1f,false,true,true);
            Assert.False(Read<StashScreen>("stash").Open);
            game.Tick(3f,false,true);
            Assert.True(w.Restrained);
            game.Tick(.02f,false,false,true);
            Assert.AreSame(w.Inventory,Read<Pockets>("pocketTarget"));
            Assert.True(Read<StashScreen>("stash").Open);
        }

        [Test]
        public void FullGridKeepsSourceAndCashPacksIntoDuffle()
        {
            var grid=Backpack.Pockets();
            var pack=new Backpack();
            Assert.True(pack.AddDuffle(0));
            while(pack.Used<pack.Width*pack.Height) Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.Magazine)));
            var key=ItemInstance.Create(ItemDefinition.StaffKey);
            Assert.True(grid.Receive(key));
            Assert.False(grid.QuickTransfer(0,pack));
            Assert.AreSame(key,grid.ItemAt(0));
            Assert.False(pack.QuickTransfer(0,grid));
            Assert.False(pack.Transfer(0,grid,Vector2Int.right,false));
            var cash=ItemInstance.Create(ItemDefinition.Cash);
            Assert.True(grid.Receive(cash));
            Assert.True(grid.QuickTransfer(1,pack));
            Assert.Contains(cash.uuid,pack.ItemAt(0).cashIds);
            Assert.AreEqual(1,grid.Count);
        }
    }
}
