using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class RoomTests
    {
        [Test]
        public void VaultCashMatchesIndividuallyRemovableBundles()
        {
            var room=RoomDefinition.Load("RoyaleVault");
            var office=RoomDefinition.Load("RoyaleOffice");
            Assert.AreEqual(2*office.width*office.depth,room.width*room.depth,.001f);
            var model=Resources.Load<GameObject>(room.model).transform;
            Assert.NotNull(model.Find("VaultDoor"));
            Assert.NotNull(model.Find("Wheel"));
            var names=new System.Collections.Generic.HashSet<string>();
            Assert.IsNotEmpty(room.fixtures);
            foreach (var bundle in room.fixtures)
            {
                Assert.IsTrue(names.Add(bundle.stackId));
                var mesh=model.Find(bundle.stackId);
                Assert.NotNull(mesh,bundle.stackId);
                var center=mesh.GetComponent<Renderer>().bounds.center;
                Assert.Less(Vector3.Distance(center,new Vector3(bundle.x,bundle.y,bundle.z)),.005f,bundle.stackId);
            }
        }

        [TestCase("RoyaleVault")]
        [TestCase("RoyaleShowroom")]
        [TestCase("RoyaleHall")]
        [TestCase("RoyaleOffice")]
        [TestCase("RoyaleJanitor")]
        [TestCase("RoyaleRestroom")]
        [TestCase("CornerSales")]
        [TestCase("MarketSales")]
        [TestCase("BackHall")]
        [TestCase("Restroom")]
        [TestCase("Janitor")]
        [TestCase("BackOffice")]
        [TestCase("BackOfficeLarge")]
        [TestCase("Garage")]
        public void EachRoomHasItsOwnModelAndValidClearances(string id)
        {
            var room=RoomDefinition.Load(id);
            var asset=Resources.Load<GameObject>(room.model);
            Assert.IsNotNull(asset);
            foreach (var part in room.collisionParts) Assert.IsNotNull(asset.transform.Find(part.path),part.path);
            var parts=asset.GetComponentsInChildren<MeshRenderer>();
            Assert.IsNotEmpty(parts);
            var bounds=parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            Assert.AreEqual(Mathf.Max(room.width,room.canopyWidth),bounds.size.x,room.canopyWidth>0 ? .01f : .45f,id+" width");
            Assert.AreEqual(0,bounds.center.x,.2f,id+" centre");
            Assert.AreEqual(room.front+room.depth,bounds.max.z,.25f,id+" back edge");
            // Retail awnings project beyond the front door.
            Assert.AreEqual(room.front-room.canopyProjection,bounds.min.z,room.canopyProjection>0 ? .02f : .35f,id+" front edge");
            if (room.routes.Length==0) return;
            room.Point("camera");
            room.Point("register");
            foreach (var route in room.routes)
            {
                var prev=route.stops[^1];
                foreach (var stop in route.stops)
                {
                    var from=new Vector3(prev.x,0,prev.z);
                    var delta=new Vector3(stop.x,0,stop.z)-from;
                    foreach (var box in room.solids)
                    {
                        if (box.bottom>=2) continue;
                        var obstacle=new Bounds(new Vector3(box.x,0,box.z),new Vector3(box.width+.56f,2,box.depth+.56f));
                        Assert.IsFalse(obstacle.Contains(from) || obstacle.IntersectRay(new Ray(from,delta),out var t) &&
                            t<=delta.magnitude,box.label);
                    }
                    prev=stop;
                }
            }
        }

        [Test]
        public void RearRoomsFillTheHallWithoutOverlap()
        {
            var hall=RoomDefinition.Load("BackHall");
            float edge=-hall.width/2;
            foreach (var id in new[]{"Restroom","Janitor","BackOffice"})
            {
                var room=RoomDefinition.Load(id);
                var offset=hall.Connect(room.openings[0].role,room);
                Assert.AreEqual(edge,offset.x-room.width/2,.001f,id);
                edge=offset.x+room.width/2;
            }
            Assert.AreEqual(hall.width/2,edge,.001f);
        }

        [Test]
        public void MismatchedAndObstructedDoorsFail()
        {
            var hall=RoomDefinition.Load("BackHall");
            var room=RoomDefinition.Load("Janitor");
            room.openings[0].width=1.4f;
            Assert.Throws<System.InvalidOperationException>(()=>hall.Connect("janitor",room));
            Assert.Throws<System.InvalidOperationException>(()=>room.Validate());
        }
    }
}
