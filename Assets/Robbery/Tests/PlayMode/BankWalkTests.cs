using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class BankWalkTests
    {
        [UnityTest]
        public IEnumerator WalkFromSpawnAroundBankThroughEveryRoomAndBack()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Isolated Play Mode only");
            var previous=GameSession.Selected;
            var career=GameSession.Current;
            try
            {
                GameSession.Reattach(GameSaveData.NewCareer());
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
                Walk("street",0,-2);
                Walk("west pavement",12,-1);
                Walk("west alley",12,30);
                Walk("east alley",-12,30);
                Walk("east pavement",-12,-1);
                Walk("front door",0,-1);
                Walk("lobby",0,4);
                Walk("west queue",4,6);
                Walk("west teller",5,9.5f);
                Walk("east teller",-5,9.5f);
                Walk("restroom",-9,15);
                Walk("supply",-5.75f,15);
                Walk("security",1.5f,15);
                Walk("manager",6.25f,15);
                Walk("lockers",9.5f,15);
                Walk("break room",8,21.5f);
                Walk("deliveries",9.5f,25);
                Walk("interview",2.25f,25);
                Walk("operations",-.5f,25);
                Walk("files",0,21);
                Walk("cash office",-8,20.5f);
                Walk("clearing",-7,23);
                Walk("vault",-7.25f,25.5f);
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
