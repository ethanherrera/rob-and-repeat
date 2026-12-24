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
        bool Primary(Backpack bag,int index,out string message);
        bool Separate(Backpack bag,int index);
    }

    internal sealed class InventoryActions : IInventoryActions
    {
        readonly Action<Cue> play;
        internal InventoryActions(Action<Cue> play) => this.play = play;

        static ItemAction TransferAction(Backpack from,Backpack to) =>
            from.IsPocket && from!=to ? ItemAction.Collect : ItemAction.Move;

        internal bool Place(Backpack from, int index, Backpack to, Vector2Int cell, bool rotate)
        {
            if (index < 0 || index >= from.Count) return false;
            var area = from[index];
            var item = from.ItemAt(index);
            if (!from.Transfer(index, to, cell, rotate)) return false;
            if (from != to || area.position != cell || (rotate && area.width != area.height))
                play(ItemSounds.Resolve(item.definitionId, TransferAction(from,to)));
            return true;
        }

        internal bool Quick(Backpack from, int index, Backpack to)
        {
            if (index < 0 || index >= from.Count) return false;
            string id = from.ItemAt(index).definitionId;
            if (!from.QuickTransfer(index, to)) return false;
            play(ItemSounds.Resolve(id, TransferAction(from,to)));
            return true;
        }

        internal int StashAll(Backpack from, Backpack to)
        {
            int moved = from.StashAll(to);
            if (moved > 0) play(ItemSounds.Resolve(null, ItemAction.Move));
            return moved;
        }

        internal bool TakePiece(Backpack from,int index,int entry,Backpack to,int target=-1,Vector2Int? cell=null)
        {
            if (index<0 || index>=from.Count || entry<0 || entry>=from.ItemAt(index).cashIds.Count) return false;
            string id=from.ItemAt(index).EntryAt(entry).kind;
            if (!from.TakePiece(index,entry,to,target,cell)) return false;
            play(ItemSounds.Resolve(id,ItemAction.Collect));
            return true;
        }

        internal bool DepositAt(Backpack from,int index,Backpack to,int target)
        {
            string id=from.ItemAt(index).definitionId;
            if (!from.DepositAt(index,to,target)) return false;
            play(ItemSounds.Resolve(id,ItemAction.Collect));
            return true;
        }

        internal bool Cash(Backpack bag, int index, int? target = null)
        {
            if (!bag.IsLoot(index) && !bag.IsBag(index)) return false;
            var item = bag.ItemAt(index);
            string id = item.IsBag
                && item.cashIds.Count>0 ? item.EntryAt(item.cashIds.Count-1).kind
                : item.definitionId;
            if (!(item.IsBag ? bag.Withdraw(index) : bag.MoveToDuffle(index, target))) return false;
            play(ItemSounds.Resolve(id, ItemAction.Collect));
            return true;
        }

        public bool Combine(Backpack bag,int index,out string message)
        {
            message=null;
            if (index<0 || index>=bag.Count || !bag.ItemAt(index).IsStackable) return false;
            string definition=bag.ItemAt(index).definitionId;
            bool combined=bag.CombineStacks(index);
            if (combined) play(ItemSounds.Resolve(definition,ItemAction.Move));
            message=combined ? "Stacks combined" : "No stacks to combine";
            return combined;
        }

        public bool Primary(Backpack bag,int index,out string message)
        {
            IInventoryItemControls item=bag.ItemAt(index);
            switch (item.Primary)
            {
                case InventoryPrimary.CombineStacks:
                    return Combine(bag,index,out message);
                case InventoryPrimary.LoadMagazine:
                    bool loaded=LoadBullets(bag,index);
                    message=loaded ? "Moved to magazine" : "No magazine with space";
                    return loaded;
                case InventoryPrimary.DepositCash:
                    bool jewelry=bag.ItemAt(index).IsJewelry;
                    bool stored=Cash(bag,index);
                    message=jewelry ? stored ? "Moved to jewelry bag" : "No jewelry bag with room" :
                        stored ? "Moved to duffle" : bag.HasDuffle ? "Duffle full" : "No duffle in this grid";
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

        public bool Separate(Backpack bag,int index)
        {
            var item=bag.ItemAt(index);
            if (item.IsBag) return Cash(bag,index);
            if (!bag.Separate(index)) return false;
            play(ItemSounds.Resolve(item.IsMagazine ? ItemDefinition.Bullet : item.definitionId,ItemAction.Move));
            return true;
        }

        internal bool LoadBullets(Backpack bag,int index)
        {
            if (!bag.LoadBullets(index)) return false;
            play(ItemSounds.Resolve(ItemDefinition.Bullet,ItemAction.Move));
            return true;
        }

        internal void Discard(Backpack bag, int index)
        {
            string id = bag.ItemAt(index).definitionId;
            bag.Discard(index);
            play(ItemSounds.Resolve(id, ItemAction.Discard));
        }
    }
}
