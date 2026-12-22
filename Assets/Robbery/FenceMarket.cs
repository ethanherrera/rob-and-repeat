using System;
using UnityEngine;

namespace RobAndRepeat
{
    // One offer for the entire stash, based on actual recovered denominations.
    internal sealed class FenceMarket
    {
        internal readonly int Value,Rate,Payout,Pieces;
        internal readonly bool Fits;
        internal readonly System.Collections.Generic.List<string> Samples=new(3);
        internal bool Available => Pieces>0 && Fits;

        // Three independent rolls put 100 at the peak, with rare tails at 70 and 130.
        internal static int Roll(System.Random random) =>
            70+random.Next(21)+random.Next(21)+random.Next(21);

        public FenceMarket(GameSaveData data)
        {
            var stash=data.inventory.stash;
            Rate=data.fenceRate==0 ? 100 : data.fenceRate;
            void Sample(string kind)
            {
                if(Samples.Count<3 && !Samples.Contains(kind)) Samples.Add(kind);
            }
            for(int i=0;i<stash.Count;i++)
            {
                var item=stash.ItemAt(i);
                Value+=item.JewelryValue;
                if(item.IsJewelry) { Pieces+=item.Quantity; Sample(item.definitionId); }
                if(item.IsJewelBag)
                {
                    Pieces+=item.cashIds.Count;
                    for(int j=0;j<item.cashIds.Count && Samples.Count<3;j++) Sample(item.EntryAt(j).kind);
                }
            }
            Payout=(int)(((long)Value*Rate+50)/100);
            Fits=Pieces>0 && PaidStash(stash,Payout)!=null;
        }

        static Backpack PaidStash(Backpack stash,int payout)
        {
            // The sale may free the very cells needed for payment. Plan the
            // entire exchange on a copy and keep the original on any failure.
            var copy=JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(stash));
            for(int i=copy.Count-1;i>=0;i--)
            {
                var item=copy.ItemAt(i);
                if(item.IsJewelry) copy.Discard(i);
                else if(item.IsJewelBag)
                {
                    item.cashIds.Clear();
                    item.contents?.Clear();
                }
            }
            return copy.ReceivePayout(payout) ? copy : null;
        }

        internal bool Sell(GameSaveData data)
        {
            if(!Available) return false;
            var stash=data.inventory.stash;
            if((data.fenceRate==0 ? 100 : data.fenceRate)!=Rate || stash.LootValue-stash.Value!=Value) return false;
            var paid=PaidStash(stash,Payout);
            if(paid==null) return false;
            data.inventory.stash=paid;
            return true;
        }
    }
}
