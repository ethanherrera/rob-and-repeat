using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    [Serializable]
    internal sealed class Merchandise
    {
        public string id,name;
        public int price,limit;
        [NonSerialized] Texture2D icon;
        internal Texture2D Icon => icon ? icon : icon=Resources.Load<Texture2D>("JobUI/Goods/"+id);
        [Serializable]
        internal sealed class Source
        {
            public string site,fixture;
            public int count;
            public bool restricted,monitored;
            internal ContainerAccess Access => restricted ? ContainerAccess.Restricted :
                monitored ? ContainerAccess.MonitoredStock : ContainerAccess.PublicStock;
            public string guaranteed;
            public int minimum, chance;
            internal bool Stock(System.Random random,int index) =>
                index<minimum || chance==0 || random.Next(100)<chance;
            internal string Roll(System.Random random,int index) =>
                index<minimum ? guaranteed : pool[random.Next(pool.Length)];
            public string[] pool;
        }
        [Serializable] internal sealed class Catalog
        {
            public Merchandise[] items;
            public Source[] sources;
        }
        static Catalog catalog;
        internal static Catalog All=>catalog??=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Loot/Goods").text);
        internal static Merchandise Find(string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            foreach(var row in All.items) if(row.id==id)return row;
            return null;
        }
    }

    public sealed partial class Store
    {
        internal readonly Dictionary<Collider,Pockets> stock=new();
        internal bool looseCounter;
        void StockGoods(GameSession.Job job)
        {
            var random=new System.Random(Guid.NewGuid().GetHashCode());
            var colliders=root.GetComponentsInChildren<BoxCollider>();
            if(Royale)
                foreach(var c in colliders)
                    if(c.name=="Appraisal bench")stock.Add(c,new Pockets("ROYALE","DROP-OFF",ContainerAccess.Delivery));
            foreach(var source in Merchandise.All.sources)
            {
                if(source.site!=job.ToString())continue;
                var racks=new List<Pockets>();
                foreach(var c in colliders)
                {
                    if(c.name!=source.fixture)continue;
                    string title=c.name switch {
                        "Coolers"=>"FRIDGE","Counter"=>"CHECKOUT","Shelves"=>"SHELF",_=>"STORAGE"};
                    var rack=new Pockets(job==GameSession.Job.Market?"8/12 MARKET":Royale?"ROYALE":"CORNER STORE",
                        title,source.Access);
                    stock.Add(c,rack);
                    racks.Add(rack);
                }
                if(racks.Count==0)throw new InvalidOperationException("Missing stock fixture "+source.fixture);
                int first=random.Next(racks.Count);
                for(int i=0;i<source.count;i++)
                {
                    if(!source.Stock(random,i))continue;
                    if(source.fixture=="Counter" && i==0)looseCounter=true;
                    racks[(first+i)%racks.Count].Give(source.Roll(random,i));
                }
            }
        }
    }

    internal sealed partial class MissionBend
    {
        internal void PlaceCounterStock(CharacterController player)
        {
            foreach(var shop in shops)
            foreach(var row in shop.stock)
            {
                if(!shop.looseCounter || row.Key.name!="Counter" || row.Key is not BoxCollider c)continue;
                var grid=row.Value.Grid;
                // Use one unit of the existing roll, keeping the shelf budget unchanged.
                if(grid.Count==0)continue;
                int index=grid.Count-1;
                var item=grid.ItemAt(index);
                if(item.Quantity>1)
                {
                    int last=item.extraIds.Count-1;
                    var loose=ItemInstance.Create(item.definitionId,item.extraIds[last]);
                    item.extraIds.RemoveAt(last);
                    item=loose;
                }
                else grid.Discard(index);
                var top=c.transform.TransformPoint(c.center+new Vector3(c.size.x*.32f,c.size.y*.5f+.042f,0));
                var prop=DroppedItem.PlaceMissionItem(player,item,c.transform,top);
                prop.ShelfStock=true;
                break;
            }
        }
    }

    public sealed partial class Robbery
    {
        ISearchContainer aimedStock;
        void NoticeStockTheft()=>store.NoticeTheft(player.transform.position);
        bool SearchStock(RaycastHit hit,bool pressed)
        {
            if(!hit.collider || hit.distance>2 || !store.stock.TryGetValue(hit.collider,out var stock))return false;
            aimedStock=stock;
            if(aimedStock.Access==ContainerAccess.Delivery)
            {
                if(facts==null || !facts.Open(Objective.Delivery) || facts.delivered){ aimedStock=null;return false; }
                aimedStock.Grid.Delivery=facts;
            }
            else if(hit.collider.name=="StockRack" && store.Market && !store.Royale &&
                facts!=null && facts.Open(Objective.Delivery) && !facts.Issued("parcel"))
            {
                var parcel=ItemInstance.Create("parcel");
                if(aimedStock.Grid.Receive(parcel))facts.Issue(parcel);
            }
            if(aimedStock.Grid.Delivery==null && aimedStock.Grid.Count==0){aimedStock=null;return false;}
            focused=targetingPile=blocked=false;
            elapsed=0;
            store.ReleasePile();
            if(pressed)
            {
                if(aimedStock.IllegalSearch) NoticeStockTheft();
                facts?.TagPockets(aimedStock.Grid,store);
                PlayItem(Cue.OpenContainer);
                stash.ShowPockets(bag,aimedStock,NoticeStockTheft);
                SetMode(ScreenMode.Stash);
            }
            return true;
        }
    }
}
