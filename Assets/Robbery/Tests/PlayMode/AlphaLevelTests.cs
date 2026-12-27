#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    // Scene loading and actor animation consume the shared Unity generator.
    // Do not change the random sequence seen by the next non-alpha fixture.
    public abstract class AlphaVisitTests : DesktopInputTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly FieldInfo Storage=typeof(Robbery).GetField("stash",Private);
        static readonly FieldInfo Container=typeof(StashScreen).GetField("container",Private);
        static readonly MethodInfo Move=typeof(StashScreen).GetMethod("Quick",Private);
        static readonly MethodInfo Finish=typeof(Robbery).GetMethod("FinishStash",Private);

        internal static ItemInstance TakeCredential(Robbery game,string id)
        {
            var holder=game.alphaPeople.Find(person=>person.Spec.credential==id);
            var grid=holder.Inventory.Grid;
            var slot=grid.SmallestStack(id);
            Assert.GreaterOrEqual(slot,0,id);
            var item=grid.ItemAt(slot);
            Assert.True(grid.QuickTransfer(slot,game.AlphaBag));
            Assert.AreSame(item,game.AlphaBag.ItemAt(game.AlphaBag.SmallestStack(id)));
            Assert.Less(grid.SmallestStack(id),0);
            return item;
        }

        internal static bool InPack(Robbery game,ItemInstance item)
        {
            for (int i=0;i<game.AlphaBag.Count;i++)
            {
                var other=game.AlphaBag.ItemAt(i);
                if (other.uuid==item.uuid || other.extraIds.Contains(item.uuid) || other.cashIds.Contains(item.uuid))
                    return true;
            }
            return false;
        }

        // Begin with an accepted E press. Exercise the same search, quick move
        // and close handlers as a player, without waiting for visual frames.
        internal static void OpenAlphaStorage(Robbery game,AlphaLevel.Mechanism action)
        {
            Assert.True(action.Open,action.label);
            var stash=(StashScreen)Storage.GetValue(game);
            if (!stash.Open)
            {
                action.Advance(.6f,game.GetComponentInParent<CharacterController>());
                Physics.SyncTransforms();
                game.TickAlphaLoot(action,false);
            }
            Assert.True(stash.Open,action.label);
            Assert.AreSame(game.AlphaContents(action).Container,Container.GetValue(stash),action.label);
        }

        internal static bool TransferAlphaStorage(Robbery game,AlphaLevel.Mechanism action)
        {
            OpenAlphaStorage(game,action);
            var stock=game.AlphaContents(action);
            var before=stock.Item;
            Move.Invoke(Storage.GetValue(game),null);
            CloseAlphaStorage(game,action);
            return before!=null && stock.Item==null;
        }

        internal static void CloseAlphaStorage(Robbery game,AlphaLevel.Mechanism action)
        {
            OpenAlphaStorage(game,action);
            ((StashScreen)Storage.GetValue(game)).Close();
            Finish.Invoke(game,null);
            action.Advance(.6f,game.GetComponentInParent<CharacterController>());
            Physics.SyncTransforms();
            game.TickAlphaLoot(null,false);
        }

        UnityEngine.Random.State entering;
        [OneTimeSetUp] public void RememberVisitRandom() => entering=UnityEngine.Random.state;
        [OneTimeTearDown] public void RestoreVisitRandom() => UnityEngine.Random.state=entering;
    }

    public sealed class AlphaLevelTests : AlphaVisitTests
    {
        internal static void Capture(Camera camera,string file,bool sweep=false,bool warm=false)
        {
            var directory=System.Environment.GetEnvironmentVariable("RR_WALK_PROOF");
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var old=camera.targetTexture;
            var active=RenderTexture.active;
            var target=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default,2);
            var position=camera.transform.position;
            var rotation=camera.transform.rotation;
            var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;
                void ReadFrame()
                {
                    camera.Render();
                    RenderTexture.active=target;
                    frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                    RenderTexture.active=active;
                }
                // Warm the first render before comparing the identical view on the GPU.
                if (sweep || warm) ReadFrame();
                ReadFrame();
                File.WriteAllBytes(Path.Combine(directory,file+".jpg"),frame.EncodeToJPG(90));
                if (!sweep) return;

                // During a subpixel pan, a genuine edge generally crosses a pixel once.
                // Coplanar faces can switch back and forth thousands of times per view.
                var previous=frame.GetPixels32();
                var direction=new int[previous.Length];
                int reversals=0;
                for (int step=1;step<=8;step++)
                {
                    camera.transform.SetPositionAndRotation(position+rotation*Vector3.right*(step*.00015f),
                        rotation*Quaternion.Euler(0,step*.001f,0));
                    ReadFrame();
                    var pixels=frame.GetPixels32();
                    for (int j=0;j<pixels.Length;j++)
                    {
                        var a=previous[j];
                        var b=pixels[j];
                        int change=b.r+b.g+b.b-a.r-a.g-a.b;
                        if (Mathf.Abs(change)<90) continue;
                        if (direction[j]*change<0) reversals++;
                        direction[j]=change;
                    }
                    previous=pixels;
                }
                Debug.Log($"Alpha camera {file} reversals={reversals}");
            }
            finally
            {
                camera.transform.SetPositionAndRotation(position,rotation);
                RenderTexture.active=active;
                camera.targetTexture=old;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(frame);
            }
        }

        static bool WalkRoute(Robbery game,CharacterController body,AlphaLevel.Walk path,out string failure,
            bool returning=false)
        {
            if (!returning) game.PlaceVisitor(path.points[0],0);
            Physics.SyncTransforms();
            var motion=new PlayerMotion();
            for (int i=0;i<path.points.Length;i++)
            {
                var point=path.points[returning ? path.points.Length-1-i : i];
                var feet=body.transform;
                int frames=30+Mathf.CeilToInt(Vector3.Distance(feet.position,point)*35);
                while (--frames>0)
                {
                    var delta=Vector3.ProjectOnPlane(point-feet.position,Vector3.up);
                    if (delta.magnitude<.05f && Mathf.Abs(point.y-feet.position.y)<.23f) break;
                    motion.Move(body,Vector3.ClampMagnitude(delta*60,PlayerMotion.WalkSpeed),
                        false,1f/60,game,false,false);
                }
                if (frames==0)
                {
                    failure=$"{path.name} stopped at {feet.position:F2} going to {point:F2}";
                    return false;
                }
            }
            failure=null;
            return true;
        }

        static void CheckCover(Robbery game,CharacterController body,string name,List<string> issues)
        {
            var stance=typeof(Robbery).GetMethod("SetCrouch",BindingFlags.Instance|BindingFlags.NonPublic);
            stance.Invoke(game,new object[]{true});
            Assert.That(body.height,Is.InRange(.59f,1.21f),name);
            var feet=body.transform.position;
            body.enabled=false;
            try
            {
                // From the spot actually reached, a seat back should shield a crouching
                // player from either end of the car and leave a standing sightline.
                foreach (var direction in new[]{Vector3.right,Vector3.left})
                {
                    // Keep the seat-back requirement even when the adjacent
                    // seat base or table lets the player duck lower than 1.2 m.
                    foreach (float height in new[]{1.02f,1.2f})
                    {
                        if (!Physics.Raycast(feet+Vector3.up*height,direction,out var back,1.4f)
                            || back.collider.name!="Seat back")
                            issues.Add($"{name} missing cover toward {direction} at {height:F2} m");
                    }
                    float eye=Mathf.Max(body.height-.18f,body.height*.81f);
                    foreach (float height in new[]{eye,body.height})
                        if (!Physics.Raycast(feet+Vector3.up*height,direction,out var cover,1.4f)
                            || cover.collider.name is not ("Seat base" or "Seat back"))
                            issues.Add($"{name} exposed toward {direction} at crouch {height:F2} m");
                    if (Physics.Raycast(feet+Vector3.up*1.62f,direction,out var hit,1.4f))
                        issues.Add($"{name} standing view toward {direction} blocked by {hit.collider.name}");
                }
            }
            finally
            {
                body.enabled=true;
                stance.Invoke(game,new object[]{false});
            }
            Assert.That(body.height,Is.EqualTo(1.8f).Within(.01f),name);
        }

        static void CheckLandings(Robbery game,CharacterController body,string map,List<string> issues)
        {
            foreach (var door in game.Visiting.actions)
            {
                if (!door.Door) continue;
                var panel=door.parts[0].box;
                var center=panel.center;
                string id=map+" "+door.label+" "+door.parts[0].node;
                if (door.parts.Length==2)
                {
                    var other=door.parts[1].box;
                    if ((panel.size-other.size).magnitude>.005f) issues.Add(id+" mismatched leaves");
                    center=(center+other.center)*.5f;
                }
                var normal=Quaternion.Euler(panel.pitch,panel.yaw,panel.roll)*
                    (panel.size.x<panel.size.z ? Vector3.right : Vector3.forward);
                // Board the aircraft on their pitched ramps in CheckBoarding.
                if (map=="airport" && door.parts.Length==1) continue;
                var route=new AlphaLevel.Walk{name=id,points=new Vector3[3]};
                body.enabled=false;
                bool clear=true;
                for (int i=0;i<=1;i++)
                {
                    var above=center+normal*(i==0 ? -.85f : .85f);
                    if (!Physics.Raycast(above,Vector3.down,out var ground,2f)
                        || Mathf.Abs(center.y-panel.size.y*.5f-ground.point.y)>.25f
                        || Physics.CheckCapsule(ground.point+Vector3.up*.32f,ground.point+Vector3.up*1.52f,.275f))
                    {
                        issues.Add($"{id} obstructed landing at {above:F2}");
                        clear=false;
                    }
                    route.points[i]=ground.point+Vector3.up*.03f;
                }
                body.enabled=true;
                if (!clear) continue;
                route.points[2]=route.points[0];
                if (!WalkRoute(game,body,route,out string error)) issues.Add(error);
            }
        }

        static void VerifyCeiling(Robbery game,CharacterController body,AlphaLevel.View view,List<string> issues)
        {
            game.PlaceVisitor(view.at,view.yaw,view.pitch);
            if (!Physics.Raycast(view.at+Vector3.up*1.62f,Vector3.up,out var hit,12) || hit.normal.y>-.5f)
            {
                issues.Add("Missing overhead collision at "+view.name);
                return;
            }
            var motion=new PlayerMotion();
            float peak=body.transform.position.y;
            for (int frame=0;frame<60;frame++)
            {
                motion.Move(body,Vector3.zero,frame==10,1f/60,game,false,false);
                peak=Mathf.Max(peak,body.transform.position.y);
            }
            if (peak+body.height>hit.point.y+.09f) issues.Add("Jump through "+view.name);
        }

        static void CheckTerminalEntrance(Robbery game,CharacterController body)
        {
            var level=game.Visiting;
            var door=System.Array.Find(level.actions,a=>a.Door && a.label=="Terminal entrance");
            Assert.NotNull(door);
            game.PlaceVisitor(level.spawn,level.yaw);
            var motion=new PlayerMotion();
            // Walk until the leaves stop us. Keep the view level, as on first spawn.
            void Forward(int steps)
            {
                for (int n=0;n<steps;n++)
                    motion.Move(body,Vector3.forward*PlayerMotion.WalkSpeed,false,1f/60,game,false,false);
            }
            Forward(210);
            float gap=door.at.z-body.transform.position.z;
            Assert.That(gap,Is.InRange(.1f,.54f));
            Assert.AreSame(door,level.Focus(body.transform.position,game.transform));
            Assert.IsTrue(door.Toggle(body),"Door refused to slide away from a stationary visitor");
            level.Advance(1,body);
            Forward(48);
            Assert.Greater(body.transform.position.z,door.at.z+.5f);
            level.ResetMechanisms();
        }

        static void CheckPier(Robbery game,CharacterController body)
        {
            // The old seawall blocked the walk but a jump put us through the boards.
            // Cross the wall joint, land on the pier and stay on deck at the mooring.
            foreach (int hz in new[] {60,120})
            foreach (float lane in new[] {-.7f,0,.7f})
            {
                game.PlaceVisitor(new Vector3(-30.45f,.06f,24.688f+lane),-90);
                Physics.SyncTransforms();
                var motion=new PlayerMotion();
                void Cross(Vector3 direction,int frames,int jump)
                {
                    for (int n=0;n<frames;n++)
                    {
                        motion.Move(body,direction*PlayerMotion.WalkSpeed,n==jump,1f/hz,game,false,false);
                        Assert.Greater(body.transform.position.y,-.34f,"Fell through pier");
                    }
                }
                Cross(Vector3.left,hz*2,hz/4);
                Assert.Less(body.transform.position.x,-35.55f,"Could not reach the launch");
                Cross(Vector3.left,hz,0);
                Assert.Greater(body.transform.position.x,-36.36f,"Jumped beyond the pier");
                Cross(Vector3.right,hz*2,-1);
                Assert.Greater(body.transform.position.x,-30.7f,"Blocked on the way back to land");
            }
        }

        static void CheckContainerDoors(Robbery game,CharacterController body,Camera camera)
        {
            // Each Sundog container faces west. The three non-cargo sliders are separate.
            var level=game.Visiting;
            int pairs=0;
            foreach (var door in level.actions)
            {
                if (!door.Door || door.parts[0].turn.y==0) continue;
                string id=door.parts[0].node;
                Assert.AreEqual(2,door.parts.Length,id);
                Assert.False(door.autoClose,id);
                var panel=door.parts[0].box;
                var center=(panel.center+door.parts[1].box.center)*.5f;
                foreach (bool outside in new[] {true,false})
                {
                    door.Reset(false);
                    float offset=outside ? (id=="A1Left" ? -1.25f : -1.55f) : .9f;
                    var feet=center+Vector3.right*offset-Vector3.up*(panel.size.y*.5f-.03f);
                    game.PlaceVisitor(feet,outside ? 90 : -90);
                    camera.transform.LookAt(door.at);
                    Physics.SyncTransforms();
                    Assert.AreSame(door,level.Focus(feet,camera.transform),id);
                    Assert.True(door.Toggle(body),id);
                    for (int n=0;n<30;n++)
                    {
                        level.Advance(1f/60,body);
                        Physics.SyncTransforms();
                        foreach (var part in door.parts)
                            Assert.LessOrEqual(part.Solid.bounds.center.x,part.box.center.x+.001f,id);
                    }
                    Assert.True(door.Open && !door.Moving,id);
                    foreach (var part in door.parts)
                        Assert.Less(part.Solid.bounds.center.x,part.box.center.x-.24f,id);
                    if (outside) Capture(camera,"ship-"+id);
                }
                pairs++;
            }
            Assert.AreEqual(5,pairs);
        }

        static void CheckTravelCase(Robbery game,CharacterController body,Camera camera)
        {
            var level=game.Visiting;
            var view=System.Array.Find(level.views,v=>v.name=="Collections latch");
            var action=System.Array.Find(level.actions,a=>a.label=="Travel case");
            Assert.NotNull(view);
            Assert.NotNull(action);
            // Approach head-on and use the same stance for both operations.
            game.PlaceVisitor(view.at,view.yaw,view.pitch);
            Physics.SyncTransforms();
            Assert.AreSame(action,level.Focus(body.transform.position,game.transform));
            Assert.IsTrue(action.Toggle(body));
            level.Advance(.5f,body);
            Assert.IsTrue(action.Open && !action.Moving);
            Capture(camera,"museum-case-open");
            Assert.AreSame(action,level.Focus(body.transform.position,game.transform));
            Assert.IsTrue(action.Toggle(body));
            level.Advance(.5f,body);
            Assert.IsFalse(action.Open || action.Moving);
        }

        static void CheckBoarding(Robbery game,CharacterController body,AlphaLevel.Walk route)
        {
            var level=game.Visiting;
            var door=System.Array.Find(level.actions,a=>a.Door &&
                Vector3.Distance(a.at,route.points[2]+Vector3.up)<1);
            Assert.NotNull(door,route.name);
            door.Reset(false);
            Physics.SyncTransforms();
            game.PlaceVisitor(route.points[0],0);
            var motion=new PlayerMotion();
            var direction=(route.points[1]-route.points[0]).normalized;
            void Walk(int steps)
            {
                for (int n=0;n<steps;n++)
                    motion.Move(body,direction*PlayerMotion.WalkSpeed,false,1f/60,game,false,false);
            }
            void UseDoor()
            {
                game.transform.LookAt(door.at);
                Assert.AreSame(door,level.Focus(body.transform.position,game.transform),route.name);
                Assert.IsTrue(door.Toggle(body),route.name+" blocked at "+body.transform.position);
                level.Advance(1,body);
            }
            Walk(80);
            Assert.Less(Vector3.Dot(body.transform.position-door.at,direction),0,route.name);
            UseDoor();
            Walk(42);
            Assert.Greater(Vector3.Dot(body.transform.position-door.at,direction),.5f,route.name);
            UseDoor();
            Assert.IsFalse(door.Open,route.name);
            UseDoor();
        }

        static void CheckDescent(Robbery game,CharacterController body,AlphaLevel.Walk path,List<string> issues)
        {
            // Authored stair flights are continuous ramps. Sample away from landing transitions.
            for (int j=1;j<path.points.Length;j++)
            {
                Vector3 high=path.points[j],low=path.points[j-1];
                if (high.y<low.y) (high,low)=(low,high);
                if (high.y-low.y<.8f) continue;
                Vector3 travel=Vector3.ProjectOnPlane(low-high,Vector3.up);
                foreach (int hz in new[]{60,120})
                {
                    game.PlaceVisitor(high,0);
                    Physics.SyncTransforms();
                    var motion=new PlayerMotion();
                    for (int frame=0;frame<hz*3;frame++)
                    {
                        float offset=Vector3.Dot(body.transform.position-high,travel.normalized);
                        if (offset>=travel.magnitude-.2f) break;
                        motion.Move(body,travel.normalized*PlayerMotion.UnarmedSpeed,false,1f/hz,game,false,false);
                        if (offset>.25f && !body.isGrounded)
                        {
                            issues.Add($"{path.name} lost ground at {hz} Hz on flight {j}");
                            break;
                        }
                        if (frame==hz*3-1) issues.Add($"{path.name} blocked descending flight {j}");
                    }
                }
            }
        }

        // Probe from legal standing positions using the same sight and selection rules as E.
        internal static bool Reachable(AlphaLevel level, AlphaLevel.Point point, Transform eye, CharacterController body=null, Vector3 side=default)
        {
            // Try a comfortable 1.06 m reach before standing right against a fixture.
            for (int ring=0;ring<5;ring++)
            for (int spoke=0;spoke<24;spoke++)
            {
                var start=point.at+Quaternion.Euler(0,15*spoke,0)*Vector3.forward*(.48f+.29f*((ring+2)%5));
                if (side!=Vector3.zero && Vector3.Dot(start-point.at,side)<.36f) continue;
                if (!Physics.Raycast(start+Vector3.up*.24f,Vector3.down,out var hit,2.5f) || hit.normal.y<.72f) continue;
                // A capsule rests on the tangent of an inclined surface. A fixed height
                // above a vertical ray hit puts its lower hemisphere inside boarding ramps.
                float lift=Mathf.Max(.03f,.275f/hit.normal.y-.29f+.01f);
                var feet=hit.point+Vector3.up*lift;
                if (Physics.CheckCapsule(feet+Vector3.up*.29f,feet+Vector3.up*1.52f,.275f)) continue;
                eye.position=feet+Vector3.up*1.62f;
                eye.LookAt(point.at);
                if (level.Focus(feet,eye)!=point) continue;
                if (body && point is AlphaLevel.Mechanism action)
                {
                    body.transform.position=feet;
                    if (!action.Toggle(body)) continue;
                }
                return true;
            }
            return false;
        }

        static void VerifyClosers(AlphaLevel level,string map,CharacterController body)
        {
            int powered=0;
            foreach (var action in level.actions)
            {
                string id=map+" "+action.parts[0].node;
                body.transform.position=level.spawn;
                if (!action.autoClose)
                {
                    action.Reset(true);
                    action.Advance(10,body);
                    Assert.IsTrue(action.Open && !action.Moving,id);
                    action.Reset(action.startOpen);
                    continue;
                }
                powered++;
                Assert.IsTrue(action.Door,id);
                var box=action.parts[0].box;
                var normal=Quaternion.Euler(box.pitch,box.yaw,box.roll)*
                    (box.size.x<box.size.z ? Vector3.right : Vector3.forward);
                var middle=(box.center+action.parts[1].box.center)*.5f;
                foreach (int sign in new[]{-1,1})
                {
                    var passage=middle-body.center;
                    var away=passage+normal*(sign*2.5f);
                    body.transform.position=away;
                    action.Reset(false);
                    Assert.IsTrue(action.Toggle(body),id);
                    action.Advance(.5f,body);
                    action.Advance(1.8f,body);
                    Assert.IsTrue(action.Open && !action.Moving,id);
                    body.transform.position=passage;
                    action.Advance(5,body);
                    Assert.IsTrue(action.Open && !action.Moving,id+" closed on player");
                    body.transform.position=away;
                    action.Advance(1.9f,body);
                    Assert.IsTrue(action.Open && !action.Moving,id+" stale timer");
                    action.Advance(.17f,body);
                    Assert.IsTrue(!action.Open && action.Moving,id+" failed to start closing");
                    Assert.AreSame(Cue.OfficeDoorOpen.Clip(),action.Sound.clip,id);
                    body.transform.position=passage+normal*(sign*.55f);
                    action.Advance(.04f,body);
                    Assert.IsTrue(action.Open,id+" failed to reverse");
                    action.Advance(.5f,body);
                    body.transform.position=away;
                    for (int i=0;i<160;i++) action.Advance(1f/60,body);
                    Assert.IsFalse(action.Open || action.Moving,id+" failed to close");
                }
                action.Reset(action.startOpen);
            }
            int expected=map switch { "airport"=>9, "hotel"=>5, "train"=>5, "museum"=>2, _=>0 };
            Assert.AreEqual(expected,powered,map+" powered doors");
            level.ResetMechanisms();
        }

        static void VerifyMechanisms(AlphaLevel level,AlphaLevel.Map map,Transform eye,
            CharacterController body,Camera camera,List<string> problems)
        {
            var saved=new HashSet<string>();
            foreach (var a in level.actions)
            {
                a.Reset(false);
                Physics.SyncTransforms();
                string id=map.id+" "+a.label+" "+a.parts[0].node;
                if (a.Door)
                {
                    var panel=a.parts[0].box;
                    var normal=Quaternion.Euler(panel.pitch,panel.yaw,panel.roll)*
                        (panel.size.x<panel.size.z ? Vector3.right : Vector3.forward);
                    if (map.id=="museum" && !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("RR_WALK_PROOF")))
                    {
                        foreach(int d in new[]{1,-1})
                        {
                            camera.transform.position=a.at+normal*(1.7f*d)+Vector3.up*.53f;
                            camera.transform.LookAt(a.at+Vector3.up*.22f);
                            var name="door-"+a.parts[0].node+"-"+(d==1 ? "a":"b");
                            Capture(camera,name);
                            a.Reset(true);
                            Capture(camera,name+"-open");
                            a.Reset(false);
                            Physics.SyncTransforms();
                        }
                    }
                    if (!Reachable(level,a,eye,side:normal) || !Reachable(level,a,eye,side:-normal))
                        problems.Add(id+" unreachable from one side");
                }
                if (!Reachable(level,a,eye,body))
                {
                    problems.Add(id+" cannot open");
                    if (a.Door) a.Reset(true);
                    Physics.SyncTransforms();
                    continue;
                }
                Assert.IsTrue(a.Open && a.Moving,id);
                Assert.IsFalse(a.Toggle(body),id);
                Assert.IsTrue(a.Sound && a.Sound.clip,id);
                var expected=a.Door ? Cue.OfficeDoorOpen :
                    a.parts[0].node=="CashDrawer" ? Cue.RegisterOpen : Cue.OpenContainer;
                Assert.AreSame(expected.Clip(),a.Sound.clip,id);
                Assert.AreEqual(1,a.Sound.spatialBlend,id);
                var solid=a.parts[0].Solid;
                var center=solid.bounds.center;
                level.Advance(.2f,body);
                Assert.IsTrue(a.Moving,id);
                level.Advance(.4f,body);
                if (!a.Open || a.Moving || (solid.bounds.center-center).magnitude<.008f)
                    problems.Add(id+" failed to move");
                if (saved.Add(a.kind))
                {
                    camera.transform.SetPositionAndRotation(eye.position,eye.rotation);
                    Capture(camera,map.id+"-"+a.kind);
                }
                if (a.Door)
                {
                    // The passenger lane must be empty in the open pose.
                    var threshold=new Bounds(a.parts[0].box.center,Vector3.zero);
                    foreach (var leaf in a.parts) threshold.Encapsulate(leaf.box.center);
                    var low=threshold.center-Vector3.up*(a.parts[0].box.size.y*.5f);
                    if (Physics.CheckCapsule(low+Vector3.up*.46f,low+Vector3.up*1.47f,.26f))
                        problems.Add(id+" open doorway obstructed");
                    body.transform.position=center-Vector3.up;
                    if (a.Toggle(body)) problems.Add(id+" closed on visitor");
                }
                if (level.Focus(eye.position-Vector3.up*1.62f,eye)!=a && !Reachable(level,a,eye))
                    problems.Add(id+" cannot refocus");
                body.transform.position=eye.position-Vector3.up*1.62f;
                if (!a.Toggle(body)) problems.Add(id+" cannot close");
                level.Advance(.5f,body);
                if (a.Open || a.Moving || Vector3.Distance(solid.bounds.center,center)>.001f)
                    problems.Add(id+" failed to return");
                if (a.Door) a.Reset(true);
                Physics.SyncTransforms();
            }
            level.ResetMechanisms();
            foreach (var a in level.actions) Assert.AreEqual(a.startOpen,a.Open);
        }

        [UnityTest]
        public IEnumerator PickWalkInspectRestartAndReturnWithoutTouchingTheCareer()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var game=Object.FindAnyObjectByType<Robbery>();
            var background=InputSystem.settings.backgroundBehavior;
            float capture=Time.captureDeltaTime;
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            var pad=InputSystem.AddDevice<Gamepad>();
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var handler=typeof(Robbery).GetMethod("HandleInput",flags);
            FieldInfo Field(string name) => typeof(Robbery).GetField(name,flags);
            object Read(string name) => Field(name).GetValue(game);
            var session=typeof(GameSession).GetField("current",BindingFlags.NonPublic|BindingFlags.Static);
            var career=session.GetValue(null);
            void Tick(KeyboardState keys=default,MouseState pointer=default,GamepadState buttons=default)
            {
                InputSystem.QueueStateEvent(keyboard,keys);
                InputSystem.QueueStateEvent(mouse,pointer);
                InputSystem.QueueStateEvent(pad,buttons);
                InputSystem.Update();
                Pad.Poll(keyboard,mouse,false);
                handler.Invoke(game,new object[]{keyboard,mouse});
            }
            void Press(Key key) { Tick(new KeyboardState(key)); Tick(); }
            void Button(GamepadButton button) { Tick(buttons:new GamepadState(button)); Tick(); }
            try
            {
                var choices=(System.Array)Read("titleChoices");
                int at=0;
                while (at<choices.Length && choices.GetValue(at).ToString()!="AlphaLevels") at++;
                Assert.Less(at,choices.Length);
                for (int i=0;i<at;i++) Press(Key.DownArrow);
                Assert.AreEqual(at,Read("menuIndex"));
                Press(Key.Enter);
                Assert.IsTrue((bool)Read("alphaPicker"));
                Field("menuPointer").SetValue(game,new Vector2(-460,-96));
                Tick(pointer:new MouseState().WithButton(MouseButton.Left));
                Assert.IsNull(Read("alphaWorld"));
                // Cancel the pending pointer click. Space opens the original unpopulated tour.
                Field("menuPointer").SetValue(game,Vector2.zero);
                Tick();
                Press(Key.Space);
                var level=(AlphaLevel)Read("alpha");
                Assert.IsNotNull(level);
                var player=game.GetComponentInParent<CharacterController>();
                // The first batch frame after scene activation can have zero elapsed time.
                Time.captureDeltaTime=1f/60;
                yield return null;
                Assert.Greater(Time.deltaTime,0);
                for (int step=0;step<8;step++) Tick(new KeyboardState(Key.W));
                var distance=Vector3.ProjectOnPlane(player.transform.position-level.spawn,Vector3.up);
                Assert.Greater(distance.magnitude,.20f);
                Press(Key.R);
                Assert.Less(Vector3.Distance(level.spawn,player.transform.position),.12f);
                var point=System.Array.Find(level.actions,a=>!a.Door);
                Assert.NotNull(point);
                player.enabled=false;
                var probe=new GameObject("Inspection probe").transform;
                Assert.IsTrue(Reachable(level,point,probe));
                game.PlaceVisitor(probe.position-Vector3.up*1.62f,probe.eulerAngles.y,
                    Mathf.DeltaAngle(0,probe.eulerAngles.x));
                Object.Destroy(probe.gameObject);
                Press(Key.E);
                Assert.AreSame(point,Read("alphaFocus"),"Input should select the aimed handle");
                Assert.IsTrue(point.Open,$"Blocked at {player.transform.position} and {point.at}");
                Assert.AreSame(Cue.OpenContainer.Clip(),point.Sound.clip);
                Assert.IsNull(Read("reading"));
                level.Advance(1,player);
                Assert.IsFalse(point.Moving);
                Press(Key.Tab);
                Assert.IsNull(Read("career"));
                Assert.AreSame(career,session.GetValue(null));
                Button(GamepadButton.West);
                Assert.IsFalse(point.Open);
                Press(Key.R);
                Assert.IsFalse(point.Moving);
                Assert.IsFalse(point.Open);
                Assert.IsNull(Read("reading"));
                Press(Key.Escape);
                Assert.IsNull(Read("alphaWorld"));
                Button(GamepadButton.DpadDown);
                Button(GamepadButton.North);
                var hotel=(AlphaLevel)Read("alpha");
                Assert.AreEqual("hotel",AlphaLevel.Maps[(int)Read("alphaSelection")].id);
                Assert.IsNotEmpty(hotel.links);
                var lift=hotel.links[0];
                player=game.GetComponentInParent<CharacterController>();
                player.enabled=false;
                probe=new GameObject("Lift probe").transform;
                Assert.IsTrue(Reachable(hotel,lift,probe));
                game.PlaceVisitor(probe.position-Vector3.up*1.62f,probe.eulerAngles.y,
                    Mathf.DeltaAngle(0,probe.eulerAngles.x));
                Object.Destroy(probe.gameObject);
                Button(GamepadButton.West);
                Assert.Less(Vector3.Distance(lift.to,player.transform.position),.12f);
                Button(GamepadButton.Start);
                Assert.IsNull(Read("alphaWorld"));
                Assert.IsTrue((bool)Read("alphaPicker"));
                Button(GamepadButton.East);
                Assert.IsFalse((bool)Read("alphaPicker"));
                Assert.AreSame(career,session.GetValue(null));
                Assert.IsNull(RaidFacts.Active);
            }
            finally
            {
                game.LeaveAlphaLevel();
                Time.captureDeltaTime=capture;
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                Pad.Poll(Keyboard.current,Mouse.current,false);
            }
        }

        [UnityTest]
        public IEnumerator WalkAllRoutesAndReachEveryFixtureWithoutAJob()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var problems=new List<string>();
            var game=Object.FindAnyObjectByType<Robbery>();
            var eye=new GameObject("Probe").transform;
            var camera=game.GetComponent<Camera>();
            for (int i=0; i<AlphaLevel.Maps.Length;i++)
            {
                var map=AlphaLevel.Maps[i];
                Assert.IsTrue(map.Asset<Texture2D>("Preview.jpg"));
                game.EnterAlphaLevel(i);
                yield return null;
                var level=game.Visiting;
                Assert.NotNull(level,map.id);
                Assert.IsNotEmpty(level.walks);
                Assert.IsNotEmpty(level.inspections);
                Assert.IsNotEmpty(level.palette);
                Assert.IsTrue(level.Atlas);
                Assert.IsTrue(System.Array.Exists(level.actions,a=>a.Door),map.id);
                Assert.IsTrue(System.Array.Exists(level.actions,a=>!a.Door),map.id);
                var body=game.GetComponentInParent<CharacterController>();
                Assert.IsTrue(body,map.id);
                Assert.IsNull(Object.FindAnyObjectByType<Store>());
                Assert.IsNull(Object.FindAnyObjectByType<MissionBend>());
                Assert.IsNull(Object.FindAnyObjectByType<DroppedItem>());
                Assert.IsNull(Object.FindAnyObjectByType<CashierReactions>());
                Assert.IsNull(RaidFacts.Active);
                if (map.id=="airport")
                {
                    CheckTerminalEntrance(game,body);
                    CheckPier(game,body);
                }
                if (map.id=="ship") CheckContainerDoors(game,body,camera);
                if (map.id=="museum") CheckTravelCase(game,body,camera);
                bool sweep=System.Environment.GetEnvironmentVariable("RR_WALK_MOTION")=="1";
                int n=0;
                foreach (var view in level.views)
                {
                    if (view.name is "Club" or "Baggage claim" or "Archive" or "Salt lounge" or "Hangar"
                        or "Manta Works" or "Skimmer cabin" or "Sunfish cabin" or "Grand lobby"
                        or "Guest gallery" or "Observation" or "Dining" or "Berth" or "Registry"
                        or "Lower hold" or "Inside D9" or "Wheelhouse")
                        VerifyCeiling(game,body,view,problems);
                    game.PlaceVisitor(view.at,view.yaw,view.pitch);
                    Capture(camera,map.id+"-"+n++,sweep);
                }
                foreach (var path in level.walks)
                    if (path.name is "Sunfish boarding" or "Skimmer boarding") CheckBoarding(game,body,path);
                foreach (var action in level.actions) if (action.Door) action.Reset(true);
                Physics.SyncTransforms();
                CheckLandings(game,body,map.id,problems);
                int coverCount=0;
                foreach (var path in level.walks)
                {
                    if (!WalkRoute(game,body,path,out string error)) problems.Add(map.id+" "+error);
                    else if (path.name.StartsWith("Cover ",System.StringComparison.Ordinal))
                    {
                        CheckCover(game,body,path.name,problems);
                        if (!WalkRoute(game,body,path,out error,returning:true)) problems.Add(map.id+" "+error);
                        coverCount++;
                    }
                    CheckDescent(game,body,path,problems);
                }
                if (map.id=="train") Assert.AreEqual(28,coverCount);
                body.enabled=false;
                Physics.SyncTransforms();
                foreach (var p in level.inspections)
                    if (p.Travel || !p.Replaced && !Reachable(level,p,eye)) problems.Add(map.id+" inspection "+p.label+" "+p.at);
                foreach (var p in level.links)
                {
                    if (!p.Travel || !Reachable(level,p,eye)) problems.Add(map.id+" link "+p.label+" "+p.at);
                    if (Physics.CheckCapsule(p.to+Vector3.up*.29f,p.to+Vector3.up*1.52f,.275f) ||
                        !Physics.Raycast(p.to+Vector3.up*.1f,Vector3.down,.4f))
                        problems.Add(map.id+" landing "+p.label+" "+p.to);
                }
                VerifyMechanisms(level,map,eye,body,camera,problems);
                VerifyClosers(level,map.id,body);
                Debug.Log($"Tested {map.id} {level.actions.Length} mechanisms");
                Debug.Log($"Walked {map.id} {level.walks.Length} routes, {level.inspections.Length} fixtures, {level.links.Length} transitions");
                game.LeaveAlphaLevel();
                yield return null;
                Assert.IsNull(game.GetComponentInParent<CharacterController>());
                Assert.IsNull(Object.FindAnyObjectByType<BoxCollider>());
            }
            Object.Destroy(eye.gameObject);
            Assert.IsEmpty(problems,string.Join("\n",problems));
        }
    }
}
#endif
