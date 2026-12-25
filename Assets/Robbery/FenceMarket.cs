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
                var lot=Collect(stash,jewel.id);
                if(lot.Count==0) continue;
                Pieces+=lot.Count;
                if(preferred==lot.Kind) Index=lots.Count;
                lots.Add(lot);
            }
            foreach(var goods in Merchandise.All.items)
            {
                if(goods.price<=0)continue;
                var lot=Collect(stash,goods.id);
                if(lot.Count==0)continue;
                Pieces+=lot.Count;
                lots.Add(lot);
            }
            staged=new int[lots.Count];
            if(Pieces>0) Select(Index,1);
        }

        internal static Lot Collect(Backpack stash,string kind)
        {
            var lot=new Lot(kind);
            // Match the removal order below, freeing loose cells before opening bags.
            for(int i=stash.Count-1;i>=0;i--)
            {
                var item=stash.ItemAt(i);
                if(item.definitionId!=kind) continue;
                for(int j=0;j<item.Quantity;j++) lot.Pieces.Add((i,-1,item.Goods?.price??item.JewelryValue/item.Quantity));
            }
            for(int i=stash.Count-1;i>=0;i--)
            {
                var item=stash.ItemAt(i);
                if(!item.IsJewelBag) continue;
                for(int j=item.cashIds.Count-1;j>=0;j--)
                {
                    var entry=item.EntryAt(j);
                    if(entry.kind==kind) lot.Pieces.Add((i,j,entry.value));
                }
            }
            return lot;
        }

        internal static int Remove(Backpack copy,Lot lot,int quantity)
        {
            int value=0;
            // Remove bag entries before deleting loose cells so stash indices stay valid.
            // Within either group the quote already runs from highest index to lowest.
            for(int i=0;i<quantity;i++)
            {
                var piece=lot.Pieces[i];
                value+=piece.value;
                if(piece.entry>=0) copy.ItemAt(piece.slot).RemoveEntry(piece.entry);
            }
            for(int i=0;i<quantity;i++)
            {
                var piece=lot.Pieces[i];
                if(piece.entry>=0) break;
                var item=copy.ItemAt(piece.slot);
                if(item.Quantity==1) copy.Discard(piece.slot);
                else item.extraIds.RemoveAt(item.extraIds.Count-1);
            }
            return value;
        }

        internal void Select(int index,int quantity=1)
        {
            if(index<0 || index>=lots.Count || quantity<1 || quantity>lots[index].Count)
                throw new ArgumentOutOfRangeException();
            Index=index;
            Quantity=quantity;
            var copy=JsonUtility.FromJson<Backpack>(snapshot);
            Value=Remove(copy,Selected,quantity);
            Payout=(int)(((long)Value*Rate+50)/100);
            paid=copy.ReceivePayout(Payout) ? copy : null;
        }

        readonly int[] staged;
        internal int Staged(int i)=>staged[i];
        internal bool Confirming;
        internal int Total {get;private set;}
        internal int Units {get;private set;}
        internal int JewelSales {get;private set;}
        internal bool LastRing {get;private set;}
        Backpack sale;
        internal bool Fits=>sale!=null;
        internal void Stage(int i,int delta)
        {
            if(Confirming)return;
            staged[i]=Mathf.Clamp(staged[i]+delta,0,lots[i].Count);
            int baseValue=0,jewels=0;
            Units=0;
            LastRing=false;
            var copy=JsonUtility.FromJson<Backpack>(snapshot);
            for(int j=0;j<lots.Count;j++)
            {
                if(staged[j]==0)continue;
                var kind=lots[j].Kind;
                // Recollect after each removal because both slot and bag indices can shift.
                int value=Remove(copy,Collect(copy,kind),staged[j]);
                baseValue+=value;
                if(Jewelry.Price(kind)>0)jewels+=value;
                if(kind==Barter.Ring && staged[j]==lots[j].Count)LastRing=true;
                Units+=staged[j];
            }
            Total=(baseValue*Rate+50)/100;
            JewelSales=(jewels*Rate+50)/100;
            sale=Units>0 && copy.ReceivePayout(Total)?copy:null;
        }
        internal bool Commit(GameSaveData data)
        {
            if(!Confirming||sale==null||(data.fenceRate==0?100:data.fenceRate)!=Rate||
                JsonUtility.ToJson(data.inventory.stash)!=snapshot)return false;
            data.inventory.stash=sale;
            data.progress.sales+=Total;
            data.progress.statistics.Record("fence",Total);
            data.progress.jewelrySales+=JewelSales;
            if(data.progress.jewelrySales>=Contract.Get(Objective.Business).threshold)data.progress.Award(Objective.Business);
            sale=null;
            return true;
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
