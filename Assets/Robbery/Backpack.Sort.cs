using System;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Backpack
    {
        // Keep the item list and its indices stable. Only commit a complete layout.
        internal bool Compact()
        {
            if(IsPocket || Count==0)return false;
            var plan=new Packing(this).Solve();
            if(plan==null)return false;
            bool moved=false;
            for(int i=0;i<Count;i++)
            {
                moved|=slots[i]!=plan[i];
                slots[i]=plan[i];
            }
            return moved;
        }

        // Try the smallest possible number of rows first. Branch at the first
        // open cell on each distinct shape, both orientations, or a single/gap.
        // Identical shapes are interchangeable. Bound search on dense grids.
        sealed class Packing
        {
            readonly Backpack grid;
            readonly int width;
            readonly int[] rows,order;
            readonly bool[] placed;
            readonly RectInt[] result;
            int budget,limit;
            internal Packing(Backpack grid)
            {
                this.grid=grid;
                width=grid.Width;
                rows=new int[grid.Height];
                order=new int[grid.Count];
                placed=new bool[grid.Count];
                result=new RectInt[grid.Count];
                for(int i=0;i<order.Length;i++)order[i]=i;
                Array.Sort(order,Compare);
            }
            int Compare(int a,int b)
            {
                var x=grid[a];var y=grid[b];
                int c=(y.width*y.height).CompareTo(x.width*x.height);
                if(c==0)c=Math.Max(y.width,y.height).CompareTo(Math.Max(x.width,x.height));
                if(c==0)c=string.CompareOrdinal(grid.items[a].definitionId,grid.items[b].definitionId);
                return c!=0?c:a.CompareTo(b);
            }
            internal RectInt[] Solve()
            {
                int bottom=0,used=grid.Used;
                foreach(var r in grid.slots)bottom=Math.Max(bottom,r.yMax);
                for(limit=(used+width-1)/width;limit<=bottom;limit++)
                {
                    budget=6000;
                    if(Search(0,limit*width-used,0))return result;
                }
                return null;
            }
            bool Search(int cell,int gaps,int count)
            {
                if(count==order.Length)return true;
                if(--budget<0)return false;
                while(cell<width*limit && (rows[cell/width]&(1<<(cell%width)))!=0)cell++;
                if(cell>=width*limit)return false;
                int x=cell%width,y=cell/width,previous=-1;
                foreach(int i in order)
                {
                    if(placed[i])continue;
                    var slot=grid[i];
                    int w=Math.Max(slot.width,slot.height),h=Math.Min(slot.width,slot.height);
                    if(previous==w*16+h)continue;
                    previous=w*16+h;
                    for(int turn=0;turn<(w==h?1:2);turn++)
                    {
                        int a=turn==0?w:h,b=turn==0?h:w;
                        if(x+a>width || y+b>limit)continue;
                        int mask=((1<<a)-1)<<x;
                        bool fits=true;
                        for(int j=y;j<y+b;j++)if((rows[j]&mask)!=0){fits=false;break;}
                        if(!fits)continue;
                        for(int j=y;j<y+b;j++)rows[j]|=mask;
                        result[i]=new RectInt(x,y,a,b);
                        placed[i]=true;
                        if(Search(cell+1,gaps,count+1))return true;
                        placed[i]=false;
                        for(int j=y;j<y+b;j++)rows[j]&=~mask;
                        if(budget<0)return false;
                    }
                }
                // Skip an empty cell only if it can't be filled by a 1x1 item.
                if(previous==17 || gaps==0)return false;
                return Search(cell+1,gaps-1,count);
            }
        }
    }

    // F is shared with medicine. A long press must never also sort on release.
    internal sealed class SortTap
    {
        Backpack panel;
        float start;
        internal void Cancel()=>panel=null;
        internal bool Read(Backpack grid,UnityEngine.InputSystem.Keyboard keyboard)
        {
            var key=keyboard.fKey;
            if(key.wasPressedThisFrame){panel=grid;start=Time.unscaledTime;}
            if(panel==null)return false;
            if(panel!=grid || Time.unscaledTime-start>=.35f){Cancel();return false;}
            if(key.isPressed)return false;
            Cancel();
            return key.wasReleasedThisFrame && !grid.IsPocket;
        }
    }
}
