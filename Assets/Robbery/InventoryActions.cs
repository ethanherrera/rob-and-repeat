using System;
using UnityEngine;

namespace RobAndRepeat
{
    internal enum ItemAction { Collect, Move, Drop, Discard, Use }

    internal static class ItemSounds
    {
        // Null inherits. Silent is a deliberate override, including for an entire category.
        internal static Cue Resolve(string id, ItemAction action)
        {
            if (action==ItemAction.Drop && id is ItemDefinition.Knife or ItemDefinition.Pistol) return Cue.ImpactMetal;
            if (action==ItemAction.Drop && BagCatalog.Get(id)!=null) return Cue.DuffleFull;
            if (action==ItemAction.Drop && Jewelry.Price(id)>0) return Cue.JewelryDrop;
            Cue? specific = (id, action) switch
            {
                ("energy", ItemAction.Collect or ItemAction.Move or ItemAction.Drop) => Cue.CanHandling,
                ("cigarettes" or "chocolate" or "parcel", ItemAction.Collect or ItemAction.Move or ItemAction.Drop) => Cue.PlasticWrap,
                ("alcohol", ItemAction.Collect or ItemAction.Move or ItemAction.Drop) => Cue.GlassBottle,
                ("board" or "module", ItemAction.Collect or ItemAction.Move or ItemAction.Drop) => Cue.ElectronicPart,
                ("records" or "red_ledger", ItemAction.Collect or ItemAction.Move or ItemAction.Drop) => Cue.PaperDocument,
                (ItemDefinition.StaffCard, ItemAction.Use) => Cue.KeycardAccess,
                (ItemDefinition.StaffKey, ItemAction.Use) => Cue.LockpickSuccess,
                (ItemDefinition.StaffKey, ItemAction.Collect or ItemAction.Drop) => Cue.StaffKeyPickup,
                (ItemDefinition.Ibuprofen, ItemAction.Use) => Cue.IbuprofenBottleOpen,
                (ItemDefinition.Ibuprofen, ItemAction.Drop) => Cue.IbuprofenBottleDrop,
                (ItemDefinition.Adrenaline, ItemAction.Use) => Cue.AdrenalineInjection,
                (ItemDefinition.Adrenaline, ItemAction.Drop) => Cue.AdrenalineSyringeDrop,
                (ItemDefinition.ZipTie, ItemAction.Use) => Cue.DuffleFull,
                _ => null
            };
            Cue? category = ItemDefinition.IsTool(id) && action == ItemAction.Drop ? Cue.MeleeContact : null;
            return specific ?? category ?? action switch
            {
                ItemAction.Discard => Cue.MenuClick,
                ItemAction.Use => Cue.Silent,
                _ => Cue.ItemPickup
            };
        }
    }

    // Player commands only. Loading, packing simulations and nested model operations stay silent.
    internal interface IInventoryActions
    {
        bool Combine(Backpack bag,int index,out string message);
        bool Primary(Backpack bag,int index,out string message,Backpack other=null);
        bool Separate(Backpack bag,int index);
        bool WithdrawAll(Backpack bag,int index,Action<string> notice);
    }

    internal sealed class InventoryActions : IInventoryActions
    {
        readonly Action<Cue> play;
        readonly Action<string> track;
        readonly Action collected;
        internal InventoryActions(Action<Cue> play,Action<string> track=null,Action collected=null)
        {
            this.play=play;
            this.track=track;
            this.collected=collected;
        }
        void Transferred(Backpack from,Backpack to,string id)
        {
            var action=TransferAction(from,to);
            if (action==ItemAction.Collect) collected?.Invoke();
            track?.Invoke(action==ItemAction.Collect?"pocket."+id:from==to?"inventory.move":"inventory.transfer");
            play(ItemSounds.Resolve(id,action));
        }

        static ItemAction TransferAction(Backpack from,Backpack to) =>
            from.IsPocket && from!=to ? ItemAction.Collect : ItemAction.Move;

        internal bool Place(Backpack from, int index, Backpack to, Vector2Int cell, bool rotate)
        {
            if (index < 0 || index >= from.Count) return false;
            var area = from[index];
            var item = from.ItemAt(index);
            if (!from.Transfer(index, to, cell, rotate)) return false;
            if (from != to || area.position != cell || (rotate && area.width != area.height))
                Transferred(from,to,item.definitionId);
            return true;
        }

        internal bool Sort(Backpack grid)
        {
            if(!grid.Compact())return false;
            track?.Invoke("inventory.move");
            play(ItemSounds.Resolve(null,ItemAction.Move));
            return true;
        }

        internal bool Quick(Backpack from, int index, Backpack to)
        {
            if (index < 0 || index >= from.Count) return false;
            string id = from.ItemAt(index).definitionId;
            if (!from.QuickTransfer(index, to)) return false;
            Transferred(from,to,id);
            return true;
        }

        internal int StashAll(Backpack from, Backpack to)
        {
            int moved = from.StashAll(to);
            if (moved > 0) track?.Invoke("inventory.stashAll");
            if (moved > 0) play(ItemSounds.Resolve(null, ItemAction.Move));
            return moved;
        }

