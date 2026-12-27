using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class BankWalkTests
    {
        [UnityTest]
        public IEnumerator BankRelayAndVaultDialRequireSightToRaiseSuspicion()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            var previous=GameSession.Selected;
            var career=GameSession.Current;
            try
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                Assert.True(GameSession.Current.inventory.pack.Receive(ItemInstance.Create(ItemDefinition.Cutters)));
                GameSession.Selected=GameSession.Job.MissionBend;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var city=Object.FindAnyObjectByType<MissionBend>();
                var game=city.GetComponent<Robbery>();
                var player=city.GetComponentInParent<CharacterController>();
                var spot=MissionBend.BankEntrance+Vector3.back*3.5f;
                player.enabled=false;
                player.transform.position=city.WorldPoint(spot);
                player.enabled=true;
                float yaw=0;
                city.Approach(player,ref yaw);
                Assert.True(city.Active.AtBank);
                Assert.False(city.Active.Restricted(game.transform.position));
                var witness=System.Array.Find(city.Active.Witnesses,w=>w.Bank && !w.BankGuard);
                var encounter=typeof(Robbery).GetMethod("AdvanceEncounter",BindingFlags.NonPublic|BindingFlags.Instance);
                var close=typeof(Robbery).GetMethod("CloseBank",BindingFlags.NonPublic|BindingFlags.Instance);
                // The six manual encounter steps run in one animation frame.
                // Restore the base pose before each additive glance, as the animator does.
                var headPose=witness.Head.localRotation;
                void Face(Vector3 position,Quaternion facing)
                {
                    witness.Pivot.SetPositionAndRotation(position,facing);
                    witness.Head.localRotation=headPose;
                    Physics.SyncTransforms();
                }
                city.Vault.Tools=true;
                foreach (var kind in new[]{MissionBend.Fixture.Seal,MissionBend.Fixture.Relay,MissionBend.Fixture.Door})
                {
                    if (kind==MissionBend.Fixture.Door)
                    {
                        int[] terminals={3,1,4,2};
                        for (int i=0;i<3;i++)
                        {
                            while (terminals[city.Vault.Wire]!=city.Vault.Terminal(i)) city.Vault.Move(1);
                            Assert.True(city.CutLead());
                        }
                    }
                    game.UseBank(city.Stations.Find(s=>s.kind==kind));
                    var position=city.WorldPoint(spot+Vector3.forward*2);
                    Face(position,Quaternion.Euler(0,180,0));
                    Assert.False(witness.Sees(game.transform.position));
                    encounter.Invoke(game,new object[]{.25f});
                    Assert.Zero(witness.Vision.Suspicion,kind.ToString());

                    Face(position,Quaternion.identity);
                    Assert.True(witness.Sees(game.transform.position));
                    encounter.Invoke(game,new object[]{.25f});
                    if (kind==MissionBend.Fixture.Seal) Assert.Zero(witness.Vision.Suspicion);
                    else Assert.Greater(witness.Vision.Suspicion,0,kind.ToString());
                    close.Invoke(game,null);
                    witness.Vision.Advance(false,1);
                }
                Assert.AreEqual(Crime.None,city.Dispatch.Heat);
            }
            finally
            {
                GameSession.Selected=previous;
                GameSession.Reattach(career);
            }
        }

        [UnityTest]
        public IEnumerator WalkFromSpawnAroundBankThroughEveryRoomAndBack()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            var previous=GameSession.Selected;
            var career=GameSession.Current;
            try
            {
                GameSession.Reattach(GameSaveData.NewCareer());
                Assert.True(GameSession.Current.inventory.pack.Receive(ItemInstance.Create(ItemDefinition.Cutters)));
                var progress=GameSession.Current.progress;
                progress.Award(Objective.Till);
                progress.Award(Objective.Shopping);
                progress.Award(Objective.Delivery);
                for(int n=0;n<3;n++)Assert.True(GameSession.Current.inventory.pack.Receive(ItemInstance.Create("tracker")));
                GameSession.Selected=GameSession.Job.MissionBend;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var city=Object.FindAnyObjectByType<MissionBend>();
                var player=city.GetComponentInParent<CharacterController>();
                Physics.SyncTransforms();
                var entry=MissionBend.BankEntrance;
                Vector3 Point(float x,float depth)=>entry-new Vector3(x,0,depth);
                Vector3 Here()=>Vector3.Scale(city.CityPoint(player.transform.position),new Vector3(1,0,1));
                float yaw=0;
                void Walk(string name,float x,float depth)
                {
                    var target=Point(x,depth);
                    Assert.True(city.Routes.Open(target),name+" is obstructed");
                    for (int i=0;i<1800;i++)
                    {
                        var from=Here();
                        if ((from-target).sqrMagnitude<.045f) return;
                        var next=city.Routes.Next(from,target);
                        var step=Vector3.ClampMagnitude(city.WorldPoint(next)-city.WorldPoint(from),.095f);
                        player.Move(step+Vector3.down*.025f);
                        city.Approach(player,ref yaw);
                        if ((Here()-from).sqrMagnitude<.000001f) break;
                    }
                    Assert.Fail($"Blocked heading to {name} at {entry-Here()} aiming at {entry-target}");
                }
                Assert.False(city.Routes.Open(Point(5,0)),"Front window must block movement");
                Assert.False(city.Routes.Open(Point(5,8.55f)),"Teller counter must be solid");
                Assert.False(city.Routes.Open(Point(-7.2f,27.7f)),"Vault rear wall must be solid");
                var game=city.GetComponent<Robbery>();
                var vault=city.Vault;
                MissionBend.Station Aim(MissionBend.Fixture kind,int index=0)
                {
                    Physics.SyncTransforms();
                    var s=city.Stations.FindAll(t=>t.kind==kind)[index];
                    var eye=player.transform.position+Vector3.up*1.6f;
                    var ray=new Ray(eye,s.Origin-eye);
                    float limit=Physics.Raycast(ray,out var obstacle,2.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide)
                        ?obstacle.distance+.035f:2.35f;
                    Assert.AreSame(s,city.AimBank(ray,limit),$"{kind} occluded by {obstacle.collider} at {obstacle.point}, target {s.Origin}, from {eye}");
                    return s;
                }
                Assert.False(city.Routes.Open(Point(-7.2f,24.1f)));
                Walk("street",0,-2);
                Walk("west pavement",12,-1);
                Walk("west alley",12,30);
                Walk("east alley",-12,30);
                Walk("east pavement",-12,-1);
                Walk("front door",0,-1);
                Walk("lobby",0,4);
                Walk("west queue",4,6);
                Assert.True(city.Active.AtBank);
                Assert.AreEqual(14,System.Array.FindAll(city.Active.Witnesses,w=>w.Bank).Length);
                var guards=System.Array.FindAll(city.Active.Witnesses,w=>w.BankGuard);
                Assert.AreEqual(2,guards.Length);
                foreach(var guard in guards)
                {
                    Assert.True(guard.Bank && guard.Resistance!=null);
                    Assert.AreEqual(3.1f,guard.Call.Duration,.001f);
                }
                Assert.AreNotSame(guards[0].Call,guards[1].Call);
                Walk("queue entrance",4,3.65f);
                Walk("west aisle",8.22f,3.65f);
                Walk("west teller aisle",9.3f,10);
                Walk("west teller",4,10.25f);
                var drawer=Aim(MissionBend.Fixture.Drawer,4);
                game.DoBankTask(drawer);
                game.DoBankTask(drawer);
                Assert.AreEqual(1,RaidFacts.Active.Progress(Objective.Track));
                game.UseBank(drawer);
                city.AdvanceBank(1);
                Assert.True(drawer.opened);
                var notes=drawer.stock.GetComponent<Renderer>().bounds;
                Assert.Less(Vector3.Distance(notes.center,drawer.Origin),.5f,"Drawer cash must travel with the tray");
                Assert.AreEqual(Crime.Robbery,city.Dispatch.Heat);
                game.UseBank(Aim(MissionBend.Fixture.Drawer,4));
                Assert.False(drawer.stock.gameObject.activeSelf);
                Walk("east teller",-5,10.75f);
                Walk("restroom",-9,15);
                Walk("supply",-5.75f,15);
                game.UseBank(Aim(MissionBend.Fixture.Kit));
                game.ConfirmBank();
                Assert.True(vault.Tools);
                Walk("security",1.5f,15);
                Walk("relay",.65f,15.25f);
                var relay=Aim(MissionBend.Fixture.Relay);
                game.DoBankTask(relay);
                Assert.AreEqual(2,RaidFacts.Active.Progress(Objective.Track));
                game.UseBank(relay);
                Assert.False(vault.KitSpent);
                int[] ends={3,1,4,2};
                for(int i=0;i<3;i++)
                {
                    while(ends[vault.Wire]!=vault.Terminal(i)) vault.Move(1);
                    game.ConfirmBank();
                    Assert.True(vault.KitSpent);
                    Assert.AreEqual(i+1,vault.Cuts);
                }
                Walk("manager",6.65f,15.45f);
                Aim(MissionBend.Fixture.Safe);
                Walk("lockers",9.5f,15);
                Walk("break room",8,21.5f);
                Walk("deliveries",9.5f,25);
                Aim(MissionBend.Fixture.Safe,1);
                Walk("interview",2.25f,25);
                Walk("operations",-.5f,25);
                Walk("files",0,21);
                Aim(MissionBend.Fixture.Seal); // Deliberately skip inspecting it.
                Walk("cash office",-8,20.5f);
                Aim(MissionBend.Fixture.Cart,2);
                Walk("clearing",-7,23);
                var door=Aim(MissionBend.Fixture.Door);
                game.DoBankTask(door);
                Assert.AreEqual(3,RaidFacts.Active.Progress(Objective.Track));
                Assert.False(progress.Done(Objective.Track),"Credit waits until escape");
                for(int step=0;step<30;step++) player.Move(city.WorldPoint(Point(-7,24))-city.WorldPoint(Point(-7,23.85f)));
                Assert.Less((entry-Here()).z,23.8f,"The closed door must stop the controller");
                Walk("dial",-7.2f,22.95f);
                game.UseBank(Aim(MissionBend.Fixture.Door));
                foreach(char code in vault.Seal)
                {
                    for(int n=0;n<code-'0';n++) vault.Move(1);
                    game.ConfirmBank();
                }
                Assert.False(vault.Open);
                game.ConfirmBank();
                Assert.True(vault.Open);
                city.AdvanceBank(2);
                Physics.SyncTransforms();
                Assert.True(city.Routes.Open(Point(-7.2f,24.1f)));
                Assert.True(door.target.enabled && !door.target.isTrigger);
                Assert.False(city.Routes.Open(Point(-9.4f,24.7f)));
                Assert.False(city.Routes.Open(Point(-7.2f,26.54f)));
                Walk("vault",-7.25f,25.5f);
                var gold=Aim(MissionBend.Fixture.Bullion);
                Assert.That(gold.barValue,Is.InRange(1000,1500));
                game.UseBank(gold);
                Assert.AreEqual(3,gold.left);
                Assert.False(gold.layers[3].gameObject.activeSelf);
                Assert.True(gold.layers[2].gameObject.activeSelf);
                Aim(MissionBend.Fixture.Cart);
                Aim(MissionBend.Fixture.Cart,1);
                Walk("return to street",0,-2);
                Assert.That(player.transform.position.y,Is.InRange(-.1f,.2f));
            }
            finally
            {
                GameSession.Selected=previous;
                GameSession.Reattach(career);
                Time.timeScale=1;
            }
        }
    }
}
