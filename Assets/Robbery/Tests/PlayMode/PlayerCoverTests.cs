using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class PlayerCoverTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Invoke(object owner,string name,params object[] args) =>
            owner.GetType().GetMethod(name,Private).Invoke(owner,args);

        [Test]
        public void OnlyEnabledSolidComponentsProvideCoverRegardlessOfName()
        {
            var prop=new GameObject("Counter");
            try
            {
                prop.transform.position=new Vector3(150, .5f, 150);
                var box=prop.AddComponent<BoxCollider>();
                var feet=new Vector3(150,0,150.91f);
                float Height() => CoverSurface.CrouchHeight(prop.scene,feet,1.2f,1.2f);
                Assert.AreEqual(1.2f,Height());
                prop.name="Unrelated prop";
                var cover=prop.AddComponent<CoverSurface>();
                Assert.AreEqual(.77f,Height(),.001f);
                cover.enabled=false;
                Assert.AreEqual(1.2f,Height());
                cover.enabled=true;
                box.isTrigger=true;
                Assert.AreEqual(1.2f,Height());
                box.isTrigger=false;
                Assert.AreEqual(.77f,Height(),.001f);
                box.enabled=false;
                Assert.AreEqual(1.2f,Height());
            }
            finally { Object.DestroyImmediate(prop); }
        }

        [UnityTest]
        public IEnumerator MissionBendBushesProtectOnlyTheCoveredAngle()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.MissionBend;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Object.FindAnyObjectByType<Robbery>();
                var player=game.GetComponentInParent<CharacterController>();
                Physics.SyncTransforms();
                // On the plaza path, check both sides of the bank facing the market.
                var center=MissionBend.Offset+new Vector3(154,.06f,-86.8f);
                foreach (float side in new[]{-1f,1f})
                {
                    var feet=center+Vector3.forward*(side*.92f);
                    player.enabled=false;
                    player.transform.position=feet;
                    player.enabled=true;
                    Invoke(game,"SetCrouch",true);
                    Physics.SyncTransforms();
                    var shooter=feet-Vector3.forward*(3*side)+Vector3.up*1.55f;
                    Assert.True(Physics.Linecast(shooter,feet+Vector3.up*.8f,out var hit));
                    var bank=hit.collider;
                    Assert.IsNotNull(bank.GetComponent<CoverSurface>());
                    Assert.Less(player.bounds.max.y,bank.bounds.max.y);
                    Assert.False(bank.Raycast(new Ray(feet+Vector3.up*.8f,Vector3.right),out _,3));
                    Assert.AreEqual(1.2f,CoverSurface.CrouchHeight(game.gameObject.scene,
                        feet+Vector3.forward*side,1.2f,player.height));
                    Invoke(game,"SetCrouch",false);
                    Assert.AreEqual(1.8f,player.height,.001f);
                    Assert.False(bank.Raycast(new Ray(shooter,Vector3.forward*side),out _,3));
                }
            }
            finally { GameSession.Selected=previous; }
        }

        [UnityTest]
        public IEnumerator AllShopsPermitCrouchAndStandingPeek()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var saved=GameSession.Selected;
            try
            {
                foreach (var job in new[]{GameSession.Job.Corner,GameSession.Job.Market,GameSession.Job.Royale})
                {
                    GameSession.Selected=job;
                    yield return SceneManager.LoadSceneAsync("Prototype");
                    yield return null;
                    var game=Object.FindAnyObjectByType<Robbery>();
                    var shop=game.GetComponent<Store>();
                    var player=game.GetComponentInParent<CharacterController>();
                    Physics.SyncTransforms();
                    int tested=0;
                    var surfaces=Object.FindObjectsByType<CoverSurface>();
                    var register=(BoxCollider)typeof(Store).GetField("registerBase",Private).GetValue(shop);
                    var anchor=register.bounds.center;
                    BoxCollider counter=null;
                    foreach (var surface in surfaces)
                    {
                        var candidate=surface.GetComponent<BoxCollider>();
                        if (candidate.bounds.SqrDistance(anchor)<.25f*.25f)
                        {
                            counter=candidate;
                            break;
                        }
                    }
                    Assert.IsNotNull(counter,"The register must sit on solid cover.");
                    foreach (var surface in counter.transform.parent.GetComponentsInChildren<CoverSurface>())
                    {
                        var box=surface.GetComponent<BoxCollider>();
                        var b=box.bounds;
                        var axis=b.size.x>=b.size.z ? Vector3.forward : Vector3.right;
                        float depth=Vector3.Dot(axis,b.extents);
                        foreach (int side in new[]{1,-1})
                        {
                            var feet=b.center+axis*(side*(depth+.41f));
                            feet.y=.07f;
                            float height=CoverSurface.CrouchHeight(game.gameObject.scene,feet,1.2f,1.2f);
                            Assert.Less(feet.y+height+.01f,b.max.y,box.name);
                            var point=feet+Vector3.up*(.01f+height*.84f);
                            var muzzle=feet-axis*(side*3);
                            muzzle.y=1.46f;
                            var ray=new Ray(muzzle,point-muzzle);
                            Assert.IsTrue(box.Raycast(ray,out var hit,3.5f),job+" "+box.name+" "+b);
                            Assert.Less(hit.distance,CopAim.Entry(ray,feet+Vector3.up*(height*.5f+.01f),player.radius,height));
                            Assert.IsFalse(box.Raycast(new Ray(muzzle,feet+Vector3.up*1.52f-muzzle),out _,3.5f));
                            var eyes=muzzle+Vector3.up*.15f;
                            Assert.IsFalse(box.Raycast(new Ray(eyes,feet+Vector3.up*1.62f-eyes),out _,3.5f));
                            var flank=feet+Vector3.Cross(axis,Vector3.up)*3;
                            flank.y=1.46f;
                            Assert.IsFalse(box.Raycast(new Ray(flank,point-flank),out _,3.5f));
                        }
                        tested++;
                    }
                    Assert.AreEqual(job==GameSession.Job.Corner ? 3 : job==GameSession.Job.Market ? 6 : 15,tested);
                    if (job==GameSession.Job.Royale)
                    {
                        var panes=(System.Collections.Generic.HashSet<Collider>)typeof(Store).GetField("panes",Private).GetValue(shop);
                        Assert.IsNotEmpty(panes);
                        foreach (var pane in panes) Assert.Less(pane.bounds.max.y,1.46f,pane.name);
                    }
                    var bounds=counter.bounds;
                    var pos=bounds.center-Vector3.forward*(bounds.extents.z+.42f);
                    pos.y=.07f;
                    void Move(Vector3 p)
                    {
                        player.enabled=false;
                        player.transform.position=p;
                        player.enabled=true;
                        Physics.SyncTransforms();
                    }
                    Move(pos);
                    Invoke(game,"SetCrouch",true);
                    Assert.Less(player.bounds.max.y,bounds.max.y);
                    var cop=shop.patrol[0];
                    Invoke(shop,"ReportCrime",Crime.Killing);
                    typeof(Store.Officer).GetField("elapsed",Private).SetValue(cop,4f);
                    cop.Pivot.gameObject.SetActive(true);
                    var from=pos+Vector3.forward*3;
                    cop.Pivot.SetPositionAndRotation(from,Quaternion.Euler(0,180,0));
                    cop.Vision.Confirm(0);
                    Physics.SyncTransforms();
                    // Force detection so the real weapon obstruction check must protect us.
                    typeof(Store.Officer).GetProperty("SeesPlayer",Private).SetValue(cop,true);
                    for(int i=0;i<90;i++) Invoke(shop,"AdvancePistols",.02f,true);
                    Assert.AreEqual(15,cop.Gun.Rounds);
                    Assert.AreEqual(Robbery.MaxHealth,game.Health);
                    Invoke(game,"SetCrouch",false);
                    Assert.AreEqual(1.8f,player.height,.001f);
                    // Check each stocked aisle in the loaded scene with the actual cop traces.
                    int aisles=0;
                    foreach (var surface in surfaces)
                    {
                        if (surface.name!="Shelves") continue;
                        aisles++;
                        var b=surface.GetComponent<BoxCollider>().bounds;
                        var offset=Vector3.right*(b.extents.x+.42f);
                        var feet=b.center-offset;
                        feet.y=.07f;
                        Move(feet);
                        cop.Pivot.SetPositionAndRotation(feet+offset*2,Quaternion.Euler(0,-90,0));
                        Physics.SyncTransforms();
                        foreach (bool low in new[]{false,true})
                        {
                            Invoke(game,"SetCrouch",low);
                            Physics.SyncTransforms();
                            var eye=feet+Vector3.up*(player.height-.18f);
                            var origin=cop.Pivot.position+Vector3.up*1.46f;
                            var aim=player.bounds.center+Vector3.up*(player.height*.34f);
                            Assert.AreEqual(!low,ActorVision.CanSee(cop.Eyes,cop.Head.forward,eye,cop.Body),job+" vision "+b);
                            Assert.AreEqual(!low,typeof(Store).GetMethod("ClearShot",Private).Invoke(shop,new object[]{cop,origin,aim}),job+" fire "+b);
                        }
                        Invoke(game,"SetCrouch",false);
                    }
                    Assert.AreEqual(job==GameSession.Job.Corner ? 2 : job==GameSession.Job.Market ? 3 : 0,aisles);
                    Move(new Vector3(0,.07f,-9));
                    Invoke(game,"SetCrouch",true);
                    Assert.AreEqual(1.2f,player.height,.001f);
                    Move(pos);
                    Invoke(game,"RefreshCover");
                    Assert.Less(player.height,1.0f);
                    Move(new Vector3(0,.07f,-9));
                    Invoke(game,"RefreshCover");
                    Assert.AreEqual(1.2f,player.height,.001f);
                    var ceiling=new GameObject("Low ceiling").AddComponent<BoxCollider>();
                    ceiling.transform.position=player.transform.position+Vector3.up*1.55f;
                    ceiling.size=new Vector3(2,.12f,2);
                    Physics.SyncTransforms();
                    Assert.IsFalse(game.TryStandForJump());
                    ceiling.enabled=false;
                    Object.Destroy(ceiling.gameObject);
                    Assert.IsTrue(game.TryStandForJump());
                    Debug.Log($"PLAYER COVER {job} {tested} fixtures");
                }
            }
            finally { GameSession.Selected=saved; }
        }
    }
}
