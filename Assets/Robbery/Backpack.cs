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
        public int Value => Count * StackValue;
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
            if (!FindSpace(out var area)) return false;
            slots.Add(area);
            return true;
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

        public void Discard(int index) => slots.RemoveAt(index);
    }
}
