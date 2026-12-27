#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class AlphaSecurityTests : AlphaVisitTests
    {
        Robbery game;
        static int Museum => System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="museum");

        [UnitySetUp]
        public IEnumerator FromTitle()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
        }

        [TearDown]
        public void Leave()
        {
            if (game && game.LiveJob!=null) game.LeaveAlphaLevel();
        }

        [Test]
        public void PracticeAlarmsKeepLocalGuardsWithoutDispatchOnEitherArrival()
        {
            for(int i=0;i<AlphaLevel.Maps.Length;i++)
            for(int side=0;side<2;side++)
            {
                game.EnterAlphaJob(i,168+side);
                var job=game.LiveJob;
                Assert.AreSame(job.exits[side],job.Arrival,job.id);
                Assert.AreEqual(job.people.Length,game.alphaPeople.Count,job.id);
                Assert.True(game.alphaPeople.Exists(a=>a.Spec.guard && a.Pivot.gameObject.activeInHierarchy),job.id);
                game.AlphaReport(game.transform.position,alarm:true);
                Assert.True(game.AlphaAlerted,job.id);
                for(int tick=0;tick<120;tick++)
                {
                    game.TickAlphaSecurity(.05f);
                    game.TickAlphaPeople(.05f);
                }
                Assert.IsNull(game.GetComponent<MissionBend>(),job.id);
                Assert.IsNull(game.GetComponent<Store>(),job.id);
                game.LeaveAlphaLevel();
            }
        }

        [Test]
        public void VesperStaffStayAccessibleAndAllPatrolLegsHaveFloorAndHeadroom()
        {
            game.EnterAlphaJob(Museum,1234);
            Physics.SyncTransforms();
            void Check(Vector3 feet,string label)
            {
                const int layers=Physics.DefaultRaycastLayers;
                const QueryTriggerInteraction solid=QueryTriggerInteraction.Ignore;
                Assert.True(Physics.Raycast(feet+Vector3.up*.2f,Vector3.down,.3f,layers,solid),
                    label+" missing floor at "+feet);
                Assert.False(Physics.CheckCapsule(feet+Vector3.up*.36f,feet+Vector3.up*1.45f,.35f,layers,solid),
                    label+" lacks clearance at "+feet);
            }
            foreach(var person in game.LiveJob.people)
            {
                var path=person.route;
                Check(path[0],person.name);
                for(int i=1;i<path.Length;i++)
                {
                    int steps=Mathf.CeilToInt((path[i]-path[i-1]).magnitude/.15f);
                    for(int n=1;n<=steps;n++) Check(Vector3.Lerp(path[i-1],path[i],(float)n/steps),person.name);
                }
                if (string.IsNullOrEmpty(person.credential)) continue;
                Check(path[0]-Quaternion.Euler(0,person.yaw,0)*Vector3.forward*1.15f,person.name);
                foreach(var p in path)
                {
                    // Each credential stays in its respective public room.
                    if (person.credential==ItemDefinition.StaffCard) Assert.That(p.x,Is.InRange(-6.5f,6.5f));
                    else Assert.That(p.x,Is.InRange(-15.5f,-7.5f));
                    Assert.That(p.z,Is.InRange(-9.5f,-4.5f));
                }
            }
            foreach(var p in game.LiveJob.exits) Check(p.at,p.name);
            foreach(var p in game.LiveJob.landmarks) Check(p.at,p.name);
            foreach(var gate in game.LiveJob.gates)
            {
                var action=game.Visiting.actions[gate.action];
                string expected=action.parts[0].node switch
                {
                    "Portal21L" or "Portal12L" or "Portal13L" or "Portal22L"=>ItemDefinition.StaffCard,
                    "Portal15L" or "Portal25L"=>ItemDefinition.StaffKey,
                    _=>null
                };
                Assert.AreEqual(expected,gate.requires,action.label);
                Assert.False(action.Open);
            }
            Assert.AreEqual(6,game.LiveJob.gates.Length);
        }

        [TestCase(1234,"Portal1L","Portal3L")]
        [TestCase(1235,"Portal20L","Portal11L")]
        public void BothMuseumLandingsReachTheGalleryWithoutCredentials(int seed,string outside,string inside)
        {
            game.EnterAlphaJob(Museum,seed);
            foreach(string node in new[]{outside,inside,"Portal21L","Portal22L"})
            {
                var door=System.Array.Find(game.Visiting.actions,a=>a.parts[0].node==node);
                Assert.NotNull(door,node);
                if (!door.Open) game.TickAlphaLoot(door,true);
                Assert.AreEqual(node==outside || node==inside,door.Open,node);
                door.Reset(door.Open);
            }
        }

        [Test]
        public void HireFloatCanBeTakenBeforeEnteringTheMuseum()
        {
            game.EnterAlphaJob(Museum,1234);
            var hire=System.Array.Find(game.Visiting.actions,a=>a.parts[0].node=="Tray13P0");
            var feet=new Vector3(4.51f,.03f,-18.12f);
            var aim=Quaternion.LookRotation(hire.at-feet-Vector3.up*1.62f).eulerAngles;
            game.PlaceVisitor(feet,aim.y,aim.x);
            Physics.SyncTransforms();
            Assert.AreSame(hire,game.Visiting.Focus(feet,game.transform));
            Assert.AreEqual(ItemDefinition.Cash,game.AlphaContents(hire).Item.definitionId);
            var initial=game.AlphaBag.Value;
            game.TickAlphaLoot(hire,true);
            Assert.True(hire.Open);
            game.Visiting.Advance(.5f,game.transform.parent.GetComponent<CharacterController>());
            Assert.False(hire.Moving);
            Assert.True(TransferAlphaStorage(game,hire));
            Assert.AreEqual(initial+100,game.AlphaBag.Value);
            Assert.IsNull(game.AlphaContents(hire).Item);
            Assert.False(game.AlphaAlerted);
            var exit=System.Array.Find(game.LiveJob.exits,e=>e.name=="South ferry");
            Assert.Less(Vector3.Distance(feet,exit.at),3);
            Assert.False(Physics.Linecast(feet+Vector3.up,exit.at+Vector3.up,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore));
        }

        [UnityTest]
        public IEnumerator WitnessSightRespectsTheClosedEntranceSeam()
        {
            game.EnterAlphaJob(Museum,1234);
            var eye=new Vector3(0,1.3f,-14.8f);
            var target=new Vector3(0,1.3f,-11.5f);
            var door=game.Visiting.actions[0];
            foreach (bool open in new[]{false,true})
            {
                door.Reset(open);
                Physics.SyncTransforms();
                Assert.AreEqual(open,Robbery.AlphaUnobstructed(target,eye));
                Assert.AreEqual(open,Robbery.AlphaUnobstructed(target+Vector3.right*.9f,eye));
            }
            yield break;
        }

        Ray WestPanel()
        {
            var panel=game.LiveJob.panels[0].at;
            game.PlaceVisitor(new Vector3(-25.35f,.03f,12),90);
            Physics.SyncTransforms();
            return new Ray(game.transform.position,panel-game.transform.position);
        }

        void StandAtCase()
        {
            var view=System.Array.Find(game.Visiting.views,v=>v.name=="Collections latch");
            game.PlaceVisitor(view.at,view.yaw,view.pitch);
            Physics.SyncTransforms();
            game.TickAlphaSecurity(.2f);
        }

        [UnityTest]
        public IEnumerator ObservedTheftReportsOnePositionAndBypassKeepsWitnesses()
        {
            game.EnterAlphaJob(Museum,1234);
            StandAtCase();
            var incident=System.Array.Find(game.Visiting.actions,a=>a.parts[0].node=="TravelDoor").at;
            Assert.False(game.AlphaWitnessed(incident));
            game.AlphaReport(incident);
            Assert.False(game.AlphaAlerted,"A camera prop cannot witness a theft");
            game.AlphaReport(incident,alarm:true);
            Assert.True(game.AlphaAlerted);
            Assert.AreEqual(incident,game.AlphaLastReport);
            game.AlphaReport(incident+Vector3.right*.1f,alarm:true);
            Assert.AreEqual(incident,game.AlphaLastReport,"Repeated event moved the investigation");
            Assert.True(game.AlphaPanel(WestPanel(),true));
            Assert.True(game.AlphaBypassed);
            Assert.True(game.AlphaAlerted,"Cutters cannot retract an existing report");
            game.TickAlphaSecurity(5);
            Assert.False(game.AlphaAlerted);
            StandAtCase();
            game.AlphaReport(incident);
            Assert.False(game.AlphaAlerted,"Nobody can see through the closed Collections doors");
            var clerk=game.alphaPeople.Find(a=>a.Spec.credential==ItemDefinition.StaffCard);
            var visible=clerk.Pivot.position+clerk.Facing*.65f;
            game.PlaceVisitor(visible,180);
            Physics.SyncTransforms();
            Assert.True(game.AlphaWitnessed(visible),"Clerk must see an act right in front");
            game.AlphaReport(visible);
            Assert.True(game.AlphaAlerted,"Local witnesses remain effective without electronics");
            game.LeaveAlphaLevel();
            Assert.False(game.AlphaBypassed);
            Assert.False(game.AlphaAlerted);
            yield return null;
            game.EnterAlphaJob(Museum,1234);
            Assert.False(game.AlphaBypassed);
            StandAtCase();
        }

        [UnityTest]
        public IEnumerator CollectionsContactRequiresSuccessfulOpeningAndHonoursThePanel()
        {
            foreach(bool offline in new[]{false,true})
            {
                game.EnterAlphaJob(Museum,1234);
                if (offline) Assert.True(game.AlphaPanel(WestPanel(),true));
                StandAtCase();
                var latch=System.Array.Find(game.Visiting.actions,a=>a.parts[0].node=="TravelDoor");
                Assert.AreEqual("Royale",game.AlphaContents(latch).Item.definitionId);
                Assert.AreSame(latch,game.Visiting.Focus(game.transform.parent.position,game.transform));
                game.TickAlphaLoot(latch,true);
                Assert.False(latch.Open,"Panel does not release the case lock");
                Assert.False(game.AlphaAlerted,"A failed attempt is not an armed opening");
                TakeCredential(game,ItemDefinition.StaffKey);
                game.TickAlphaLoot(latch,true);
                Assert.True(latch.Open);
                Assert.AreEqual(!offline,game.AlphaAlerted);
                var guard=game.alphaPeople.Find(a=>a.Spec.name=="Collections guard");
                Assert.AreEqual(!offline,guard.Searching>0,"Only a live contact dispatches the guard");
                if (!offline)
                {
                    latch.Advance(.5f,game.GetComponentInParent<CharacterController>());
                    Assert.False(latch.Moving);
                    AlphaLevelTests.Capture(game.GetComponent<Camera>(),"live-museum-collections");
                }
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        [Test]
        public void WalkPanelAndDeepCrateAreUsableAtStandingHeight()
        {
            game.EnterAlphaJob(Museum,1234);
            var camera=game.GetComponent<Camera>();
            var body=game.GetComponentInParent<CharacterController>();
            var panel=game.LiveJob.panels[1].at;
            game.PlaceVisitor(new Vector3(-3.02f,.03f,11.43f),121,5);
            Physics.SyncTransforms();
            var eye=game.transform.position;
            Assert.True(game.AlphaPanel(new Ray(eye,panel-eye),false));
            game.TickAlphaSecurity(.2f);
            AlphaLevelTests.Capture(camera,"live-museum-walk");

            int checkedCrates=0;
            foreach(var crate in game.Visiting.actions)
            {
                var part=crate.parts[0];
                if (!part.node.StartsWith("Crate",System.StringComparison.Ordinal)) continue;
                var box=System.Array.Find(game.Visiting.boxes,b=>b.name=="Crate" &&
                    Vector3.ProjectOnPlane(part.pivot-b.center,Vector3.up).sqrMagnitude<.5f);
                Assert.NotNull(box,part.node);
                var inward=Vector3.ProjectOnPlane(part.pivot-box.center,Vector3.up).normalized;
                var at=box.center-1.43f*inward;
                at.y=.03f;
                float yaw=Quaternion.LookRotation(inward).eulerAngles.y;
                game.PlaceVisitor(at,yaw,30);
                Physics.SyncTransforms();
                Assert.AreSame(crate,game.Visiting.Focus(body.transform.position,game.transform),part.node);
                var closed=part.Solid.bounds;
                // Route tests exercise the seal. Here all ten lids must clear the stock.
                game.TickAlphaLoot(crate,true);
                crate.Advance(.5f,body);
                Assert.True(crate.Open && !crate.Moving,part.node);
                Physics.SyncTransforms();

                var stock=game.AlphaContents(crate);
                var item=VisibleBounds(stock.Model);
                var packing=VisibleBounds(stock.Packing);
                Assert.That(packing.min.y,Is.EqualTo(.115f).Within(.005f),part.node);
                Assert.That(item.min.y,Is.EqualTo(packing.max.y).Within(.005f),part.node);
                foreach(var volume in new[]{packing,item})
                {
                    Assert.LessOrEqual(Mathf.Abs(volume.center.x-box.center.x)+volume.extents.x,.5745f,part.node);
                    Assert.LessOrEqual(Mathf.Abs(volume.center.z-box.center.z)+volume.extents.z,.5265f,part.node);
                    Assert.False(closed.Intersects(volume),part.node+" closed");
                    Assert.False(part.Solid.bounds.Intersects(volume),part.node+" open");
                }

                var walk=new PlayerMotion();
                for (int i=0;i<20;i++)
                    walk.Move(body,inward*PlayerMotion.WalkSpeed,false,1f/60,game,false,false);
                game.transform.LookAt(item.center);
                if (part.node=="Crate38") AlphaLevelTests.Capture(camera,"live-museum-crate");
                Assert.AreSame(crate,game.Visiting.Focus(body.transform.position,game.transform),part.node);
                // The collision shell spans the hollow crate. Compare the line of sight
                // with the actual inner rim measured from museum_motion.py.
                eye=game.transform.position;
                float inner=Mathf.Abs(inward.x)>.5f ? .5785f : .5295f;
                float t=Mathf.InverseLerp(Vector3.Dot(eye-box.center,inward),
                    Vector3.Dot(item.center-box.center,inward),-inner);
                float sight=Mathf.Lerp(eye.y,item.center.y,t);
                Assert.Greater(sight,1.232f,$"{part.node} rim blocks {eye:F3} to {item.center:F3}");
                CloseAlphaStorage(game,crate);
                checkedCrates++;
            }
            Assert.AreEqual(10,checkedCrates);
        }

        static Bounds VisibleBounds(Transform prop)
        {
            Assert.NotNull(prop);
            var meshes=prop.GetComponentsInChildren<MeshRenderer>();
            Assert.IsNotEmpty(meshes,prop.name);
            var bounds=meshes[0].bounds;
            foreach(var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            return bounds;
        }

        [UnityTest]
        public IEnumerator CutNeedsToolAndClearReachAndSpendsOneKit()
        {
            game.EnterAlphaJob(Museum,1234);
            var pack=game.AlphaBag;
            var ray=WestPanel();
            int slot=pack.SmallestStack(ItemDefinition.Cutters);
            Assert.GreaterOrEqual(slot,0);
            pack.Discard(slot);
            Assert.True(game.AlphaPanel(ray,true));
            Assert.False(game.AlphaBypassed);
            Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.Cutters)));
            Assert.False(game.AlphaPanel(new Ray(ray.origin-ray.direction*2,ray.direction),true));
            Assert.False(game.AlphaPanel(new Ray(new Vector3(-23,1.3f,12),Vector3.left),true),
                "A wall must block the panel from Receiving");
            Assert.True(game.AlphaPanel(ray,false));
            Assert.False(game.AlphaBypassed);
            Assert.True(game.AlphaPanel(ray,true));
            Assert.True(game.AlphaBypassed);
            Assert.AreEqual(-1,pack.SmallestStack(ItemDefinition.Cutters));
            Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.Cutters)));
            Assert.True(game.AlphaPanel(ray,true));
            Assert.GreaterOrEqual(pack.SmallestStack(ItemDefinition.Cutters),0,"Already offline");
            yield break;
        }

        [UnityTest]
        public IEnumerator OnlyThePanelConsumesCuttersAndItCannotRecallBrokenGlass()
        {
            foreach(bool panelFirst in new[]{false,true})
            {
                game.EnterAlphaJob(Museum,1234);
                var exhibit=System.Array.Find(game.Visiting.actions,a=>a.parts[0].node=="Glass1");
                if (panelFirst) Assert.True(game.AlphaPanel(WestPanel(),true));
                var feet=new Vector3(-3.63f,.03f,-.85f);
                game.PlaceVisitor(feet,0);
                game.transform.LookAt(exhibit.at);
                Physics.SyncTransforms();
                Assert.AreSame(exhibit,game.Visiting.Focus(feet,game.transform));
                game.TickAlphaLoot(exhibit,true);
                Assert.False(exhibit.Open);
                game.TickAlphaLoot(exhibit,false,true);
                Assert.True(exhibit.Open);
                Assert.AreEqual(!panelFirst,game.AlphaAlerted,"Only a live contact should report");
                Assert.AreEqual(panelFirst?0:1,game.AlphaBag.UnitsOf(ItemDefinition.Cutters));
                Assert.False(exhibit.parts[0].Solid.enabled);
                if (!panelFirst) Assert.True(game.AlphaPanel(WestPanel(),true));
                Assert.True(game.AlphaBypassed);
                Assert.AreEqual(!panelFirst,game.AlphaAlerted,"Cutting power cannot recall a report");
                game.LeaveAlphaLevel();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EveryLevelMountsCamerasAndEitherPanelDisablesTheCircuit()
        {
            for (int map=0;map<AlphaLevel.Maps.Length;map++)
            {
                game.EnterAlphaJob(map,1234);
                var job=game.LiveJob;
                var devices=game.AlphaRoot.Find("Local security");
                Assert.NotNull(devices,job.id);
                Assert.AreEqual(job.panels.Length+job.cameras.Length,devices.childCount,job.id);
                var alarm=devices.GetComponent<AudioSource>();
                Assert.AreSame(Cue.BuildingAlarm.Clip(),alarm.clip,job.id);
                Assert.IsFalse(alarm.loop,job.id);
                game.TickAlphaSecurity(.2f);
                foreach(var camera in job.cameras)
                {
                    var light=devices.Find(camera.name).Find("PanJoint/CameraBody/StatusLight");
                    Assert.True(light.GetComponent<Renderer>().enabled,camera.name);
                }
                var panels=devices.GetComponentsInChildren<BoxCollider>();
                Assert.AreEqual(job.panels.Length,panels.Length,job.id);
                foreach(var panel in panels)
                {
                    var face=panel.transform;
                    Assert.True(face.Find("Armed").GetComponent<Renderer>().enabled,face.name);
                    var from=face.position+face.forward+Vector3.up*.3f;
                    var ray=new Ray(from,face.position-from);
                    Assert.True(game.AlphaPanel(ray,false),job.id+" "+face.name+" blocked at "+from);
                    Assert.False(game.AlphaBypassed);
                }
                var last=panels[panels.Length-1].transform;
                Assert.True(game.AlphaPanel(new Ray(last.position+last.forward,-last.forward),true),job.id);
                Assert.True(game.AlphaBypassed,job.id);
                foreach(var panel in panels)
                {
                    Assert.True(panel.transform.Find("Disarmed").GetComponent<Renderer>().enabled);
                    Assert.False(panel.transform.Find("Armed").GetComponent<Renderer>().enabled);
                }
                foreach(var camera in job.cameras)
                {
                    var light=devices.Find(camera.name).Find("PanJoint/CameraBody/StatusLight");
                    Assert.True(light.GetComponent<Renderer>().enabled,"Prop must stay unchanged "+camera.name);
                }
                game.LeaveAlphaLevel();
                Assert.False(game.AlphaBypassed);
                yield return null;
                Assert.True(devices==null,job.id+" left security devices behind");
            }
        }
    }
}
#endif
