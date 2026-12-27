using System;
using System.Collections.Generic;

namespace RobAndRepeat
{
    public static class ItemDefinition
    {
        public const string Cutters="reserve_cutters";
        public const string Lockpick = "lockpick", ZipTie = "zip_tie", Change = "cash_50";
        public const string Cash = "cash_100", Duffle = "duffle_small";
        public const string Ibuprofen="ibuprofen", Adrenaline="adrenaline";
        internal static bool IsTool(string id) => Merchandise.Find(id)!=null || id is Cutters or Lockpick or ZipTie or Ibuprofen or Adrenaline;
        public const string Magazine = "pistol_magazine", Bullet = "pistol_bullet";
        public const string StaffKey="staff_key", StaffCard="staff_keycard";
        public const string Knife = "kitchen_knife", Pistol = "r19";
    }

    public enum InventoryPrimary { None, DepositCash, LoadMagazine, Separate, CombineStacks }

    // Computed from current contents, never serialized as part of a save.
    public interface IInventoryItemControls
    {
        InventoryPrimary Primary { get; }
        string PrimaryLabel { get; }
        bool IsStackable { get; }
        bool ShowCombineShortcut { get; }
        bool CanSeparate { get; }
        string SeparateLabel { get; }
        bool CanRotate { get; }
    }

    [Serializable]
    public sealed class ItemInstance : IInventoryItemControls
    {
        public string uuid, definitionId;
        // Legacy compact duffles stored $100 stacks followed by $50 change.
        public int changeCount;
        public List<string> extraIds = new();
        public const int StackLimit = 10;
        public const int MagazineSize = 15;
        internal bool IsWeapon => definitionId is ItemDefinition.Knife or ItemDefinition.Pistol;
        internal WeaponLoadout.Item WeaponInfo => WeaponLoadout.Describe(definitionId);
        internal bool MissionItem => definitionId is "red_ledger" or "royale_crown";
        internal bool UnlocksLocation => definitionId is ItemDefinition.StaffKey or ItemDefinition.StaffCard;
        internal bool IsAccess => MissionItem || UnlocksLocation;
        internal string AccessModel => MissionItem ? definitionId : definitionId==ItemDefinition.StaffKey ? "StaffKey" : "StaffKeycard";
#if UNITY_EDITOR || RR_ALPHA_LEVELS
        [NonSerialized] internal bool AlphaRestricted;
        [NonSerialized] internal string AlphaLabel;
#endif
        internal string AccessName =>
#if UNITY_EDITOR || RR_ALPHA_LEVELS
            AlphaLabel ??
#endif
            DefaultAccessName;
        string DefaultAccessName => MissionItem ? (definitionId=="red_ledger"?"Red ledger":"Royale crown") : definitionId==ItemDefinition.StaffKey ? "Staff key" : "Staff keycard";
        public bool IsMagazine => definitionId == ItemDefinition.Magazine;
        public bool IsBullet => definitionId == ItemDefinition.Bullet;
        public bool IsAmmo => IsMagazine || IsBullet;
        public int Rounds => IsMagazine ? extraIds?.Count ?? 0 : IsBullet ? Quantity : 0;
        public bool IsJewelry => Jewelry.Price(definitionId)>0;
        public int amount;
        [Serializable] public struct Entry { public string kind; public int value; }
        public List<Entry> contents=new();
        internal BagSpec Bag => BagCatalog.Get(definitionId);
        internal bool IsBag => Bag!=null;
        internal bool IsJewelBag => Bag?.jewelry==true;
        internal int Capacity => Bag?.capacity ?? 0;
        internal int Worth => Cash+JewelryValue;
        public int JewelryValue => IsJewelBag ? Stored : IsJewelry ? (amount>0 ? amount : Jewelry.Historical(definitionId))*Quantity : 0;
        internal Merchandise Goods => Merchandise.Find(definitionId);
        public int MaxQuantity => Goods!=null ? Goods.limit : IsCutters ? 1 : IsJewelry && amount==0 && Quantity>1 ? 20 : IsTool || IsBullet ? StackLimit : 1;
        public const int CashLimit=200;
        public bool IsStackable => IsCash || MaxQuantity>1;
        public bool ShowCombineShortcut => IsStackable && Primary!=InventoryPrimary.CombineStacks;
        public InventoryPrimary Primary => IsBullet ? InventoryPrimary.LoadMagazine :
            !IsCash && IsStackable ? InventoryPrimary.CombineStacks :
            IsCash || IsJewelry ? InventoryPrimary.DepositCash : CanSeparate ? InventoryPrimary.Separate : InventoryPrimary.None;
        public string PrimaryLabel => Primary switch
        {
            InventoryPrimary.CombineStacks => "Combine stacks",
            InventoryPrimary.LoadMagazine => "Move to magazine",
            InventoryPrimary.DepositCash => IsJewelry ? "Move to jewelry bag" : "Move to duffle",
            InventoryPrimary.Separate => SeparateLabel,
            _ => null
        };
        public bool CanRotate => IsCash && !IsChange || IsBag && Bag.width!=Bag.height;
        internal bool CanWithdrawAll => (IsBag || IsMagazine) && CanSeparate;
        public bool CanSeparate => IsCash ? Cash>1 : IsMagazine ? Rounds>0 : IsBag ? Worth>0 : Quantity>1;
        public string UnitName => Goods!=null ? Goods.name : IsCutters ? "Reserve cutters" : IsMedicine ? (IsShot ? "shot" : "pill") : IsJewelry ? Jewelry.Name(definitionId) : IsBullet ? "bullet" : IsLockpick ? "lockpick" : "zip tie";
        public string SeparateLabel => IsCash ? "Split $"+(Cash/2) : IsMagazine ? "Withdraw 1 bullet" : IsJewelBag ? "Take out a piece" : IsBag ? "Withdraw $"+Withdrawal : Goods!=null ? "Separate 1" : "Separate 1 "+UnitName;
        public string AmmoLabel => IsMagazine ? $"Pistol magazine ({Rounds}/15)" : $"Pistol bullets × {Quantity}";

