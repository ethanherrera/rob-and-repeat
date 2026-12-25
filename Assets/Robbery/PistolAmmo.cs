namespace RobAndRepeat
{
    public sealed partial class Backpack
    {
        internal int LargestStack(string definition,int exclude=-1)
        {
            int best=-1;
            for (int i=0;i<Count;i++)
            {
                var s=items[i];
                if (i!=exclude && s.definitionId==definition && s.Quantity<s.MaxQuantity &&
                    (best<0 || s.Quantity>items[best].Quantity)) best=i;
            }
            return best;
        }

        // Both actions prefer the fullest magazine. Only storage requires free space.
        internal int MagazineIndex(bool reload)
        {
            int best=-1;
            for (int i=0;i<Count;i++)
            {
                var m=items[i];
                if (!m.IsMagazine || (!reload && m.Rounds==ItemInstance.MagazineSize)) continue;
                if (best<0 || m.Rounds>items[best].Rounds) best=i;
            }
            return best;
        }

        static bool FillMagazine(ItemInstance stack,ItemInstance mag)
        {
            while (mag.Rounds<ItemInstance.MagazineSize)
            {
                bool last=stack.Quantity==1;
                mag.extraIds.Add(stack.PopId());
                if (last) return true;
            }
            return false;
        }

        public bool LoadBullets(int index,Backpack other=null)
        {
            if (index<0 || index>=Count || !items[index].IsBullet) return false;
            int dest=MagazineIndex(false);
            var destination=this;
            if (dest<0 && other!=null && !other.IsPocket)
            {
                destination=other;
                dest=other.MagazineIndex(false);
            }
            if (dest<0) return false;
            if (FillMagazine(items[index],destination.items[dest])) Discard(index);
            return true;
        }

        public bool Separate(int index)
        {
            if (index<0 || index>=Count) return false;
            var item=items[index];
            if (!item.CanSeparate) return false;
            if (item.IsBag) return Withdraw(index);
            if (item.IsCash)
            {
                if (!FindSpace(out _)) return false;
                return PackLoose(item.TakeCash(item.Cash/2));
            }
            var single=ItemInstance.Create(item.IsMagazine ? ItemDefinition.Bullet : item.definitionId,item.extraIds[^1]);
            if (item.IsJewelry) single.amount=item.JewelryValue/item.Quantity;
            // Deliberate splits bypass automatic stacking. Unloading bypasses auto-loading.
            if (!(item.IsMagazine ? ReceiveStack(single) : PlaceSquare(single))) return false;
            item.PopId();
            return true;
        }

        internal ItemInstance Exchange(int index,ItemInstance old)
        {
            var spare=items[index];
            if (old==null) Discard(index);
            else items[index]=old;
            return spare;
        }
    }

    public sealed class PistolAmmo
    {
        readonly Backpack pack;
        readonly System.Action<ItemInstance> onSwap;
        public ItemInstance Equipped { get; private set; }
        public int Loaded => Equipped?.Rounds ?? 0;
        public int Total
        {
            get
            {
                int sum=Loaded;
                for (int i=0;i<pack.Count;i++)
                {
                    var item=pack.ItemAt(i);
                    if (item.IsMagazine) sum+=item.Rounds;
                }
                return sum;
            }
        }

        public PistolAmmo(Backpack pack,ItemInstance magazine,System.Action<ItemInstance> onSwap=null)
        {
            this.pack=pack;
            this.onSwap=onSwap;
            Equipped=magazine;
        }

        int FullerSpare()
        {
            int i=pack.MagazineIndex(true);
            return i>=0 && pack.ItemAt(i).Rounds>Loaded ? i : -1;
        }

        public bool CanReload => FullerSpare()>=0;

        public bool Reload()
        {
            int i=FullerSpare();
            return Insert(i);
        }

        // Manual swaps may deliberately choose an emptier magazine.
        internal bool Insert(int i,Backpack source=null)
        {
            source??=pack;
            if (i<0 || i>=source.Count || !source.ItemAt(i).IsMagazine) return false;
            Equipped=source.Exchange(i,Equipped);
            onSwap?.Invoke(Equipped);
            return true;
        }

        internal bool Eject(UnityEngine.Vector2Int? destination=null,Backpack source=null)
        {
            source??=pack;
            if (Equipped==null) return false;
            if (destination.HasValue)
            {
                var cell=destination.Value;
                for (int i=0;i<source.Count;i++)
                    if (source[i].Contains(cell)) return Insert(i,source);
                var rect=new UnityEngine.RectInt(cell,UnityEngine.Vector2Int.one);
                if (!source.Fits(rect)) return false;
                source.Import(rect,Equipped);
            }
            else if (!source.Receive(Equipped)) return false;
            Equipped=null;
            onSwap?.Invoke(null);
            return true;
        }

        public bool Fire()
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Ammo==true) return true;
#endif
            if (Loaded==0) return false;
            Equipped.PopId();
            return true;
        }
    }
}
