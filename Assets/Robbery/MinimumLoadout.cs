using System.Collections.Generic;

namespace RobAndRepeat
{
    // A receipt is transient. Only the ordinary items delivered by settlement persist.
    internal sealed class MinimumLoadout
    {
        internal readonly List<(string id,int count)> Delivered=new();
        internal bool Waiting { get; private set; }

        internal static MinimumLoadout Refill(GameSaveData data)
        {
            var receipt=new MinimumLoadout();
            int pills=4,shots=1,bags=1,magazines=1,rounds=ItemInstance.MagazineSize;
            void Count(ItemInstance item)
            {
                if (item==null) return;
                if (item.definitionId==ItemDefinition.Ibuprofen) pills-=item.Quantity;
                else if (item.definitionId==ItemDefinition.Adrenaline) shots-=item.Quantity;
                else if (item.IsDuffle) bags--;
                else if (item.IsAmmo)
                {
                    if (item.IsMagazine) magazines--;
                    rounds-=item.Rounds;
                }
            }

            var stash=data.inventory.stash;
            var pack=data.inventory.pack;
            for (int i=0;i<pack.Count;i++) Count(pack.ItemAt(i));
            for (int i=0;i<stash.Count;i++) Count(stash.ItemAt(i));
            var pockets=data.inventory.Pockets;
            for (int i=0;i<pockets.Count;i++) Count(pockets.ItemAt(i));
            Count(data.equippedMagazine);
            foreach (var item in data.recoveredGear) Count(item);

            // Reserve the largest footprint first. Receive loads loose rounds into
            // available stash magazines, including a replacement just delivered.
            receipt.Add(data,ItemDefinition.Duffle,bags);
            receipt.Add(data,ItemDefinition.Magazine,magazines);
            receipt.Add(data,ItemDefinition.Bullet,rounds);
            receipt.Add(data,ItemDefinition.Ibuprofen,pills);
            receipt.Add(data,ItemDefinition.Adrenaline,shots);
            return receipt.Delivered.Count>0 || receipt.Waiting ? receipt : null;
        }

        void Add(GameSaveData data,string id,int missing)
        {
            if (missing<=0) return;
            int delivered=0;
            for (int i=0;i<missing;i++)
            {
                var item=ItemInstance.Create(id);
                if (data.inventory.stash.Receive(item)) delivered++;
                else
                {
                    Waiting=true;
                    var stack=data.recoveredGear.Find(s=>s.CanMerge(item));
                    if (stack==null) data.recoveredGear.Add(item);
                    else stack.Merge(item);
                }
            }
            if (delivered>0) Delivered.Add((id,delivered));
        }
    }
}
