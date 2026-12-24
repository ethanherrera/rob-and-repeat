using System.Linq;
using UnityEngine;

namespace RobAndRepeat
{
    [System.Serializable]
    public sealed class GarageInventory
    {
        public Backpack pack = new();
        public Backpack stash = Backpack.Stash();

        public enum PurchaseStatus { Ready, InsufficientCash, NoSpace, MissingItem }
        public int DufflePrice => Price(BagCatalog.Get(ItemDefinition.Duffle));
        internal int Price(BagSpec spec) => spec.id==ItemDefinition.Duffle && !pack.HasDuffle && !stash.HasDuffle ? 0 : spec.price;

        // Loose stacks spent at checkout may clear the delivery footprint.
        public PurchaseStatus QuoteDuffle(out RectInt delivery) => QuoteBag(BagCatalog.Get(ItemDefinition.Duffle),out delivery);

        internal PurchaseStatus QuoteBag(BagSpec spec,out RectInt delivery) => QuoteBag(spec,Price(spec),out delivery);
        PurchaseStatus QuoteBag(BagSpec spec,int price,out RectInt delivery)
        {
            delivery = default;
            if (stash.Value < price) return PurchaseStatus.InsufficientCash;
            for (int turn=0; turn<(spec.width==spec.height?1:2); turn++)
            for (int y=0; y<stash.Height; y++)
                for (int x=0; x<stash.Width; x++)
                {
                    var area=new RectInt(new Vector2Int(x,y),turn==0?spec.Cells:new Vector2Int(spec.height,spec.width));
                    if (area.xMax>stash.Width || area.yMax>stash.Height) continue;
                    int cost = 0;
                    for (int i=0; i<stash.Count; i++)
                    {
                        if (!stash[i].Overlaps(area)) continue;
                        if (!stash.IsCash(i)) { cost = int.MaxValue; break; }
                        cost += stash.ItemAt(i).Cash;
                    }
                    if (cost > price) continue;
                    delivery = area;
                    return PurchaseStatus.Ready;
                }
            return PurchaseStatus.NoSpace;
        }

        public bool BuyDuffle() => BuyBag(BagCatalog.Get(ItemDefinition.Duffle));
        internal bool BuyBag(BagSpec spec) => BuyBag(spec,Price(spec));
        internal bool BuyBag(BagSpec spec,int remaining)
        {
            if (QuoteBag(spec,remaining,out var area)!=PurchaseStatus.Ready) return false;
            // Clear the reserved cells first, then spend other loose cash before bagged cash.
            for (int pass=0; pass<2 && remaining>0; pass++)
                for (int i=stash.Count-1; i>=0 && remaining>0; i--)
                {
                    if (!stash.IsCash(i) || (pass==0 && !stash[i].Overlaps(area))) continue;
                    int paid=Mathf.Min(remaining,stash.ItemAt(i).Cash);
                    if (paid<stash.ItemAt(i).Cash) stash.GiveChange(i,stash[i].position,stash.ItemAt(i).Cash-paid);
                    else stash.Discard(i);
                    remaining-=paid;
                }
            // Stable ordering keeps equally full bags in stash order without moving them.
            var bags = Enumerable.Range(0,stash.Count).Select(stash.ItemAt)
                .Where(item => item.IsDuffle && item.Cash > 0).OrderBy(item => item.Cash);
            foreach (var bag in bags)
            {
                if (remaining == 0) break;
                int paid=Mathf.Min(remaining,bag.Cash);
                bag.Spend(paid);
                remaining-=paid;
            }
            stash.Import(area,ItemInstance.Create(spec.id));
            return true;
        }

        public const int ToolPrice=50, BulletPrice=50, MagazinePrice=100;

        internal static int MedicinePrice(bool shot) => shot ? 150 : 75;
        internal static string MedicineId(bool shot) => shot ? ItemDefinition.Adrenaline : ItemDefinition.Ibuprofen;

        internal PurchaseStatus QuoteMedicine(bool shot)
        {
            int price=MedicinePrice(shot);
            if (stash.Value<price) return PurchaseStatus.InsufficientCash;
            if (stash.Used<stash.Width*stash.Height || stash.LargestStack(MedicineId(shot))>=0)
                return PurchaseStatus.Ready;
            for (int i=0;i<stash.Count;i++)
                if (stash.IsCash(i) && (!stash.ItemAt(i).IsChange || stash.ItemAt(i).Cash<=price))
                    return PurchaseStatus.Ready;
            return PurchaseStatus.NoSpace;
        }

