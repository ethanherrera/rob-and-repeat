using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // One rate per job. Quotes cover only the selected kind and quantity.
    internal sealed class FenceMarket
    {
        internal sealed class Lot
        {
            internal readonly string Kind;
            internal readonly List<(int slot,int entry,int value)> Pieces=new();
            internal int Count=>Pieces.Count;
            internal int FirstValue=>Pieces[0].value;
            internal Lot(string kind) => Kind=kind;
        }

        readonly string snapshot;
        readonly List<Lot> lots=new();
        internal IReadOnlyList<Lot> Lots=>lots;
        internal readonly int Rate, Pieces;
        internal int Index { get; private set; }
        internal Lot Selected=>lots.Count==0 ? null : lots[Index];
        internal int Quantity { get; private set; }
        internal int Value { get; private set; }
        internal int Payout { get; private set; }
        internal bool Available=>paid!=null;
        Backpack paid;

        internal static int Roll(System.Random random) =>
            70+random.Next(21)+random.Next(21)+random.Next(21);

        public FenceMarket(GameSaveData data,string preferred=null)
        {
            var stash=data.inventory.stash;
            snapshot=JsonUtility.ToJson(stash);
            Rate=data.fenceRate==0 ? 100 : data.fenceRate;
            foreach(var jewel in Jewelry.All)
            {
                var lot=new Lot(jewel.id);
                // Match the removal order below, freeing loose cells before opening bags.
                for(int i=stash.Count-1;i>=0;i--)
                {
                    var item=stash.ItemAt(i);
                    if(item.definitionId!=jewel.id) continue;
                    for(int j=0;j<item.Quantity;j++) lot.Pieces.Add((i,-1,item.JewelryValue/item.Quantity));
                }
                for(int i=stash.Count-1;i>=0;i--)
                {
                    var item=stash.ItemAt(i);
                    if(!item.IsJewelBag) continue;
                    for(int j=item.cashIds.Count-1;j>=0;j--)
                    {
                        var entry=item.EntryAt(j);
                        if(entry.kind==jewel.id) lot.Pieces.Add((i,j,entry.value));
                    }
                }
                if(lot.Count==0) continue;
                Pieces+=lot.Count;
                if(preferred==lot.Kind) Index=lots.Count;
                lots.Add(lot);
            }
            if(Pieces>0) Select(Index,1);
        }

        internal void Select(int index,int quantity=1)
        {
            if(index<0 || index>=lots.Count || quantity<1 || quantity>lots[index].Count)
                throw new ArgumentOutOfRangeException();
            Index=index;
            Quantity=quantity;
            Value=0;
            var copy=JsonUtility.FromJson<Backpack>(snapshot);
            // Remove bag entries before deleting loose cells so stash indices stay valid.
            // Within either group the quote already runs from highest index to lowest.
            for(int i=0;i<quantity;i++)
            {
                var piece=Selected.Pieces[i];
                Value+=piece.value;
                if(piece.entry>=0) copy.ItemAt(piece.slot).RemoveEntry(piece.entry);
            }
            for(int i=0;i<quantity;i++)
            {
                var piece=Selected.Pieces[i];
                if(piece.entry>=0) break;
                var item=copy.ItemAt(piece.slot);
                if(item.Quantity==1) copy.Discard(piece.slot);
                else item.extraIds.RemoveAt(item.extraIds.Count-1);
            }
            Payout=(int)(((long)Value*Rate+50)/100);
            paid=copy.ReceivePayout(Payout) ? copy : null;
        }

        internal bool Sell(GameSaveData data)
        {
            if(!Available || (data.fenceRate==0 ? 100 : data.fenceRate)!=Rate ||
                JsonUtility.ToJson(data.inventory.stash)!=snapshot) return false;
            data.inventory.stash=paid;
            paid=null;
            return true;
        }
    }
}
