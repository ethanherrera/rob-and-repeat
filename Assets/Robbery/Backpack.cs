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
        public int Used => 2 * (Count + duffles.Count);
        public int Count => slots.Count;
        public static Backpack Stash() => new() { large = true };
        public const int DuffleCapacity = 1000;
        public event System.Action DuffleFilled;

        void Deposit(Duffle target)
        {
            target.cash += StackValue;
            if (target.Free == 0) DuffleFilled?.Invoke();
        }

        [System.Serializable]
        sealed class Duffle
        {
            public int slot, cash;
            public int Capacity => DuffleCapacity;
            public int Free => Capacity - cash;
        }

        [SerializeField] List<Duffle> duffles = new();
        public int Value
        {
            get
            {
                int total = (Count - duffles.Count) * StackValue;
                foreach (var bag in duffles) total += bag.cash;
                return total;
            }
        }

        Duffle At(int index)
        {
            foreach (var bag in duffles)
                if (bag.slot == index) return bag;
            return null;
        }

        public bool IsDuffle(int index) => At(index) != null;
        public int StoredAt(int index) => At(index)?.cash ?? 0;
        public bool HasDuffle => duffles.Count > 0;
        public bool CanPack => PreferredDuffle() != null || FindSpace(out _);

        Duffle PreferredDuffle()
        {
            Duffle best = null;
            foreach (var bag in duffles)
                if (bag.Free >= StackValue && (best == null || bag.Capacity > best.Capacity ||
                    (bag.Capacity == best.Capacity && bag.cash > best.cash)))
                    best = bag;
            return best;
        }

        public bool MoveToDuffle(int source, int? destination = null)
        {
            if (source < 0 || source >= Count || IsDuffle(source)) return false;
            var target = destination.HasValue ? At(destination.Value) : PreferredDuffle();
            if (target == null || target.Free < StackValue) return false;
            Discard(source);
            Deposit(target);
            return true;
        }

        public bool AddDuffle(int cash)
        {
            if (cash < 0 || cash > DuffleCapacity || cash % StackValue != 0)
                return false;
            for (int y = 0; y <= Height - 2; y++)
                for (int x = 0; x <= Width - 2; x++)
                {
                    var area = new RectInt(x,y,2,2);
                    if (!Fits(area)) continue;
                    duffles.Add(new Duffle { slot = Count, cash = cash });
                    slots.Add(area);
                    return true;
                }
            return false;
        }

        public bool Withdraw(int index)
        {
            var bag = At(index);
            if (bag == null || bag.cash < StackValue || !PackLoose()) return false;
            bag.cash -= StackValue;
            return true;
        }

        public RectInt this[int index] => slots[index];

        public bool Fits(RectInt area, int ignore = -1)
        {
            if (area.x < 0 || area.y < 0 || area.width <= 0 || area.height <= 0 || area.xMax > Width || area.yMax > Height)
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

        public bool Pack()
        {
            var bag = PreferredDuffle();
            if (bag == null) return PackLoose();
            Deposit(bag);
            return true;
        }

        bool PackLoose()
        {
            if (large)
            {
                if (!FindSpace(out var area)) return false;
                slots.Add(area);
                return true;
            }
            // Plan around existing stacks so this pickup won't strand free cells.
            // Keep just the first placement, even when several stacks would fit.
            int before = Count;
            for (int count = Columns * Rows / 2 - before - duffles.Count; count > 0; count--)
            {
                if (!TryPack(count, 0)) continue;
                slots.RemoveRange(before + 1, count - 1);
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
            var area = slots[index];
            area.position = cell;
            if (rotate) area.size = new Vector2Int(area.height, area.width);
            if (!target.Fits(area)) return false;

            var duffle = At(index);
            if (duffle != null)
                target.duffles.Add(new Duffle { slot = target.Count, cash = duffle.cash });
            target.slots.Add(area);
            Discard(index);
            return true;
        }

        public bool QuickTransfer(int index, Backpack target)
        {
            if (target == null || target == this || index < 0 || index >= Count) return false;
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

        internal bool Valid(bool stash)
        {
            if (large != stash || slots == null || duffles == null || Count > Width * Height / 2) return false;
            var seen = new HashSet<int>();
            foreach (var d in duffles)
                if (d == null || d.slot < 0 || d.slot >= Count || !seen.Add(d.slot) ||
                    d.cash < 0 || d.cash > DuffleCapacity || d.cash % StackValue != 0) return false;
            for (int i = 0; i < Count; i++)
            {
                var r = slots[i];
                if (!Fits(r, i) || (IsDuffle(i) ? r.width != 2 || r.height != 2 :
                    !((r.width == 2 && r.height == 1) || (r.width == 1 && r.height == 2)))) return false;
            }
            return true;
        }

        public void Discard(int index)
        {
            slots.RemoveAt(index);
            for (int i = duffles.Count - 1; i >= 0; i--)
            {
                if (duffles[i].slot == index) duffles.RemoveAt(i);
                else if (duffles[i].slot > index) duffles[i].slot--;
            }
        }
    }
}