        internal static ItemInstance BulletStack()
        {
            var stack=Create(ItemDefinition.Bullet);
            for (int i=1;i<StackLimit;i++) stack.extraIds.Add(Guid.NewGuid().ToString("D"));
            return stack;
        }

        internal static ItemInstance LoadedMagazine()
        {
            var mag=Create(ItemDefinition.Magazine);
            for (int i=0;i<MagazineSize;i++) mag.extraIds.Add(Guid.NewGuid().ToString("D"));
            return mag;
        }

        internal string PopId()
        {
            if (extraIds.Count==0) return uuid;
            string id=extraIds[^1];
            extraIds.RemoveAt(extraIds.Count-1);
            return id;
        }
        public int Quantity => IsMagazine ? 1 : 1+(extraIds?.Count ?? 0);
        internal bool IsCutters => definitionId==ItemDefinition.Cutters;
        public bool IsLockpick => definitionId==ItemDefinition.Lockpick;
        public bool IsTool => ItemDefinition.IsTool(definitionId);
        internal bool IsShot => definitionId==ItemDefinition.Adrenaline;
        internal bool IsMedicine => IsShot || definitionId==ItemDefinition.Ibuprofen;
        internal string MedicineModel => IsShot ? "Adrenaline" : "Ibuprofen";
        public string ToolName => Goods!=null ? Goods.name : IsCutters ? "Reserve cutters" : IsMedicine ? (IsShot ? "Adrenaline shot" : "Ibuprofen") : IsLockpick ? "Lockpick" : "Zip tie";
        public string ToolLabel => Goods!=null ? ToolName+" × "+Quantity : Quantity==1 ? ToolName : ToolName+(IsMedicine && !IsShot ? " × " : "s × ")+Quantity;
        internal bool CanMerge(ItemInstance other) => IsCash ? other.IsCash && Cash<CashLimit : definitionId==other.definitionId && amount==other.amount && Quantity<MaxQuantity;
        // Returns true when the entire source stack moved. Otherwise its remainder stays in place.
        internal bool Merge(ItemInstance other)
        {
            extraIds ??= new();
            while (Quantity<MaxQuantity && other.Quantity>1)
            {
                extraIds.Add(other.extraIds[^1]);
                other.extraIds.RemoveAt(other.extraIds.Count-1);
            }
            if (Quantity==MaxQuantity) return false;
            extraIds.Add(other.uuid);
            return true;
        }
        // Retain the original serialized key for all contained pickup IDs.
        public List<string> cashIds = new();
        public bool IsDuffle => Bag?.jewelry==false;
        public bool IsZipTie => definitionId == ItemDefinition.ZipTie;
        public bool IsChange => definitionId == ItemDefinition.Change;
        public bool IsCash => definitionId == ItemDefinition.Cash || IsChange;
        public int Cash => IsDuffle ? Stored : IsCash ? amount>0 ? amount : IsChange ? 50 : Backpack.StackValue : 0;
        int Stored
        {
            get
            {
                if (contents==null || contents.Count==0) return cashIds.Count*100-changeCount*50;
                int total=0;
                foreach (var entry in contents) total+=entry.value;
                return total;
            }
        }
        public int Withdrawal => cashIds.Count==0 ? 0 : IsDuffle ?
            Math.Min(CashLimit,EntryAt(cashIds.Count-1).value) : EntryAt(cashIds.Count-1).value;
        internal int Occupied => IsJewelBag ? cashIds.Count : Worth;
        internal int Free => Capacity-Occupied;
        internal Entry EntryAt(int i)
        {
            if (contents!=null && contents.Count>0) return contents[i];
            bool change=i>=cashIds.Count-changeCount;
            return new Entry { kind=change ? ItemDefinition.Change : ItemDefinition.Cash, value=change ? 50 : 100 };
        }
        void ExpandLegacy()
        {
            contents??=new();
            if (contents.Count!=0) return;
            for (int i=0;i<cashIds.Count;i++)
            {
                bool change=i>=cashIds.Count-changeCount;
                contents.Add(new Entry { kind=change ? ItemDefinition.Change : ItemDefinition.Cash, value=change ? 50 : 100 });
            }
            changeCount=0;
        }
        internal void StorePiece(ItemInstance piece)
        {
            ExpandLegacy();
            cashIds.Add(piece.uuid);
            contents.Add(new Entry { kind=piece.definitionId,value=piece.Worth-piece.Stored });
            if (piece.cashIds.Count>0)
            {
                cashIds.AddRange(piece.cashIds);
                contents.AddRange(piece.contents);
            }
        }
        // A loose bundle stores its total in amount. Its root ID owns the
        // difference after all the attached pickup IDs have been counted.
        internal void AppendCash(ItemInstance piece)
        {
            int total=Cash+piece.Cash;
            StorePiece(piece);
            amount=total;
        }

