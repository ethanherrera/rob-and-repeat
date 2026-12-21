using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class CopTacticsTests
    {
        readonly Vector3 inside=new(1,0,2);
        readonly Vector3 door=new CornerShopLayout().GuardPost;

        [Test]
        public void DoorApproachesAndSearchRespectTheLock()
        {
            var shop=new CornerShopLayout();
            var office=new Vector3(4,0,6);
            Assert.IsTrue(shop.InOffice(shop.DoorApproach(office)));
            Assert.IsFalse(shop.InOffice(shop.DoorApproach(inside)));
            Assert.IsTrue(shop.InOffice(shop.SearchPoint(inside,1,1,true)));
            Assert.IsFalse(shop.InOffice(shop.SearchPoint(inside,1,1,false)));
            Assert.AreEqual(inside,shop.SearchPoint(inside,0,1,true));
        }

        [Test]
        public void ClosestCopCoversDoorAndKeepsPostAsDistancesChange()
        {
            var team=new CopTactics(new CornerShopLayout());
            team.Assign(true,true,inside,inside,door);
            Assert.AreEqual(1,team.Guard);
            team.Assign(true,true,new Vector3(0,0,-2.5f),door,inside);
            Assert.AreEqual(1,team.Guard);
            team.Assign(true,true,new Vector3(0,0,-3.7f),door,inside);
            Assert.AreEqual(-1,team.Guard);
        }

        [Test]
        public void NeverLeaveTheOnlyCopGuardingOrGuardAnEmptyShop()
        {
            var team=new CopTactics(new CornerShopLayout());
            team.Assign(true,true,inside,door,inside);
            Assert.AreEqual(0,team.Guard);
            team.Assign(false,true,inside,door,inside);
            Assert.AreEqual(-1,team.Guard);
            team.Assign(true,true,new Vector3(-7,0,1),door,inside);
            Assert.AreEqual(-1,team.Guard);
            team.Assign(true,false,inside,door,inside);
            Assert.AreEqual(-1,team.Guard);
        }
    }
}
