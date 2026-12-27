#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    // Sample the actual job at standing height. The walking suite covers travel
    // between stops. Every lock and piece of stock here uses the live visit.
    public sealed class AlphaAirportProofTests : AlphaVisitTests
    {
        Robbery game;
        Camera eye;
        CharacterController body;

        void Look(Vector3 feet,Vector3 target)
        {
            var aim=Quaternion.LookRotation(target-feet-Vector3.up*1.62f).eulerAngles;
            game.PlaceVisitor(feet,aim.y,Mathf.DeltaAngle(0,aim.x));
            Physics.SyncTransforms();
        }

        void Frame(string name,bool warm=false) => AlphaLevelTests.Capture(eye,"verified-airport-"+name,warm:warm);

        void Lift(string name,string id,string frame)
        {
            var actor=game.alphaPeople.Find(a=>a.Spec.name==name);
            Assert.NotNull(actor,name);
            Assert.AreEqual(id,actor.Spec.credential);
            Look(actor.Pivot.position-actor.Facing*1.15f,actor.Body.bounds.center);
            Assert.AreSame(actor,game.AlphaTarget(new Ray(eye.transform.position,eye.transform.forward),1.45f));
            Frame(frame);
            var grid=actor.Inventory.Grid;
            Assert.True(grid.QuickTransfer(grid.SmallestStack(id),game.AlphaBag),name);
            Assert.True(game.AlphaHas(id),name);
        }

        void Open(int index,Vector3 feet,string frame,string need="",string prize=null,Vector3 closer=default)
        {
            var level=game.Visiting;
            var action=level.actions[index];
            var stock=game.AlphaContents(action);
            Assert.AreEqual(need,stock.Gate.requires,action.label);
            Look(feet,action.at);
            Assert.AreSame(action,level.Focus(feet,game.transform),action.label);
            Frame(frame+"-closed");
            game.TickAlphaLoot(action,true);
            Assert.True(action.Open,action.label);
            action.Advance(.65f,body);
            Physics.SyncTransforms();
            Assert.False(action.Moving,action.label);
            if (action.Door)
            {
                game.TickAlphaLoot(action,false);
                Look(feet,action.at+Vector3.up*.36f);
                Frame(frame);
                return;
            }
            Assert.True(stock.Model && stock.Model.gameObject.activeInHierarchy,action.label);
            if (prize!=null) Assert.AreEqual(prize,stock.Item.definitionId);
            else Assert.True(stock.Item.IsCash,action.label);
            Look(feet,stock.Model.position);
            Frame(frame);
            Look(closer,stock.Model.position+Vector3.up*.075f);
            Frame(frame+"-near");
            if (action.kind=="drawer")
            {
                // Stand beside the open tray so its tall front does not mask the bill.
                Look(new Vector3(-4.815f,.08f,14.17f),stock.Model.position);
                Frame(frame+"-side");
                Look(new Vector3(-7.025f,.08f,14.02f),stock.Model.position);
                Frame(frame+"-reverse");
            }
            Look(feet,action.at);
            Assert.True(TransferAlphaStorage(game,action),action.label);
            Assert.IsNull(stock.Item,action.label);
            Assert.False(action.Open || action.Moving,action.label);
        }

        [UnityTest]
        public IEnumerator CafeCashSunfishPearlsAndArchiveBullion()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=Random.state;
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                game=Object.FindAnyObjectByType<Robbery>();
                game.EnterAlphaJob(System.Array.FindIndex(AlphaLevel.Maps,m=>m.id=="airport"),1234);
                body=game.GetComponentInParent<CharacterController>();
                eye=game.GetComponent<Camera>();
                yield return null;

                Look(new Vector3(-3.18f,.08f,12.09f),new Vector3(-6.52f,1.08f,14.85f));
                // The first render into a fresh target can still show the menu.
                Frame("cafe",warm:true);
                Look(new Vector3(-4.2f,.08f,12.06f),new Vector3(-5.92f,1.05f,14.66f));
                Frame("counter");
                int before=game.AlphaBag.Value;
                Open(46,new Vector3(-5.92f,.08f,13.28f),"drawer",closer:new Vector3(-5.92f,.08f,13.60f));
                Assert.AreEqual(before+100,game.AlphaBag.Value);
                var pier=System.Array.Find(game.LiveJob.exits,e=>e.name=="Cedar pier");
                Look(new Vector3(-31.27f,.0665f,24.688f),pier.at+Vector3.up*.51f);
                Frame("pier");

                Lift("Claims clerk",ItemDefinition.StaffCard,"clerk");
                Open(29,new Vector3(39.897f,.76f,5.3f),"hatch",ItemDefinition.StaffCard);
                Look(new Vector3(43.35f,.05f,2.296f),new Vector3(38.55f,2.05f,6.31f));
                Frame("sunfish");
                Open(50,new Vector3(34.95f,1.495f,8),"pearls",prize:"Pearls",
                    closer:new Vector3(34.55f,1.495f,8));

                Lift("Café server",ItemDefinition.StaffKey,"server");
                Open(13,new Vector3(69,.08f,4.2f),"archive",ItemDefinition.StaffCard);
                Look(new Vector3(68.2f,.08f,3.55f),new Vector3(69,1.25f,5.95f));
                Frame("archive-entry");
                Open(94,new Vector3(69.25f,.143f,8.478f),"bullion",ItemDefinition.StaffKey,
                    "GoldBar",new Vector3(70.255f,.143f,8.478f));
            }
            finally
            {
                if (game && game.Visiting!=null) game.LeaveAlphaLevel();
                Random.state=previous;
            }
        }
    }
}
#endif
