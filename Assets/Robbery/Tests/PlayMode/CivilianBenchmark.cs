using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public class CivilianBenchmark
    {
        [UnityTest]
        public IEnumerator ShopReplays()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            int.TryParse(System.Environment.GetEnvironmentVariable("RR_CIVILIAN_SEEDS"),out var count);
            var saved=GameSession.Selected;
            var random=Random.state;
            try
            {
                foreach(var job in new[]{GameSession.Job.Corner,GameSession.Job.Market,GameSession.Job.Royale})
                foreach(var scenario in new[]{"clear","guard","orders"})
                for(int seed=0;seed<Mathf.Max(1,count);seed++)
                {
                    Random.InitState(231+seed);
                    GameSession.Selected=job;
                    yield return SceneManager.LoadSceneAsync("Prototype");
                    yield return null;
                    var shop=Object.FindAnyObjectByType<Store>();
                    var player=shop.GetComponentInParent<CharacterController>();
                    player.enabled=false;
                    player.transform.position=scenario=="guard"?new Vector3(0,0,-4.5f):new Vector3(6,0,-9);
                    player.enabled=true;
                    var people=shop.Witnesses;
                    var limits=ActorProfiles.Load().crowd;
                    Assert.LessOrEqual(System.Array.FindAll(people,w=>w.Mind.Difficult).Length,limits.difficultLimit);
                    var start=new Vector3[people.Length];
                    var moved=new bool[people.Length];
                    var dial=new bool[people.Length];
                    var hid=new bool[people.Length];
                    var anim=new Animator[people.Length];
                    for(int i=0;i<people.Length;i++){
                        start[i]=people[i].Pivot.position;
                        anim[i]=people[i].Actor.GetComponent<Animator>();
                    }
                    Physics.SyncTransforms();
                    shop.ReactToAttack(true,shop.transform.position);
                    var retreatAge=new float[people.Length];
                    int report=-1;
                    for(int frame=0;frame<280;frame++)
                    {
                        if(scenario=="orders" && (frame==30 || frame==150))
                            foreach(var w in people)
                            {
                                shop.Threaten(w,0);
                                if(frame==150 && !w.Mind.CanServe)
                                {
                                    Assert.AreEqual(Store.WitnessActivity.Surrendered,w.Activity);
                                    Assert.IsFalse(w.Call.Calling);
                                    Assert.Greater(w.Call.Compliance,0);
                                }
                            }
                        for(int i=0;i<people.Length;i++) if(!people[i].Gone) anim[i].Update(.05f);
                        Physics.SyncTransforms();
                        shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.05f);
                        shop.UpdateDrawer(false,0,.05f);
                        if(frame==0) Assert.AreEqual(Crime.Assault,shop.Dispatch.Heat);
                        if(report<0 && shop.Dispatch.Heat!=Crime.None) report=frame+1;
                        for(int i=0;i<people.Length;i++)
                        {
                            var w=people[i];
                            retreatAge[i]=w.MovingToSafety ? retreatAge[i]+.05f : 0;
                            Assert.Less(retreatAge[i],5,$"Retreat stalled in {job} seed {231+seed}");
                            if(frame<100 && (w.Pivot.position-start[i]).sqrMagnitude>.25f) moved[i]=true;
                            dial[i]|=w.Call.Calling;
                            hid[i]|=w.Activity==Store.WitnessActivity.Sheltering;
                        }
                    }
                    // Keep the fourteen-second observation window identical to the baseline.
                    // If everyone hid first, distinguish a late report from a stalled one.
                    var activity=new Store.WitnessActivity[people.Length];
                    for(int i=0;i<people.Length;i++) activity[i]=people[i].Activity;
                    int eventual=report;
                    for(int frame=280;scenario!="orders" && eventual<0 && frame<440;frame++)
                    {
                        for(int i=0;i<people.Length;i++) if(!people[i].Gone) anim[i].Update(.05f);
                        Physics.SyncTransforms();
                        shop.ObserveWeapon(WeaponType.Fists,Vector3.zero,.05f);
                        if(shop.Dispatch.Heat!=Crime.None) eventual=frame+1;
                    }
                    for(int i=0;i<people.Length;i++)
                    {
                        var w=people[i];
                        Debug.Log($"CIVSIM {job},{scenario},{231+seed},{i},{(moved[i]?1:0)},{(dial[i]?1:0)},{(hid[i]?1:0)},{activity[i]},{report},{w.Mind.Role},{w.Mind.Type},{eventual}");
                        if(scenario=="orders")
                        {
                            if(w.Mind.CanServe) Assert.IsTrue(shop.DrawerOpened);
                            if(w.Activity==Store.WitnessActivity.Surrendered) Assert.IsFalse(w.Call.Calling);
                        }
                        if(w.Mind.Staff) Assert.IsFalse(w.Gone || w.Fleeing);
                        Debug.Log($"CIVTRAIT {job},{scenario},{231+seed},{i},{w.Mind.Disposition}");
                        if(scenario!="orders") Assert.Greater(eventual,0,$"{job} seed {231+seed}");
                    }
                }
            }
            finally {GameSession.Selected=saved;Random.state=random;}
        }
    }
}
