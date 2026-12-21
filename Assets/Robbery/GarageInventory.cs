using System.Linq;
using UnityEngine;

namespace RobAndRepeat
{
    [System.Serializable]
    public sealed class GarageInventory
    {
        public Backpack pack = new();
        public Backpack stash = Backpack.Stash();

        public enum PurchaseStatus { Ready, InsufficientCash, NoSpace }
        public int DufflePrice => pack.HasDuffle || stash.HasDuffle ? 500 : 0;

        // Loose stacks spent at checkout may clear the delivery footprint.
        public PurchaseStatus QuoteDuffle(out RectInt delivery)
        {
            delivery = default;
            int price = DufflePrice;
            if (stash.Value < price) return PurchaseStatus.InsufficientCash;
            for (int y=0; y<=stash.Height-2; y++)
                for (int x=0; x<=stash.Width-2; x++)
                {
                    var area = new RectInt(x,y,2,2);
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

        public bool BuyDuffle()
        {
            if (QuoteDuffle(out var area) != PurchaseStatus.Ready) return false;
            int remaining = DufflePrice;
            // Clear the reserved cells first, then spend other loose cash before bagged cash.
            for (int pass=0; pass<2 && remaining>0; pass++)
                for (int i=stash.Count-1; i>=0 && remaining>0; i--)
                {
                    if (!stash.IsCash(i) || (pass==0 && !stash[i].Overlaps(area))) continue;
                    int paid=Mathf.Min(remaining,stash.ItemAt(i).Cash);
                    if (paid<stash.ItemAt(i).Cash) stash.GiveChange(i,stash[i].position);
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
            stash.Import(area,ItemInstance.Duffle(0));
            return true;
        }

        public const int ToolPrice=50;

        public PurchaseStatus QuoteZipTie(out RectInt delivery,out int payment) =>
            QuoteTool(false,out delivery,out payment);

        public PurchaseStatus QuoteTool(bool pick,out RectInt delivery,out int payment)
        {
            delivery=default;
            payment=-1;
            if (stash.Value<ToolPrice) return PurchaseStatus.InsufficientCash;
            // Prefer exact change. Splitting a loose $100 stack also frees a cell.
            for (int i=0;i<stash.Count;i++)
            {
                if (!stash.IsCash(i)) continue;
                payment=i;
                if (stash.ItemAt(i).IsChange) break;
            }
            if (payment>=0)
            {
                delivery=new RectInt(stash[payment].position,Vector2Int.one);
                return PurchaseStatus.Ready;
            }
            for (int i=0;i<stash.Count;i++)
                if (stash.StoredAt(i)>0 && (payment<0 || stash.StoredAt(i)<stash.StoredAt(payment))) payment=i;
            int stack=stash.SmallestStack(pick ? ItemDefinition.Lockpick : ItemDefinition.ZipTie);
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
            var item=stash.ItemAt(i);
            if (item.IsDuffle) item.Spend(ToolPrice);
            else if (item.IsChange) stash.Discard(i);
            else stash.GiveChange(i,stash[i].max-Vector2Int.one);
            return stash.Receive(ItemInstance.Create(pick ? ItemDefinition.Lockpick : ItemDefinition.ZipTie));
        }
    }
}
