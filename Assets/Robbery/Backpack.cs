using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    [System.Serializable]
    public sealed class Backpack
    {
        public const int Columns = 4, Rows = 3, StackValue = 100;
        [SerializeField] List<RectInt> slots = new();
        public int Count => slots.Count;
        public const int DuffleCapacity = 1000;
        [SerializeField] int duffleIndex = -1, stored;
        public int Stored => stored;
        public int Value => stored + (Count - (duffleIndex >= 0 ? 1 : 0)) * StackValue;
        public bool IsDuffle(int index) => index >= 0 && index == duffleIndex;
        bool CanStow => duffleIndex >= 0 && stored + StackValue <= DuffleCapacity;
        public bool CanPack => CanStow || FindSpace(out _);

        public bool AddDuffle(int cash)
        {
            if (duffleIndex >= 0 || cash < 0 || cash > DuffleCapacity || cash % StackValue != 0)
                return false;
            for (int y = 0; y <= Rows - 2; y++)
                for (int x = 0; x <= Columns - 2; x++)
                {
                    var area = new RectInt(x,y,2,2);
                    if (!Fits(area)) continue;
                    duffleIndex = Count;
                    slots.Add(area);
                    stored = cash;
                    return true;
                }
            return false;
        }

        public bool Withdraw()
        {
            if (stored < StackValue || !PackLoose()) return false;
            stored -= StackValue;
            return true;
        }

        public RectInt this[int index] => slots[index];

        public bool Fits(RectInt area, int ignore = -1)
        {
            if (area.x < 0 || area.y < 0 || area.xMax > Columns || area.yMax > Rows)
                return false;
            for (int i = 0; i < Count; i++)
                if (i != ignore && slots[i].Overlaps(area)) return false;
            return true;
        }

        public bool FindSpace(out RectInt area)
        {
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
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
            if (!CanStow) return PackLoose();
            stored += StackValue;
            return true;
        }

        bool PackLoose()
        {
            // Plan around existing stacks so this pickup won't strand free cells.
            // Keep just the first placement, even when several stacks would fit.
            int before = Count;
            for (int count = Columns * Rows / 2 - before - (duffleIndex >= 0 ? 1 : 0); count > 0; count--)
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

        public void Discard(int index)
        {
            slots.RemoveAt(index);
            if (index == duffleIndex)
            {
                duffleIndex = -1;
                stored = 0;
            }
            else if (index < duffleIndex) duffleIndex--;
        }
    }
}