        internal bool TakePiece(Backpack from,int index,int entry,Backpack to,int target=-1,Vector2Int? cell=null)
        {
            if (index<0 || index>=from.Count || entry<0 || entry>=from.ItemAt(index).cashIds.Count) return false;
            string id=from.ItemAt(index).EntryAt(entry).kind;
            if (!from.TakePiece(index,entry,to,target,cell)) return false;
            if (TransferAction(from,to)==ItemAction.Collect) collected?.Invoke();
            track?.Invoke("bag.withdraw");
            play(ItemSounds.Resolve(id,ItemAction.Collect));
            return true;
        }

        internal bool DepositAt(Backpack from,int index,Backpack to,int target)
        {
            string id=from.ItemAt(index).definitionId;
            if (!from.DepositAt(index,to,target)) return false;
            if (TransferAction(from,to)==ItemAction.Collect) collected?.Invoke();
            track?.Invoke("bag.deposit");
            play(ItemSounds.Resolve(id,ItemAction.Collect));
            return true;
        }

        internal bool Cash(Backpack bag, int index, int? target = null,Backpack other=null)
        {
            if (!bag.IsLoot(index) && !bag.IsBag(index)) return false;
            var item = bag.ItemAt(index);
            string id = item.IsBag
                && item.cashIds.Count>0 ? item.EntryAt(item.cashIds.Count-1).kind
                : item.definitionId;
            // The primary action can fill a local bag instead of moving the loot
            // out of the container, including a partial cash deposit.
            int before=bag.IsPocket && other!=null ? other.LootValue : -1;
            if (!(item.IsBag ? bag.Withdraw(index) : bag.MoveToDuffle(index, target,other))) return false;
            if (before>=0 && other.LootValue>before) collected?.Invoke();
            track?.Invoke(item.IsBag?"bag.withdraw":"bag.deposit");
            play(ItemSounds.Resolve(id, ItemAction.Collect));
            return true;
        }

        public bool Combine(Backpack bag,int index,out string message)
        {
            message=null;
            if (index<0 || index>=bag.Count || !bag.ItemAt(index).IsStackable) return false;
            string definition=bag.ItemAt(index).definitionId;
            bool combined=bag.CombineStacks(index);
            if (combined) track?.Invoke("inventory.combine");
            if (combined) play(ItemSounds.Resolve(definition,ItemAction.Move));
            message=combined ? "Stacks combined" : "No stacks to combine";
            return combined;
        }

        public bool Primary(Backpack bag,int index,out string message,Backpack other=null)
        {
            // Only player storage is a fallback. A shelf, body or delivery slot
            // may supply loot, but is never an automatic destination.
            if (other==bag || other?.IsPocket==true) other=null;
            IInventoryItemControls item=bag.ItemAt(index);
            switch (item.Primary)
            {
                case InventoryPrimary.CombineStacks:
                    return Combine(bag,index,out message);
                case InventoryPrimary.LoadMagazine:
                    bool loaded=LoadBullets(bag,index,other);
                    message=loaded ? "Moved to magazine" : "No magazine with space";
                    return loaded;
                case InventoryPrimary.DepositCash:
                    bool jewelry=bag.ItemAt(index).IsJewelry;
                    bool stored=Cash(bag,index,other:other);
                    message=jewelry ? stored ? "Moved to jewelry bag" : "No jewelry bag with room" :
                        stored ? "Moved to duffle" : bag.HasDuffle || other?.HasDuffle==true ? "Duffle full" : "No duffle available";
                    return stored;
                case InventoryPrimary.Separate:
                    bool split=Separate(bag,index);
                    message=split ? null : "No space in inventory";
                    return split;
                default:
                    message=null;
                    return false;
            }
        }

        public bool WithdrawAll(Backpack bag,int index,Action<string> notice)
        {
            if (index<0 || index>=bag.Count) return false;
            var item=bag.ItemAt(index);
            if (!item.CanWithdrawAll) return false;
            string id=item.IsBag ? item.EntryAt(item.cashIds.Count-1).kind : ItemDefinition.Bullet;
            bool moved=false;
            while (item.CanWithdrawAll)
            {
                if (!(item.IsBag ? bag.Withdraw(index,true) : bag.Separate(index)))
                {
                    notice?.Invoke("No space in inventory");
                    break;
                }
                moved=true;
                track?.Invoke(item.IsBag?"bag.withdraw":"inventory.split");
            }
            if (moved) play(ItemSounds.Resolve(id,item.IsBag ? ItemAction.Collect : ItemAction.Move));
            return moved;
        }

        public bool Separate(Backpack bag,int index)
        {
            var item=bag.ItemAt(index);
            if (item.IsBag) return Cash(bag,index);
            if (!bag.Separate(index)) return false;
            track?.Invoke("inventory.split");
            play(ItemSounds.Resolve(item.IsMagazine ? ItemDefinition.Bullet : item.definitionId,ItemAction.Move));
            return true;
        }

        internal bool LoadBullets(Backpack bag,int index,Backpack other=null)
        {
            bool taking=bag.IsPocket && other!=null && bag.MagazineIndex(false)<0;
            if (!bag.LoadBullets(index,other)) return false;
            if (taking) collected?.Invoke();
            track?.Invoke("magazine.load");
            play(ItemSounds.Resolve(ItemDefinition.Bullet,ItemAction.Move));
            return true;
        }

        internal void Discard(Backpack bag, int index)
        {
            string id = bag.ItemAt(index).definitionId;
            bag.Discard(index);
            track?.Invoke("discard."+id);
            play(ItemSounds.Resolve(id, ItemAction.Discard));
        }
    }
}
