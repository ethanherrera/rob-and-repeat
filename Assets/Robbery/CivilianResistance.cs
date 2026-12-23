using System;
namespace RobAndRepeat
{
    // One ticket per visit, including all buildings on the continuous map.
    internal static class ResistanceDirector
    {
        internal static int Choose(int ticket,bool market,bool royale)
        {
            var profile=ActorProfiles.Load().resistance;
            if (market && ticket<profile.marketTickets) return 1;
            if (royale && ticket>=profile.marketTickets && ticket<profile.marketTickets+profile.royaleTickets) return 2;
            return -1;
        }

        internal static WeaponType Weapon(int roll,bool premium)
        {
            var profile=ActorProfiles.Load().resistance;
            return roll<profile.fists ? WeaponType.Fists :
                roll<100-(premium?profile.royalePistol:profile.marketPistol) ? WeaponType.Knife : WeaponType.Pistol;
        }

        internal static void Cast(Store market,Store royale,Random rng)
        {
            int choice=Choose(rng.Next(100),market!=null,royale!=null);
            if (choice<0) return;
            var people=(choice==1 ? market : royale).Witnesses;
            people[rng.Next(people.Length)].AssignResistance(Weapon(rng.Next(100),choice==2));
        }
    }

    internal sealed partial class CivilianResistance
    {
        internal readonly ActorProfiles.Resistance Profile=ActorProfiles.Load().resistance;
        internal readonly WeaponType Weapon;
        readonly Backpack grid;
        readonly ItemInstance weapon;
        ItemInstance magazine;
        internal CivilianResistance(Backpack pockets,WeaponType type)
        {
            grid=pockets;
            Weapon=type;
            if (type==WeaponType.Fists) return;
            weapon=ItemInstance.Create(type==WeaponType.Pistol ? ItemDefinition.Pistol : ItemDefinition.Knife);
            if (!grid.Receive(weapon)) throw new InvalidOperationException("No pocket for weapon");
            if (type!=WeaponType.Pistol) return;
            magazine=ItemInstance.LoadedMagazine();
            // A partly used magazine creates a real reload window in a short encounter.
            while(magazine.Rounds>4) magazine.PopId();
            // The primary and spare remain searchable, even mid-reload.
            if (!grid.Receive(magazine)) throw new InvalidOperationException("No pocket for magazine");
            grid.Receive(ItemInstance.LoadedMagazine());
        }
        bool Owns(ItemInstance item)
        {
            for(int i=0;i<grid.Count;i++) if (grid.ItemAt(i)==item) return true;
            return false;
        }
        internal ItemInstance CarriedWeapon => weapon!=null && Owns(weapon) ? weapon : null;
        internal bool Armed => weapon==null || Owns(weapon);
        internal int Rounds => magazine!=null && Owns(magazine) ? magazine.Rounds : 0;
        internal bool Fire()
        {
            if (!Armed || Rounds==0) return false;
            magazine.PopId();
            return true;
        }
        internal ItemInstance Spare()
        {
            for(int i=0;i<grid.Count;i++)
            {
                var m=grid.ItemAt(i);
                if (m!=magazine && m.IsMagazine && m.Rounds>0) return m;
            }
            return null;
        }
        internal bool Reload()
        {
            if (!Armed || Weapon!=WeaponType.Pistol || Rounds>0 || Spare() is not {} spare) return false;
            magazine=spare;
            return true;
        }
    }

    public sealed partial class Store
    {
        internal sealed partial class Witness
        {
            internal CivilianResistance Resistance {get;private set;}
            internal void AssignResistance(WeaponType type)
            {
                if (Resistance==null) Resistance=new CivilianResistance(Inventory.Grid,type);
            }
        }
    }
}
