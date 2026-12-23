using NUnit.Framework;
using UnityEngine;
namespace RobAndRepeat.Tests
{
    public class ResistanceTests
    {
        [Test] public void NoiseCannotIdentifyAndSightLossCancelsAim()
        {
            var ai=new CivilianResistance(Backpack.Pockets(),WeaponType.Pistol);
            for(int i=0;i<100;i++) ai.Tick(.1f,true,false,true,false,4,1,true);
            Assert.False(ai.Active);
            for(int i=0;i<22;i++) ai.Tick(.1f,true,true,true,false,4,1,true);
            Assert.AreEqual(ResistancePhase.Aim,ai.Phase);
            for(int i=0;i<20;i++) ai.Tick(.1f,true,true,false,false,4,1,false);
            Assert.False(ai.Active);
            Assert.AreEqual(4,ai.Rounds);
        }

        [TestCase(WeaponType.Fists)]
        [TestCase(WeaponType.Knife)]
        public void SwingCommitsOnceAndInjuryCanEndFight(WeaponType type)
        {
            var ai=new CivilianResistance(Backpack.Pockets(),type);
            int hits=0,yields=0;
            for(int i=0;i<110;i++)
            {
                var action=ai.Tick(.05f,true,true,true,false,.9f,.3f,true);
                if(action==ResistanceAction.Contact){ hits++;ai.Hit(); }
                if(action==ResistanceAction.Surrender) yields++;
            }
            Assert.AreEqual(1,hits);
            Assert.AreEqual(1,yields);
            Assert.False(ai.Revealed);
        }

        [Test] public void OneTicketAcrossTheDistrictAndNoStarterOpposition()
        {
            int market=0,royale=0,guns=0;
            for(int i=0;i<100;i++)
            {
                Assert.AreEqual(-1,ResistanceDirector.Choose(i,false,false));
                int result=ResistanceDirector.Choose(i,true,true);
                if(result==1) market++;
                if(result==2) royale++;
                if(ResistanceDirector.Weapon(i,true)==WeaponType.Pistol) guns++;
            }
            Assert.AreEqual(3,market);
            Assert.AreEqual(10,royale);
            Assert.AreEqual(12,guns);
        }
        [Test] public void ReloadRequiresARealSpareEvenIfItDisappearsDuringReload()
        {
            var grid=Backpack.Pockets();
            var ai=new CivilianResistance(grid,WeaponType.Pistol);
            int shots=0,loads=0;
            for(int i=0;i<360;i++)
            {
                var action=ai.Tick(.05f,true,true,true,false,4,1,true);
                if(action==ResistanceAction.Fire) shots++;
                if(action==ResistanceAction.Reload)
                {
                    loads++;
                    Assert.True(grid.QuickTransfer(2,new Backpack()));
                }
            }
            Assert.AreEqual(4,shots);
            Assert.AreEqual(1,loads);
            Assert.AreEqual(0,ai.Rounds);
            Assert.False(ai.Active);
        }

        [Test] public void AStolenGunCannotFireAndLootKeepsIdentity()
        {
            var grid=Backpack.Pockets();
            var ai=new CivilianResistance(grid,WeaponType.Pistol);
            for(int i=0;i<4;i++) Assert.True(ai.Fire());
            Assert.False(ai.Fire());
            Assert.True(ai.Reload());
            Assert.True(ai.Fire());
            Assert.AreEqual(14,grid.ItemAt(2).Rounds);
            var data=GameSaveData.NewCareer();
            string id=grid.ItemAt(0).uuid;
            Assert.True(grid.QuickTransfer(0,data.inventory.stash));
            Assert.False(ai.Fire());
            var copy=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            Assert.True(SaveValidator.Valid(copy));
            var stash=copy.inventory.stash;
            var gun=stash.ItemAt(stash.Count-1);
            Assert.AreEqual(id,gun.uuid);
            Assert.True(gun.WeaponInfo.Icon);
        }
    }
}
