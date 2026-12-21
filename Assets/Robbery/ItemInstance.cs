using System;
using System.Collections.Generic;

namespace RobAndRepeat
{
    public static class ItemDefinition
    {
        public const string Lockpick = "lockpick", ZipTie = "zip_tie", Change = "cash_50";
        public const string Cash = "cash_100", Duffle = "duffle_small";
        public const string Knife = "kitchen_knife", Pistol = "r19";
    }

    [Serializable]
    public sealed class ItemInstance
    {
        public string uuid, definitionId;
        // Full stacks precede $50 change in a duffle. Legacy saves contain only full stacks.
        public int changeCount;
        public List<string> extraIds = new();
        public const int StackLimit = 10;
        public int MaxQuantity => IsTool ? StackLimit : 1;
        public int Quantity => 1+(extraIds?.Count ?? 0);
        public bool IsLockpick => definitionId==ItemDefinition.Lockpick;
        public bool IsTool => IsZipTie || IsLockpick;
        public string ToolName => IsLockpick ? "Lockpick" : "Zip tie";
        public string ToolLabel => Quantity==1 ? ToolName : ToolName+"s × "+Quantity;
        internal bool CanMerge(ItemInstance other) => definitionId==other.definitionId && Quantity<MaxQuantity;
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
        public List<string> cashIds = new();
        public bool IsDuffle => definitionId == ItemDefinition.Duffle;
        public bool IsZipTie => definitionId == ItemDefinition.ZipTie;
        public bool IsChange => definitionId == ItemDefinition.Change;
        public bool IsCash => definitionId == ItemDefinition.Cash || IsChange;
        public int Cash => IsDuffle ? cashIds.Count * Backpack.StackValue - changeCount * 50 :
            IsChange ? 50 : definitionId == ItemDefinition.Cash ? Backpack.StackValue : 0;
        public int Withdrawal => changeCount>0 ? 50 : Backpack.StackValue;

        internal void Spend(int amount)
        {
            while (amount>0)
            {
                int last=cashIds.Count-1;
                if (changeCount>0) { changeCount--; cashIds.RemoveAt(last); amount-=50; }
                else if (amount==50) { changeCount++; amount=0; }
                else { cashIds.RemoveAt(last); amount-=Backpack.StackValue; }
            }
        }
        internal int Free => Backpack.DuffleCapacity - Cash;

        internal static ItemInstance Create(string definition, string id = null) =>
            new() { uuid = id ?? Guid.NewGuid().ToString("D"), definitionId = definition };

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
            if (!Unique(uuid,seen) || cashIds == null) return false;
            if (Quantity>MaxQuantity) return false;
            if (extraIds!=null) foreach (string id in extraIds) if (!Unique(id,seen)) return false;
            if (changeCount<0 || changeCount>cashIds.Count || (!IsDuffle && changeCount!=0)) return false;
            if (required != null) return definitionId == required && cashIds.Count == 0;
            if (!IsDuffle) return (IsCash || IsTool) && cashIds.Count == 0;
            if (cashIds.Count > 20 || Cash > Backpack.DuffleCapacity) return false;
            foreach (string id in cashIds) if (!Unique(id,seen)) return false;
            return true;
        }
    }
}