        internal bool BuyMedicine(bool shot)
        {
            if (QuoteMedicine(shot)!=PurchaseStatus.Ready) return false;
            SpendSmall(MedicinePrice(shot));
            return stash.Receive(ItemInstance.Create(MedicineId(shot)));
        }

        public PurchaseStatus QuoteAmmo(bool magazine)
        {
            if (stash.Value<(magazine ? MagazinePrice : BulletPrice)) return PurchaseStatus.InsufficientCash;
            if (stash.Used<stash.Width*stash.Height) return PurchaseStatus.Ready;
            int room=0;
            for (int i=0;i<stash.Count;i++)
            {
                // A partial payment frees a cell only when a two-cell bundle becomes change.
                if (stash.IsCash(i) && (!stash.ItemAt(i).IsChange || stash.ItemAt(i).Cash<=(magazine?MagazinePrice:BulletPrice))) return PurchaseStatus.Ready;
                var item=stash.ItemAt(i);
                if (!magazine && item.IsBullet) room+=item.MaxQuantity-item.Quantity;
            }
            return room>=ItemInstance.StackLimit ? PurchaseStatus.Ready : PurchaseStatus.NoSpace;
        }

        public bool BuyAmmo(bool magazine)
        {
            if (QuoteAmmo(magazine)!=PurchaseStatus.Ready) return false;
            SpendSmall(magazine ? MagazinePrice : BulletPrice);
            return magazine ? stash.Receive(ItemInstance.Create(ItemDefinition.Magazine)) : stash.ReceiveStack(ItemInstance.BulletStack());
        }

        void SpendSmall(int remaining)
        {
            while (remaining>0)
            {
                int best=-1;
                for (int i=0;i<stash.Count;i++)
                {
                    var candidate=stash.ItemAt(i);
                    if (candidate.Cash==0) continue;
                    int Rank(ItemInstance item) => item.IsDuffle ? 3 : item.Cash<=remaining ? 0 : item.IsChange ? 2 : 1;
                    if (best<0 || Rank(candidate)<Rank(stash.ItemAt(best)) ||
                        Rank(candidate)==Rank(stash.ItemAt(best)) && candidate.Cash<stash.ItemAt(best).Cash) best=i;
                }
                var payment=stash.ItemAt(best);
                int paid=Mathf.Min(remaining,payment.Cash);
                if (payment.IsDuffle) payment.Spend(paid);
                else if (paid==payment.Cash) stash.Discard(best);
                else stash.GiveChange(best,stash[best].max-Vector2Int.one,payment.Cash-paid);
                remaining-=paid;
            }
        }

        public PurchaseStatus QuoteZipTie(out RectInt delivery,out int payment) =>
            QuoteTool(false,out delivery,out payment);

        public PurchaseStatus QuoteTool(bool pick,out RectInt delivery,out int payment)
        {
            delivery=default;
            payment=-1;
            if (stash.Value<ToolPrice) return PurchaseStatus.InsufficientCash;
            // Spendable one-cell change or any two-cell bundle can free delivery space.
            for (int i=0;i<stash.Count;i++)
            {
                if (!stash.IsCash(i) || stash.ItemAt(i).IsChange && stash.ItemAt(i).Cash>ToolPrice) continue;
                payment=i;
                if (stash.ItemAt(i).IsChange) break;
            }
            if (payment>=0)
            {
                delivery=new RectInt(stash[payment].position,Vector2Int.one);
                return PurchaseStatus.Ready;
            }
            for (int i=0;i<stash.Count;i++)
                if (stash.ItemAt(i).Cash>0 && (payment<0 || stash.ItemAt(i).Cash<stash.ItemAt(payment).Cash)) payment=i;
            int stack=stash.LargestStack(pick ? ItemDefinition.Lockpick : ItemDefinition.ZipTie);
            if (stack>=0 && stash.ItemAt(stack).Quantity<ItemInstance.StackLimit)
            {
                delivery=stash[stack];
                return PurchaseStatus.Ready;
            }
            for (int y=0;y<stash.Height;y++)
                for (int x=0;x<stash.Width;x++)
                {
                    delivery=new RectInt(x,y,1,1);
                    if (stash.Fits(delivery)) return PurchaseStatus.Ready;
                }
            return PurchaseStatus.NoSpace;
        }

        public bool BuyZipTie() => BuyTool(false);
        public bool BuyLockpick() => BuyTool(true);

        bool BuyTool(bool pick)
        {
            if (QuoteTool(pick,out _,out int i)!=PurchaseStatus.Ready) return false;
            SpendSmall(ToolPrice);
            return stash.Receive(ItemInstance.Create(pick ? ItemDefinition.Lockpick : ItemDefinition.ZipTie));
        }
    }
}
