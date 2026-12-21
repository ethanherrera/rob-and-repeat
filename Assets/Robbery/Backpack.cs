using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    [System.Serializable]
    public sealed class Backpack
    {
        public const int Columns = 4, Rows = 3, StackValue = 100;
        [SerializeField] List<RectInt> slots = new();
        [SerializeField] bool large;
        public int Width => large ? 8 : Columns;
        public int Height => large ? 6 : Rows;
        public int Used
        {
            get
            {
                int cells=0;
                foreach (var slot in slots) cells+=slot.width*slot.height;
                return cells;
            }
        }
        public int Count => slots.Count;
        public static Backpack Stash() => new() { large = true };
        public const int DuffleCapacity = 1000;
        public event System.Action DuffleFilled;

        [SerializeField] List<ItemInstance> items = new();
        public ItemInstance ItemAt(int index) => items[index];
        public bool IsCash(int i) => i>=0 && i<Count && items[i].IsCash;
        public bool IsZipTie(int i) => i>=0 && i<Count && items[i].IsZipTie;
        public int ZipTieIndex => SmallestStack(ItemDefinition.ZipTie);
        public bool IsTool(int i) => i>=0 && i<Count && items[i].IsTool;
        public int PickCount
        {
            get
            {
                int total=0;
                foreach (var item in items) if (item.IsLockpick) total+=item.Quantity;
                return total;
            }
        }

        internal int SmallestStack(string definition)
        {
            int best=-1;
            for (int i=0;i<Count;i++)
                if (items[i].definitionId==definition && (best<0 || items[i].Quantity<items[best].Quantity)) best=i;
            return best;
        }
        public bool UseZipTie() => UseTool(ZipTieIndex);
        public bool UsePick() => UseTool(SmallestStack(ItemDefinition.Lockpick));
        bool UseTool(int i)
        {
            if (i<0) return false;
            if (items[i].Quantity==1) Discard(i);
            else items[i].extraIds.RemoveAt(items[i].Quantity-2);
            return true;
        }

        int MergeTarget(ItemInstance item,Vector2Int cell)
        {
            if (item.MaxQuantity==1) return -1;
            for (int i=0;i<Count;i++)
                if (items[i]!=item && slots[i].Contains(cell) && items[i].CanMerge(item)) return i;
            return -1;
        }

        internal bool CanMergeAt(ItemInstance item,Vector2Int cell) => MergeTarget(item,cell)>=0;

        bool MergeInto(Backpack target,int index,Vector2Int cell)
        {
            int dest=target.MergeTarget(items[index],cell);
            if (dest<0) return false;
            if (target.items[dest].Merge(items[index])) Discard(index);
            return true;
        }

        // Pickups and quick transfers are atomic. Check overflow space before moving any IDs.
        bool ReceiveStack(ItemInstance item)
        {
            int room=0;
            foreach (var stack in items)
                if (stack.CanMerge(item)) room+=stack.MaxQuantity-stack.Quantity;
            if (room<item.Quantity && Used==Width*Height) return false;
            foreach (var stack in items)
                if (stack.CanMerge(item) && stack.Merge(item)) return true;
            return PlaceSquare(item);
        }

        internal void GiveChange(int index,Vector2Int cell)
        {
            items[index].definitionId=ItemDefinition.Change;
            slots[index]=new RectInt(cell,Vector2Int.one);
        }
        public int Value
        {
            get
            {
                int total = 0;
                foreach (var item in items) total += item.Cash;
                return total;
            }
        }

        void Deposit(ItemInstance target, ItemInstance stack)
        {
            if (stack.IsChange) { target.cashIds.Add(stack.uuid); target.changeCount++; }
            else target.cashIds.Insert(target.cashIds.Count-target.changeCount,stack.uuid);
            if (target.Free == 0) DuffleFilled?.Invoke();
        }

        ItemInstance At(int index) => index >= 0 && index < items.Count && items[index].IsDuffle ? items[index] : null;
        public bool IsDuffle(int index) => At(index) != null;
        public int StoredAt(int index) => At(index)?.Cash ?? 0;
        public bool CanDeposit(int source,int target) =>
            IsCash(source) && IsDuffle(target) && items[target].Free>=items[source].Cash;

        public bool HasDuffle => items.Exists(item => item.IsDuffle);
        public bool CanPack => PreferredDuffle() != null || FindSpace(out _);

        ItemInstance PreferredDuffle(int amount=StackValue, bool mostRoom=false)
        {
            ItemInstance best = null;
            foreach (var bag in items)
                if (bag.IsDuffle && bag.Free >= amount && (best == null || (mostRoom ? bag.Free > best.Free : bag.Cash > best.Cash)))
                    best = bag;
            return best;
        }

        public bool MoveToDuffle(int source, int? destination = null)
        {
            if (!IsCash(source)) return false;
            var stack=items[source];
            var target = destination.HasValue ? At(destination.Value) : PreferredDuffle(stack.Cash,mostRoom:true);
            if (target == null || target.Free < stack.Cash) return false;
            Discard(source);
            Deposit(target,stack);
            return true;
        }

        public bool AddDuffle(int cash)
        {
            if (cash < 0 || cash > DuffleCapacity || cash % StackValue != 0)
                return false;
            return Receive(ItemInstance.Duffle(cash));
        }

        internal bool Receive(ItemInstance item)
        {
            if (item.MaxQuantity>1) return ReceiveStack(item);
            if (item.IsCash)
            {
                var bag = PreferredDuffle(item.Cash);
                if (bag == null) return PackLoose(item);
                Deposit(bag,item);
                return true;
            }
            return PlaceSquare(item);
        }

        bool PlaceSquare(ItemInstance item)
        {
            int size=item.IsDuffle ? 2 : 1;
            for (int y = 0; y <= Height - size; y++)
                for (int x = 0; x <= Width - size; x++)
                {
                    var area = new RectInt(x,y,size,size);
                    if (!Fits(area)) continue;
                    items.Add(item);
                    slots.Add(area);
                    return true;
                }
            return false;
        }

        public bool Withdraw(int index)
        {
            var bag = At(index);
            if (bag == null || bag.cashIds.Count == 0) return false;
            int last = bag.cashIds.Count-1;
            bool change=bag.changeCount>0;
            if (!PackLoose(ItemInstance.Create(change ? ItemDefinition.Change : ItemDefinition.Cash,bag.cashIds[last]))) return false;
            if (change) bag.changeCount--;
            bag.cashIds.RemoveAt(last);
            return true;
        }

        public RectInt this[int index] => slots[index];

        public bool Fits(RectInt area, int ignore = -1)
        {
            if (area.x < 0 || area.y < 0 || area.width <= 0 || area.height <= 0 || area.x > Width - area.width || area.y > Height - area.height)
                return false;
            for (int i = 0; i < Count; i++)
                if (i != ignore && slots[i].Overlaps(area)) return false;
            return true;
        }

        public bool FindSpace(out RectInt area)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    for (int w = 2; w >= 1; w--)
                    {
                        area = new RectInt(x, y, w, 3 - w);
                        if (Fits(area)) return true;
                    }
            area = default;
            return false;
        }

        public bool Pack() => Receive(ItemInstance.Create(ItemDefinition.Cash));

        bool PackLoose(ItemInstance item)
        {
            if (item.IsChange) return PlaceSquare(item);
            if (large)
            {
                if (!FindSpace(out var area)) return false;
                slots.Add(area);
                items.Add(item);
                return true;
            }
            // Plan around existing stacks so this pickup won't strand free cells.
            // Keep just the first placement, even when several stacks would fit.
            int before = Count;
            for (int count = (Columns * Rows - Used) / 2; count > 0; count--)
            {
                if (!TryPack(count, 0)) continue;
                slots.RemoveRange(before + 1, count - 1);
                items.Add(item);
                return true;
            }
            return false;
        }

        bool TryPack(int remaining, int start)
        {
            if (remaining == 0) return true;
            for (int cell = start; cell < Columns * Rows; cell++)
                for (int w = 2; w >= 1; w--)
                {
                    var area = new RectInt(cell % Columns, cell / Columns, w, 3 - w);
                    if (!Fits(area)) continue;
                    slots.Add(area);
                    if (TryPack(remaining - 1, cell + 1)) return true;
                    slots.RemoveAt(Count - 1);
                }
            return false;
        }

        public bool Move(int index, Vector2Int cell, bool rotate)
        {
            if (MergeInto(this,index,cell)) return true;
            var area = slots[index];
            area.position = cell;
            if (rotate) area.size = new Vector2Int(area.height, area.width);
            if (!Fits(area, index)) return false;
            slots[index] = area;
            return true;
        }

        public bool Transfer(int index, Backpack target, Vector2Int cell, bool rotate)
        {
            if (index < 0 || index >= Count || target == null) return false;
            if (target == this) return Move(index, cell, rotate);
            if (MergeInto(target,index,cell)) return true;
            var area = slots[index];
            area.position = cell;
            if (rotate) area.size = new Vector2Int(area.height, area.width);
            if (!target.Fits(area)) return false;

            target.items.Add(items[index]);
            target.slots.Add(area);
            Discard(index);
            return true;
        }

        public bool QuickTransfer(int index, Backpack target)
        {
            if (target == null || target == this || index < 0 || index >= Count) return false;
            if (items[index].MaxQuantity>1)
            {
                if (!target.Receive(items[index])) return false;
                Discard(index);
                return true;
            }
            for (int turn = 0; turn < (IsDuffle(index) ? 1 : 2); turn++)
                for (int y = 0; y < target.Height; y++)
                    for (int x = 0; x < target.Width; x++)
                        if (Transfer(index, target, new Vector2Int(x,y), turn == 1)) return true;
            return false;
        }

        public int StashAll(Backpack target)
        {
            int before = Count;
            // Give the larger footprints first choice. Failed transfers stay in place.
            for (int pass = 0; pass < 2; pass++)
                for (int i = Count - 1; i >= 0; i--)
                    if (IsDuffle(i) == (pass == 0)) QuickTransfer(i, target);
            return before - Count;
        }

        internal void Import(RectInt rect, ItemInstance item)
        {
            slots.Add(rect);
            items.Add(item);
        }

        internal bool Valid(bool stash, HashSet<System.Guid> seen)
        {
            if (large != stash || slots == null || items == null || items.Count != Count || Count > Width * Height) return false;
            for (int i = 0; i < Count; i++)
            {
                if (items[i] == null || !items[i].Valid(seen)) return false;
                var r = slots[i];
                if (!Fits(r, i) || (IsDuffle(i) ? r.width != 2 || r.height != 2 :
                    items[i].IsTool || items[i].IsChange ? r.width!=1 || r.height!=1 :
                    !((r.width == 2 && r.height == 1) || (r.width == 1 && r.height == 2)))) return false;
            }
            return true;
        }

        public void Discard(int index)
        {
            slots.RemoveAt(index);
            items.RemoveAt(index);
        }
    }
}
