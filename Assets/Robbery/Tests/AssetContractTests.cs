using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public sealed class AssetContractTests
    {
        static GameObject Model(string name)
        {
            var model=Resources.Load<GameObject>(name);
            Assert.IsTrue(model,"Missing model "+name);
            return model;
        }

        static Transform Part(GameObject model,string path)
        {
            var part=model.transform.Find(path);
            Assert.IsTrue(part,model.name+" is missing "+path);
            return part;
        }

        [TestCase("A")]
        [TestCase("B")]
        public void BothCopRigsCanBeAssembled(string variant)
        {
            var model=Model("PatrolOfficer");
            foreach (var name in new[]{"Uniform","StunGun","Head"+variant})
                Assert.IsTrue(Part(model,name).GetComponent<Renderer>(),name);
            foreach (var side in new[]{"L","R"})
                foreach (var name in new[]{"Thigh"+side,"Shin"+side,"Sleeve"+side,"Forearm"+side+variant})
                    Assert.IsTrue(Part(model,name).GetComponent<Renderer>(),name);
        }

        [Test]
        public void WitnessRigSupportsSightAndCarrying()
        {
            var model=Model("CashierActor");
            Assert.IsTrue(model.GetComponent<CashierReactions>());
            Assert.IsTrue(Part(model,"Torso/Head").GetComponent<Renderer>());
            foreach (var side in new[]{"L","R"})
            {
                Part(model,"Torso/Head/Eye"+side);
                foreach (var arm in new[]{"Sleeve","Forearm","Hand"}) Part(model,"Torso/"+arm+side);
            }
            Part(model,"Torso/HandR/CarryPoint");
        }

        [Test]
        public void ShopSupportsInteractionsAndColliders()
        {
            var shop=Model("CornerShop");
            foreach (var name in new[]{"Clerk","Till","Drawer","ExitRing","ExitBadge"}) Part(shop,name);
            var office=Model("BackOffice");
            foreach (var name in new[]{"LeftWall","RightWall","BackWall","Desk","SwivelChair","FilingCabinet",
                "StockRack","Radiator","WallShelves","CCTVMonitor","WindowBlinds","SafeStand","StaffDoor"})
                Part(office,name);
            Part(Model("SecurityCamera"),"PanJoint");
            Part(Model("SafeSmall"),"Door");
        }

        [TestCase("HookPick")]
        [TestCase("Lockpicks")]
        [TestCase("ZipTie")]
        [TestCase("TieBundle")]
        [TestCase("Duffle")]
        [TestCase("Bill")]
        [TestCase("Stripes")]
        public void InventoryArtResolves(string name) =>
            Assert.IsTrue(Resources.Load<Texture2D>("JobUI/"+name),name);
    }
}