        internal ItemInstance TakeCash(int dollars)
        {
            if (!IsCash || dollars<=0 || dollars>=Cash) throw new ArgumentOutOfRangeException();
            ItemInstance result=null;
            while (dollars>0)
            {
                int last=cashIds.Count-1;
                int value=last<0 ? Cash : contents[last].value;
                int take=Math.Min(dollars,value);
                string id=null;
                string origin=last<0?uuid:cashIds[last];
                if (last>=0 && take==value) { id=cashIds[last]; RemoveLast(); }
                else if (last>=0) contents[last]=new Entry { kind=contents[last].kind,value=value-take };
                var part=Loot(ItemDefinition.Cash,take,id);
                if(id==null) RaidFacts.Active?.Split(origin,part.uuid);
                if (result==null) result=part;
                else result.AppendCash(part);
                amount=Cash-take;
                dollars-=take;
            }
            return result;
        }

        internal void RemoveLast() => RemoveEntry(cashIds.Count-1);
        internal void RemoveEntry(int index)
        {
            ExpandLegacy();
            contents.RemoveAt(index);
            cashIds.RemoveAt(index);
        }
        internal void Spend(int payment)
        {
            if (!IsDuffle || payment<0 || payment>Cash) throw new InvalidOperationException();
            ExpandLegacy();
            while (payment>0)
            {
                var last=contents[^1];
                if (payment>=last.value) { payment-=last.value; RemoveLast(); }
                else
                {
                    contents[^1]=new Entry { kind=ItemDefinition.Change,value=last.value-payment };
                    return;
                }
            }
        }

        internal static ItemInstance Loot(string definition,int value,string id=null)
        {
            if (value<=0) throw new ArgumentOutOfRangeException(nameof(value));
            var item=Create(definition,id);
            item.amount=value;
            return item;
        }

        internal static ItemInstance Create(string definition, string id = null) =>
            new() { uuid = id ?? Guid.NewGuid().ToString("D"), definitionId = definition, amount=Jewelry.Price(definition) };

        internal static ItemInstance Duffle(int amount)
        {
            var item = Create(ItemDefinition.Duffle);
            for (int i=0; i<amount; i+=Backpack.StackValue) item.cashIds.Add(Guid.NewGuid().ToString("D"));
            return item;
        }

        internal static bool Unique(string id, HashSet<Guid> seen) =>
            Guid.TryParseExact(id,"D",out var key) && key != Guid.Empty && seen.Add(key);

        internal bool Valid(HashSet<Guid> seen, string required = null)
        {
            if (definitionId is "records" or "parcel" || !Unique(uuid,seen) || cashIds == null) return false;
            if (amount<0 || amount>1000000 || (amount!=0 && !IsCash && !IsJewelry)) return false;
            if (contents is {Count:>0})
            {
                if ((!IsBag && !IsCash) || contents.Count!=cashIds.Count || changeCount!=0) return false;
                int remaining=IsCash ? amount-1 : IsJewelBag ? 1000000 : Capacity;
                foreach (var entry in contents)
                {
                    if (entry.value<1 || entry.value>remaining) return false;
                    if (IsJewelBag ? Jewelry.Price(entry.kind)==0 : entry.kind is not (ItemDefinition.Cash or ItemDefinition.Change)) return false;
                    remaining-=entry.value;
                }
            }
            else if (cashIds.Count>0 && definitionId!=ItemDefinition.Duffle) return false;
            if (IsMagazine && (extraIds==null || Rounds>MagazineSize)) return false;
            if (Quantity>MaxQuantity) return false;
            if (extraIds!=null) foreach (string id in extraIds) if (!Unique(id,seen)) return false;
            if (changeCount<0 || changeCount>cashIds.Count || (!IsDuffle && changeCount!=0)) return false;
            if (required != null) return definitionId == required && cashIds.Count == 0;
            if (IsCash)
            {
                foreach (string id in cashIds) if (!Unique(id,seen)) return false;
                return Cash<=CashLimit;
            }
            if (!IsBag) return (IsTool || IsAmmo || IsJewelry || IsWeapon) && cashIds.Count == 0;
            if (cashIds.Count > Capacity || Occupied > Capacity) return false;
            foreach (string id in cashIds) if (!Unique(id,seen)) return false;
            return true;
        }
    }
}
