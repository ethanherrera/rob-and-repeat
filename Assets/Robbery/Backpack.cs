using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    [System.Serializable]
    public sealed partial class Backpack
    {
        public const int Columns = 5, Rows = 5, StackValue = 100;
        [SerializeField] List<RectInt> slots = new();
        [SerializeField] bool large;
        // IsPocket refers to a searchable NPC or world container, never the player's pockets.
        [System.NonSerialized] internal bool IsPocket;
        [System.NonSerialized] internal bool IsProtected;
        internal static Backpack Protected() => new() { IsProtected=true };
        static bool Protectable(ItemInstance item) => !item.IsBag && !item.IsAccess &&
            item.definitionId is not ("records" or "parcel");
        [System.NonSerialized] internal RaidFacts Delivery;
        internal bool Accepts(ItemInstance item)=>IsProtected ? Protectable(item) : !IsPocket || (Delivery!=null && !Delivery.delivered &&
            item.definitionId=="parcel" && Delivery.Original(item));
        internal static Backpack Pockets() => new() { IsPocket=true };
        internal bool IsPlayerPack => !large && !IsPocket && !IsProtected;
        public int Width => IsProtected ? 2 : IsPocket ? 3 : large ? 8 : Columns;
        [System.NonSerialized] internal int DisplaySlots;
        [System.NonSerialized] internal System.Action<ItemInstance> Removed;
        public int Height => DisplaySlots>0 ? (DisplaySlots+2)/3 : IsPocket || IsProtected ? 2 : large ? 12 : Rows;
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
        internal int UnitsOf(string id)
        {
            int units=0;
            foreach(var item in items)if(item.definitionId==id)units+=item.Quantity;
            return units;
        }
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

        // One press moves only the selected stack. Overflow stays in its original slot.
        internal bool CombineStacks(int index)
        {
            if (index<0 || index>=Count || !items[index].IsStackable) return false;
            int destination=items[index].IsCash ? CashTarget(index) : LargestStack(items[index].definitionId,index);
            if (destination<0) return false;
            return MergeInto(this,index,slots[destination].position);
        }

        public bool UseZipTie() =>
#if UNITY_EDITOR || DEBUG
            DebugSettings.Current?.Tools==true ||
#endif
            UseTool(ZipTieIndex);
        public bool UsePick() =>
#if UNITY_EDITOR || DEBUG
            DebugSettings.Current?.Tools==true ||
#endif
            UseTool(SmallestStack(ItemDefinition.Lockpick));
        internal bool UseTool(int i)
        {
            if (!IsTool(i)) return false;
            if (items[i].Quantity==1) Discard(i);
            else items[i].extraIds.RemoveAt(items[i].Quantity-2);
            return true;
        }

        int MergeTarget(ItemInstance item,Vector2Int cell)
        {
            if (!item.IsStackable) return -1;
            for (int i=0;i<Count;i++)
                if (items[i]!=item && slots[i].Contains(cell) && (items[i].CanMerge(item) ||
                    (item.IsBullet && items[i].IsMagazine && items[i].Rounds<ItemInstance.MagazineSize))) return i;
            return -1;
        }

        internal bool CanMergeAt(ItemInstance item,Vector2Int cell) => MergeTarget(item,cell)>=0;

        bool MergeInto(Backpack target,int index,Vector2Int cell)
        {
            int dest=target.MergeTarget(items[index],cell);
            if (dest<0) return false;
            var destination=target.items[dest];
            if (destination.IsCash)
            {
                if (MergeCash(destination,items[index])) Discard(index);
                return true;
            }
            if (destination.IsMagazine ? FillMagazine(items[index],destination) : destination.Merge(items[index])) Discard(index);
            return true;
        }

        // Pickups and quick transfers are atomic. Check overflow space before moving any IDs.
        internal bool ReceiveStack(ItemInstance item,bool autoLoad=false)
        {
            int room=0;
            if (autoLoad && item.IsBullet)
                foreach (var mag in items) if (mag.IsMagazine) room+=ItemInstance.MagazineSize-mag.Rounds;
            foreach (var stack in items)
                if (stack.CanMerge(item)) room+=stack.MaxQuantity-stack.Quantity;
            if (room<item.Quantity && Used==Width*Height) return false;
            int dest;
            if (autoLoad && item.IsBullet)
                while ((dest=MagazineIndex(false))>=0)
                    if (FillMagazine(item,items[dest])) return true;
            while ((dest=LargestStack(item.definitionId))>=0)
                if (items[dest].Merge(item)) return true;
            return PlaceSquare(item);
        }

        internal void GiveChange(int index,Vector2Int cell,int remainder=50)
        {
            items[index].TakeCash(items[index].Cash-remainder);
            items[index].definitionId=ItemDefinition.Change;
            items[index].amount=remainder;
            slots[index]=new RectInt(cell,Vector2Int.one);
        }
        internal int LootValue
        {
            get
            {
                int total=Value;
                foreach (var item in items) total+=item.JewelryValue;
                return total;
            }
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

        [field: System.NonSerialized] internal BagSpec LastFilled { get; private set; }
        void Deposit(ItemInstance target,ItemInstance piece)
        {
            target.StorePiece(piece);
            if (target.Free!=0) return;
            LastFilled=target.Bag;
            try { DuffleFilled?.Invoke(); }
            finally { LastFilled=null; }
        }

        ItemInstance At(int index) => index>=0 && index<items.Count && items[index].IsBag ? items[index] : null;
        public bool IsDuffle(int index) => At(index)?.IsDuffle==true;
        internal bool IsBag(int index) => At(index)!=null;
        internal bool IsLoot(int index) => index>=0 && index<Count && (items[index].IsCash || items[index].IsJewelry);
        public int StoredAt(int index) => At(index)?.Cash ?? 0;
        public bool CanDeposit(int source,int target) => CanDeposit(source,this,target);
        internal bool CanDeposit(int source,Backpack destination,int target) =>
            IsLoot(source) && destination?.At(target) is ItemInstance bag && items[source].Quantity==1 &&
            bag.IsJewelBag==items[source].IsJewelry && bag.Free>0;

        internal bool DepositAt(int source,Backpack destination,int target)
        {
            if (!CanDeposit(source,destination,target)) return false;
            var piece=items[source];
            var bag=destination.items[target];
            if (piece.Cash>bag.Free) piece=piece.TakeCash(bag.Free);
            else Discard(source);
            destination.Deposit(bag,piece);
            return true;
        }

        public bool HasDuffle => items.Exists(item=>item.IsDuffle);
        internal bool HasBagFor(ItemInstance piece) => items.Exists(item=>item.IsBag && item.IsJewelBag==piece.IsJewelry);
        public bool CanPack => CanPackAmount(StackValue);
        internal bool CanPackAmount(int amount) => Preferred(false,amount)!=null || LooseRoom(amount);

        ItemInstance Preferred(bool jewelry,int amount)
        {
            ItemInstance best=null;
            foreach (var bag in items)
                if (bag.IsBag && bag.IsJewelBag==jewelry && bag.Free>=(jewelry ? 1 : amount) &&
                    (best==null || bag.Capacity>best.Capacity || bag.Capacity==best.Capacity && bag.Occupied>best.Occupied))
                    best=bag;
            return best;
        }

        public bool MoveToDuffle(int source,int? destination=null,Backpack other=null)
        {
            if (!IsLoot(source)) return false;
            var piece=items[source];
            int target=destination ?? items.IndexOf(Preferred(piece.IsJewelry,piece.IsCash ? 1 : piece.Worth));
            if (target>=0 || destination.HasValue || other==null || other.IsPocket) return DepositAt(source,this,target);
            return DepositAt(source,other,other.items.IndexOf(other.Preferred(piece.IsJewelry,1)));
        }

        public bool AddDuffle(int cash)
        {
            if (cash < 0 || cash > DuffleCapacity || cash % StackValue != 0)
                return false;
            return Receive(ItemInstance.Duffle(cash));
        }

        internal bool Receive(ItemInstance item)
        {
            if (IsProtected && !Accepts(item)) return false;
            if (item.MaxQuantity>1) return ReceiveStack(item,true);
            if (item.IsCash || item.IsJewelry)
            {
                var bag=Preferred(item.IsJewelry,item.Worth);
                if (bag==null) return item.IsCash ? ReceiveLoose(item) : PlaceSquare(item);
                Deposit(bag,item);
                return true;
            }
            return PlaceSquare(item);
        }

        // Save migration and recovery must not merge, split or auto-load items.
        internal bool PlaceIntact(ItemInstance item) => item.IsCash ? PackLoose(item) : PlaceSquare(item);

        bool PlaceSquare(ItemInstance item)
        {
            var size=item.Bag?.Cells ?? Vector2Int.one;
            for (int turn=0;turn<(size.x==size.y?1:2);turn++,size=new Vector2Int(size.y,size.x))
            for (int y=0;y<=Height-size.y;y++)
                for (int x=0;x<=Width-size.x;x++)
                {
                    var area=new RectInt(x,y,size.x,size.y);
                    if (!Fits(area)) continue;
                    items.Add(item);
                    slots.Add(area);
                    return true;
                }
            return false;
        }

        internal bool TakePiece(int index,int entryIndex,Backpack destination,int target=-1,Vector2Int? cell=null)
        {
            var bag=At(index);
            if (bag?.IsJewelBag!=true || destination==null || entryIndex<0 || entryIndex>=bag.cashIds.Count) return false;
            var entry=bag.EntryAt(entryIndex);
            var piece=ItemInstance.Loot(entry.kind,entry.value,bag.cashIds[entryIndex]);
            if (target>=0)
            {
                var other=destination.At(target);
                if (other==bag || other?.IsJewelBag!=true || other.Free<1) return false;
                bag.RemoveEntry(entryIndex);
                destination.Deposit(other,piece);
                return true;
            }
            if (cell.HasValue)
            {
                var area=new RectInt(cell.Value,Vector2Int.one);
                if (!destination.Fits(area)) return false;
                destination.Import(area,piece);
            }
            else if (!destination.PlaceSquare(piece)) return false;
            bag.RemoveEntry(entryIndex);
            return true;
        }

        public bool Withdraw(int index,bool bulk=false)
        {
            var bag = At(index);
            if (bag == null || bag.cashIds.Count == 0) return false;
            int last = bag.cashIds.Count-1;
            if (bag.IsJewelBag) return TakePiece(index,last,this);
            var entry=bag.EntryAt(last);
            int target=bulk && bag.IsDuffle ? CashTarget() : -1;
            if (target>=0)
            {
                int space=ItemInstance.CashLimit-items[target].Cash;
                if (entry.value>space)
                {
                    var part=ItemInstance.Loot(ItemDefinition.Cash,space);
                    RaidFacts.Active?.Split(bag.cashIds[last],part.uuid);
                    bag.Spend(space);
                    items[target].AppendCash(part);
                    return true;
                }
            }
            if (bag.IsDuffle && entry.value>ItemInstance.CashLimit)
            {
                var portion=ItemInstance.Loot(ItemDefinition.Cash,ItemInstance.CashLimit);
                if (!PackLoose(portion)) return false;
                RaidFacts.Active?.Split(bag.cashIds[last],portion.uuid);
                bag.Spend(ItemInstance.CashLimit);
                return true;
            }
            var piece=ItemInstance.Loot(entry.kind,entry.value,bag.cashIds[last]);
            if (!(piece.IsCash ? ReceiveLoose(piece) : PlaceSquare(piece))) return false;
            bag.RemoveLast();
            return true;
        }

        public RectInt this[int index] => slots[index];

        public bool Fits(RectInt area, int ignore = -1) => FitsWithin(area,ignore,Width,Height);

        bool FitsWithin(RectInt area,int ignore,int width,int height)
        {
            if (area.x < 0 || area.y < 0 || area.width <= 0 || area.height <= 0 || area.x > width - area.width || area.y > height - area.height)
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

        int CashTarget(int except=-1)
        {
            int best=-1;
            for (int i=0;i<Count;i++)
                if (i!=except && items[i].IsCash && items[i].Cash<ItemInstance.CashLimit &&
                    (best<0 || items[i].Cash>items[best].Cash)) best=i;
            return best;
        }

        static bool MergeCash(ItemInstance target,ItemInstance source)
        {
            int room=ItemInstance.CashLimit-target.Cash;
            bool entire=source.Cash<=room;
            target.AppendCash(entire ? source : source.TakeCash(room));
            return entire;
        }

        bool LooseRoom(int amount,bool change=false)
        {
            foreach (var stack in items)
                if (stack.IsCash) amount-=ItemInstance.CashLimit-stack.Cash;
            return amount<=0 || amount<=ItemInstance.CashLimit && (change ? Used<Width*Height : FindSpace(out _));
        }

        bool ReceiveLoose(ItemInstance item)
        {
            if (!LooseRoom(item.Cash,item.IsChange)) return false;
            int target;
            while ((target=CashTarget())>=0)
                if (MergeCash(items[target],item)) return true;
            return PackLoose(item);
        }

        internal bool ReceivePayout(int dollars)
        {
            while (dollars>0)
            {
                var bag=Preferred(false,1);
                int value=Mathf.Min(dollars,ItemInstance.CashLimit);
                if (bag!=null) value=Mathf.Min(value,bag.Free);
                var piece=ItemInstance.Loot(ItemDefinition.Cash,value);
                if (bag!=null) Deposit(bag,piece);
                else if (!ReceiveLoose(piece)) return false;
                dollars-=value;
            }
            return true;
        }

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
            if (!FindCashPair(out var pair)) return false;
            slots.Add(pair);
            items.Add(item);
            return true;
        }

        // Every two-cell bill joins opposite checkerboard colors. Find a maximum
        // matching so the first placement never strands another possible bill.
        bool FindCashPair(out RectInt pair)
        {
            int width=Width, total=width*Height;
            System.Span<int> matches=stackalloc int[total];
            matches.Fill(-1);
            foreach(var slot in slots)
                for(int y=slot.y;y<slot.yMax;y++)
                    for(int x=slot.x;x<slot.xMax;x++)matches[y*width+x]=-2;
            System.Span<bool> seen=stackalloc bool[total];
            for(int i=0;i<total;i++)
            {
                if(matches[i]==-2 || ((i%width+i/width)&1)!=0)continue;
                seen.Clear();
                Match(i,width,matches,seen);
            }
            pair=default;
            int first=total;
            for(int i=0;i<total;i++)
            {
                if(matches[i]<0)continue;
                int start=Mathf.Min(i,matches[i]);
                if(start>=first)continue;
                first=start;
                int w=Mathf.Abs(i-matches[i])==1?2:1;
                pair=new RectInt(start%width,start/width,w,3-w);
            }
            return first<total;
        }

        static bool Match(int cell,int width,System.Span<int> matches,System.Span<bool> seen)
        {
            int x=cell%width;
            System.Span<int> adjacent=stackalloc int[]{x>0?cell-1:-1,x+1<width?cell+1:-1,cell+width,cell-width};
            // Prefer a free horizontal neighbor before rerouting earlier matches.
            for(int pass=0;pass<2;pass++)
            foreach(int n in adjacent)
            {
                if((uint)n>=matches.Length || seen[n] || matches[n]==-2)continue;
                if(pass==0 && matches[n]>=0)continue;
                seen[n]=true;
                if(matches[n]>=0 && !Match(matches[n],width,matches,seen))continue;
                matches[n]=cell;
                return true;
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
            if (Delivery!=null || target.DisplaySlots>0 || target!=this && !target.Accepts(items[index])) return false;
            if (target == this) return Move(index, cell, rotate);
            if (MergeInto(target,index,cell)) return true;
            var area = slots[index];
            area.position = cell;
            if (rotate) area.size = new Vector2Int(area.height, area.width);
            if (!target.Fits(area)) return false;

            target.items.Add(items[index]);
            target.slots.Add(area);
            if(target.Delivery!=null)target.Delivery.delivered=true;
            Discard(index);
            return true;
        }

        public bool QuickTransfer(int index, Backpack target)
        {
            if (target == null || target == this || index < 0 || index >= Count) return false;
            if (Delivery!=null || !target.Accepts(items[index]))return false;
            if (IsPocket)
            {
                if (!target.Receive(items[index])) return false;
                Discard(index);
                return true;
            }
            if (items[index].IsCash)
            {
                if (!target.ReceiveLoose(items[index])) return false;
                Discard(index);
                return true;
            }
            if (items[index].MaxQuantity>1)
            {
                if (!target.ReceiveStack(items[index])) return false;
                Discard(index);
                return true;
            }
            for (int turn = 0; turn < (items[index].CanRotate ? 2 : 1); turn++)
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
                    if (IsBag(i) == (pass == 0)) QuickTransfer(i, target);
            return before - Count;
        }

        internal void Import(RectInt rect, ItemInstance item)
        {
            slots.Add(rect);
            items.Add(item);
        }

        internal bool Valid(bool stash, HashSet<System.Guid> seen,bool legacy=false)
        {
            int width=legacy?6:Width,height=legacy?6:Height;
            if (large != stash || slots == null || items == null || items.Count != Count || Count > width * height) return false;
            for (int i = 0; i < Count; i++)
            {
                if (items[i] == null || !items[i].Valid(seen) || (IsProtected && !Accepts(items[i]))) return false;
                var r = slots[i];
                if (!FitsWithin(r,i,width,height) || (items[i].Bag is BagSpec spec ? r.size!=spec.Cells && r.size!=new Vector2Int(spec.height,spec.width) :
                    items[i].IsJewelry || items[i].IsTool || items[i].IsAmmo || items[i].IsWeapon || items[i].IsChange ? r.width!=1 || r.height!=1 :
                    !((r.width == 2 && r.height == 1) || (r.width == 1 && r.height == 2)))) return false;
            }
            return true;
        }

        public void Discard(int index)
        {
            Removed?.Invoke(items[index]);
            slots.RemoveAt(index);
            items.RemoveAt(index);
        }
    }
}
