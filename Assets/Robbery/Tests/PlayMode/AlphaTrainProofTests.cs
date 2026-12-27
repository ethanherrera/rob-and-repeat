#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    // Sample interactions at standing height on the routes exercised by the
    // walking suite. Use the live visit's actors, cutters, locks and rolled loot.
    public sealed class AlphaTrainProofTests : AlphaVisitTests
    {
        Robbery game;
        CharacterController body;
        Camera view;
        Random.State previous;

        [UnitySetUp]
        public IEnumerator EnterCopperlark()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            previous=Random.state;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game=Object.FindAnyObjectByType<Robbery>();
            game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="train"),1234);
            body=game.GetComponentInParent<CharacterController>();
            view=game.GetComponent<Camera>();
        }

        [TearDown]
        public void Leave()
        {
            if (game && game.Visiting!=null) game.LeaveAlphaLevel();
            if (Application.productName=="RobAndRepeatRegression") Random.state=previous;
        }

        void Look(Vector3 feet,Vector3 target)
        {
            var aim=Quaternion.LookRotation(target-feet-Vector3.up*1.62f).eulerAngles;
            game.PlaceVisitor(feet,aim.y,Mathf.DeltaAngle(0,aim.x));
            Physics.SyncTransforms();
        }

        void Frame(string name) => AlphaLevelTests.Capture(view,"live-train-"+name);

        void Lift(string name,string id,string frame)
        {
            var actor=game.alphaPeople.Find(p=>p.Spec.name==name);
            Assert.AreEqual(id,actor.Spec.credential);
            Look(actor.Pivot.position-actor.Facing*1.12f,actor.Body.bounds.center);
            Assert.AreSame(actor,game.AlphaTarget(new Ray(view.transform.position,view.transform.forward),1.45f));
            Frame(frame);
            var grid=actor.Inventory.Grid;
            Assert.True(grid.QuickTransfer(grid.SmallestStack(id),game.AlphaBag),name);
            Assert.True(game.AlphaHas(id));
        }

        void Open(int index,Vector3 feet,string frame,string need="")
        {
            var action=game.Visiting.actions[index];
            var stock=game.AlphaContents(action);
            Assert.AreEqual(need,stock.Gate.requires,action.label);
            Look(feet,action.at);
            Assert.AreSame(action,game.Visiting.Focus(body.transform.position,game.transform),action.label);
            Frame(frame+"-closed");
            game.TickAlphaLoot(action,true);
            Assert.True(action.Open,action.label);
            action.Advance(.65f,body);
            Physics.SyncTransforms();
            Assert.False(action.Moving,action.label);
            if (action.Door)
            {
                game.TickAlphaLoot(action,false);
                Look(feet,action.at+Vector3.up*.34f);
                Frame(frame);
                return;
            }
            Assert.True(stock.Model && stock.Model.gameObject.activeInHierarchy,action.label);
            Debug.Log("Copperlark "+frame+" contains "+stock.Item.definitionId);
            Look(feet,stock.Model.position);
            Frame(frame);
            Look(feet+Vector3.right*.31f,stock.Model.position+Vector3.up*.055f);
            Frame(frame+"-side");
            Look(feet,action.at);
            Assert.True(TransferAlphaStorage(game,action),action.label);
            Assert.IsNull(stock.Item,action.label);
            Assert.False(action.Open || action.Moving,action.label);
        }

        [Test]
        public void WestParcelCashAndBellwickSteps()
        {
            var exit=System.Array.Find(game.LiveJob.exits,e=>e.name=="Bellwick steps");
            Look(new Vector3(-10.89f,.04f,-3.63f),new Vector3(-8.36f,1.27f,-5.5f));
            Frame("parcel-stand");
            int before=game.AlphaBag.Value;
            Open(35,new Vector3(-9.396f,.04f,-4.46f),"parcel");
            Assert.AreEqual(before+50,game.AlphaBag.Value);
            Look(new Vector3(-2.243f,.04f,-4.9f),exit.at+Vector3.up*.39f);
            Frame("bellwick");
            Look(exit.at,new Vector3(-3.22f,.94f,-4.65f));
            Frame("bellwick-return");
        }

        [Test]
        public void PorterKeyAndSleeperRelayOpenBlueSevenWithoutTheLidAlarm()
        {
            Lift("Parcel porter",ItemDefinition.StaffKey,"porter-rear");
            var panel=System.Array.Find(game.LiveJob.panels,p=>p.name=="Sleeper relay");
            Look(new Vector3(22.35f,.04f,-.53f),panel.at);
            Frame("relay");
            Assert.True(game.AlphaPanel(new Ray(view.transform.position,view.transform.forward),true));
            Assert.True(game.AlphaBypassed);
            Frame("relay-off");
            Assert.True(game.AlphaContents(game.Visiting.actions[17]).Gate.alarm);
            Open(17,new Vector3(34.54f,.04f,.11f),"seven",ItemDefinition.StaffKey);
        }

        [Test]
        public void ConductorCardOpensParlorGangwayAndPayroll()
        {
            Lift("Conductor",ItemDefinition.StaffCard,"conductor-rear");
            // Wait for the freight guard to walk away from the strongbox.
            var guard=game.alphaPeople.Find(a=>a.Spec.name=="Freight guard");
            for (int i=0;i<200 && guard.Pivot.position.x>50.6f;i++) game.TickAlphaPeople(.05f);
            Assert.LessOrEqual(guard.Pivot.position.x,50.6f);
            Open(7,new Vector3(37.82f,.04f,0),"gangway",ItemDefinition.StaffCard);
            Assert.True(game.AlphaAlerted);
            Assert.AreEqual("GoldBar",game.AlphaContents(game.Visiting.actions[18]).Item.definitionId);
            Open(18,new Vector3(52.58f,.04f,-.07f),"payroll",ItemDefinition.StaffCard);
        }
    }
}
#endif
