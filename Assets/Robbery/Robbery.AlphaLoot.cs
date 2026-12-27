using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Keep the frozen layout and the serialized job reusable. Stock, released
        // latches and the bank-style cutter kit belong to this visit only.
        internal sealed class AlphaStock
        {
            internal readonly AlphaJob.Gate Gate;
            internal readonly Pockets Container;
            internal readonly string SearchPrompt;
            internal bool WarnOnSearch => Container?.WarnOnSearch==true;
            internal ItemInstance Item => Container?.Grid.Count>0 ? Container.Grid.ItemAt(0) : null;
            internal Transform Model,Packing;
            internal bool Released;

            internal AlphaStock(AlphaJob.Gate gate) => Gate=gate;

            internal AlphaStock(AlphaJob.Cache cache,ItemInstance item,string label,string location)
                : this(cache)
            {
                // Long fixture names share the shop's existing caption and title lines.
                var title=label.ToUpperInvariant();
                int split=title.Length>13 ? title.LastIndexOf(' ') : -1;
                Container=new Pockets(split<0 ? location : title.Substring(0,split),
                    title.Substring(split+1),ContainerAccess.PrivateStorage);
                if (!Container.Grid.Receive(item))
                    throw new System.InvalidOperationException(label+" cannot hold "+item.definitionId);
                SearchPrompt="Search "+label;
            }
        }

        readonly Dictionary<AlphaLevel.Mechanism,AlphaStock> alphaStock=new();
        AlphaLevel.Mechanism alphaOpening,alphaBrowsing;
        bool alphaKitSpent;
        internal int AlphaPotential { get; private set; }

        internal AlphaStock AlphaContents(AlphaLevel.Mechanism action) =>
            alphaStock.TryGetValue(action,out var stock) ? stock : null;

        internal bool AlphaHas(string id) => string.IsNullOrEmpty(id) ||
            id==ItemDefinition.Cutters && alphaKitSpent ||
            bag.SmallestStack(id)>=0 || pockets.SmallestStack(id)>=0;

        internal bool SpendAlphaCutters()
        {
            if (!alphaKitSpent)
                alphaKitSpent=bag.UseTool(bag.SmallestStack(ItemDefinition.Cutters)) ||
                    pockets.UseTool(pockets.SmallestStack(ItemDefinition.Cutters));
            return alphaKitSpent;
        }

        void StartAlphaLoot()
        {
            StopAlphaLoot();
            var random=new System.Random(alphaSeed ^ 0x4C54);
            foreach (var gate in alphaJob.gates)
            {
                var action=alpha.actions[gate.action];
                alphaStock.Add(action,new AlphaStock(gate) { Released=action.Open });
            }
            foreach (var cache in alphaJob.caches)
            {
                var action=alpha.actions[cache.action];
                var item=ItemInstance.Create(cache.pool[random.Next(cache.pool.Length)]);
                var stock=new AlphaStock(cache,item,action.label,AlphaLevel.Maps[alphaSelection].title) { Released=action.Open };
                alphaStock.Add(action,stock);
                facts?.TagPockets(stock.Container.Grid,store);
                AlphaPotential+=item.Worth;
                if (action.Open || cache.glass) ShowAlphaItem(action,stock);
                if (cache.glass && store)
                    store.RegisterDisplay(action.parts[0].Solid,action.Cover,(point,contact)=>OpenDisplay(action,point,contact));
            }
        }

        void StopAlphaLoot()
        {
            foreach (var stock in alphaStock.Values)
            {
                RemoveAlphaItem(stock);
                if (stock.Packing) Destroy(stock.Packing.gameObject);
            }
            alphaStock.Clear();
            ClearAlphaModels();
            AlphaPotential=0;
            alphaKitSpent=false;
            alphaOpening=alphaBrowsing=null;
        }

        void OpenDisplay(AlphaLevel.Mechanism action,Vector3 point,bool contact)
        {
            action.BreakCover();
            alphaStock[action].Released=true;
            AlphaReport(point,alarm:contact);
        }

        internal void TickAlphaLoot(AlphaLevel.Mechanism action,bool pressed,bool hostile=false)
        {
            CheckAlphaClosures();
            if (alphaBrowsing!=null || AdvanceAlphaStorage()) return;
            if (action==null || action.Moving) return;

            var stock=AlphaContents(action);
            if (stock?.Gate is AlphaJob.Cache {glass:true} && !action.Open)
            {
                AlphaHint(Store.SmashPrompt,"F",true);
                if (!hostile) return;
                if (!Physics.Raycast(transform.position,transform.forward,out var hit,2f,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || !action.Owns(hit.collider)) return;
                if (store) store.BreakGlass(hit,transform.forward);
                else OpenDisplay(action,hit.point,true); // isolated fixture without an encounter
                return;
            }
            if (action.Open && stock?.Container!=null)
            {
                AlphaHint(stock.SearchPrompt,danger:stock.WarnOnSearch);
                if (pressed)
                {
                    AlphaReport(player.transform.position);
                    BrowseAlphaStorage(action,stock);
                }
                return;
            }

            string need=stock!=null && !stock.Released ? stock.Gate.requires : null;
            bool alarm=!action.Open && stock!=null && stock.Gate.alarm && !AlphaBypassed;
            bool ready=AlphaHas(need);
            string prompt=need is ItemDefinition.StaffKey or ItemDefinition.StaffCard
                ? AccessPrompt(need,ready)
                : ready ? action.Prompt : "Needs reserve cutters";
            bool restricted=stock!=null && !string.IsNullOrEmpty(stock.Gate.requires);
            AlphaHint(prompt,danger:alarm || stock?.WarnOnSearch==true || restricted && !action.Open,enabled:ready);
            if (!ready) return;
            // Only an accepted opening spends a tool or triggers a contact.
            if (!pressed || !action.Toggle(player) || !action.Open || stock==null) return;
            if (!string.IsNullOrEmpty(need))
            {
                if (need==ItemDefinition.Cutters) SpendAlphaCutters();
                SpatialSound.PlayAt(need==ItemDefinition.Cutters ? Cue.SecurityBypass :
                    ItemSounds.Resolve(need,ItemAction.Use),action.at);
            }
            stock.Released=true;
            if (stock.Item!=null) ShowAlphaItem(action,stock);
            if (alarm || restricted || stock.Container?.IllegalSearch==true)
                AlphaReport(alarm ? action.at : player.transform.position,alarm:alarm);
            if (stock.Container!=null) alphaOpening=action;
        }

        // The first press opens the physical fixture. Finish its sweep before
        // pausing the world, even if the moving lid crosses the focus ray.
        bool AdvanceAlphaStorage()
        {
            var action=alphaOpening;
            if (action==null) return false;
            if (action.Moving) return true;
            alphaOpening=null;
            if (!action.Open) return false;
            BrowseAlphaStorage(action,alphaStock[action]);
            return true;
        }

        void BrowseAlphaStorage(AlphaLevel.Mechanism action,AlphaStock stock)
        {
            alphaBrowsing=action;
            // Opening the fixture is the offense. Moving stock is not a second one.
            OpenSearch(stock.Container);
        }

        void CloseAlphaStorage()
        {
            var action=alphaBrowsing;
            alphaBrowsing=null;
            if (action==null || !action.Open) return;
            var stock=alphaStock[action];
            if (stock.Item==null) RemoveAlphaItem(stock);
            if (stock.Released && stock.Gate is not AlphaJob.Cache {glass:true} && action.Toggle(player))
                alphaClosing.Add(action);
        }
    }
}
