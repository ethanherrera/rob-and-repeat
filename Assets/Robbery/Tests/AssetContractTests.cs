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

        [TestCase("PatrolOfficer","A")]
        [TestCase("PatrolOfficer","B")]
        [TestCase("PatrolOfficerWoman","A")]
        [TestCase("PatrolOfficerWoman","B")]
        public void BothCopRigsCanBeAssembled(string resource,string variant)
        {
            var model=Model(resource);
            foreach (var name in new[]{"Uniform","StunGun","Head"+variant})
                Assert.IsTrue(Part(model,name).GetComponent<Renderer>(),name);
            foreach (var side in new[]{"L","R"})
                foreach (var name in new[]{"Thigh"+side,"Shin"+side,"Sleeve"+side,"Forearm"+side+variant})
                    Assert.IsTrue(Part(model,name).GetComponent<Renderer>(),name);
        }

        [TestCase("CashierActor")]
        [TestCase("CashierWoman")]
        [TestCase("CustomerWomanA")]
        [TestCase("CustomerWomanB")]
        [TestCase("CustomerWomanC")]
        [TestCase("RoyaleAssociateA")]
        [TestCase("RoyaleAssociateB")]
        [TestCase("RoyaleAssociateWomanA")]
        [TestCase("RoyaleAssociateWomanB")]
        public void WitnessRigSupportsSightAndCarrying(string resource)
        {
            var model=Model(resource);
            Assert.IsTrue(model.GetComponent<Animator>().runtimeAnimatorController);
            Assert.AreEqual(resource.StartsWith("Royale"),model.GetComponent<CashierReactions>().JewelryWorker);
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

        [TestCase("Adrenaline")]
        [TestCase("Ibuprofen")]
        public void MedicineHasPaintedPickupAndInventoryArt(string name)
        {
            var renderer=Model(name).GetComponentInChildren<MeshRenderer>();
            Assert.IsTrue(renderer);
            Assert.GreaterOrEqual(renderer.sharedMaterials.Length,2);
            foreach (var paint in renderer.sharedMaterials) StringAssert.StartsWith("Swatch_",paint.name);
            InventoryArtResolves(name);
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
