using System;
using System.IO;
using UnityEngine;

namespace RobAndRepeat
{
    public static class SaveMigrator
    {
        public const string LegacyKey = "RobAndRepeat.Inventory.v1";

        // Frozen PlayerPrefs layout. Do not deserialize legacy JSON into today's runtime types.
#pragma warning disable CS0649
        [Serializable] sealed class LegacyBag { public int slot, cash; }
        [Serializable] sealed class LegacyGrid { public RectInt[] slots; public bool large; public LegacyBag[] duffles; }
        [Serializable] sealed class LegacyInventory { public LegacyGrid pack, stash; public bool spareIssued; }
#pragma warning restore CS0649

        static Backpack ConvertGrid(LegacyGrid grid, bool stash)
        {
            if (grid?.slots == null || grid.duffles == null || grid.large != stash)
                throw new InvalidDataException("Missing inventory grid");
            var result = stash ? Backpack.Stash() : new Backpack();
            if (grid.slots.Length > (stash?result.Width * result.Height:36) / 2) throw new InvalidDataException("Oversize grid");
            var items = new ItemInstance[grid.slots.Length];
            foreach (var bag in grid.duffles)
            {
                if (bag == null || bag.slot < 0 || bag.slot >= items.Length || items[bag.slot] != null ||
                    bag.cash < 0 || bag.cash > Backpack.DuffleCapacity || bag.cash % Backpack.StackValue != 0)
                    throw new InvalidDataException("Invalid legacy duffle");
                items[bag.slot] = ItemInstance.Duffle(bag.cash);
            }
            for (int i=0;i<items.Length;i++)
                result.Import(grid.slots[i],items[i] ?? ItemInstance.Create(ItemDefinition.Cash));
            return result;
        }

        internal static void ResizePack(GameSaveData data)
        {
            if(data==null)return;
            data.recoveredGear??=new();
            var old=data.inventory?.pack;
            if(old==null || !SaveValidator.Valid(data,legacyPack:true))return;
            bool Outside(RectInt r)=>r.xMax>Backpack.Columns || r.yMax>Backpack.Rows;
            var current=new Backpack();
            for(int i=0;i<old.Count;i++)
                if(!Outside(old[i]))current.Import(old[i],old.ItemAt(i));
            if(current.Count==old.Count)return;
            for(int i=0;i<old.Count;i++)
            {
                if(!Outside(old[i]))continue;
                var item=old.ItemAt(i);
                if(!current.PlaceIntact(item) && !data.inventory.stash.PlaceIntact(item))
                    data.recoveredGear.Add(item);
            }
            data.inventory.pack=current;
        }

        public static GameSaveData FromLegacy(string json)
        {
            var old = JsonUtility.FromJson<LegacyInventory>(json);
            if (old == null) throw new InvalidDataException("Missing legacy data");
            var data = GameSaveData.NewCareer();
            data.inventory.pack = ConvertGrid(old.pack,false);
            data.inventory.stash = ConvertGrid(old.stash,true);
            data.spareIssued = old.spareIssued;
            ResizePack(data);
            if (!SaveValidator.Valid(data)) throw new InvalidDataException("Invalid legacy inventory");
            data.IssueSpare();
            return data;
        }
    }
}
