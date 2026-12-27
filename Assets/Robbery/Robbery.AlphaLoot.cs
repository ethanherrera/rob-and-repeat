#if UNITY_EDITOR || RR_ALPHA_LEVELS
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
                    title.Substring(split+1),ContainerAccess.MonitoredStock);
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
            (id is ItemDefinition.StaffKey or ItemDefinition.StaffCard
                ? HasStaffAccess(bag,id) || HasStaffAccess(pockets,id)
                : bag.SmallestStack(id)>=0 || pockets.SmallestStack(id)>=0);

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
                AlphaPotential+=item.Worth;
                if (action.Open) ShowAlphaItem(action,stock);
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

        static string AlphaRequirement(string id) => id switch
        {
            ItemDefinition.StaffKey => "Needs staff key",
            ItemDefinition.StaffCard => "Needs staff keycard",
            _ => "Needs reserve cutters"
        };

        internal void TickAlphaLoot(AlphaLevel.Mechanism action,bool pressed)
        {
            CheckAlphaClosures();
            if (alphaBrowsing!=null || AdvanceAlphaStorage()) return;
            if (action==null) return;
            if (action.Moving)
            {
                if (action.NeedsSpace) AlphaHint("Step back",enabled:false);
                return;
            }

            var stock=AlphaContents(action);
            if (action.Open && stock?.Container!=null)
            {
                AlphaHint(stock.SearchPrompt);
                if (pressed) BrowseAlphaStorage(action,stock);
                return;
            }

            string need=stock!=null && !stock.Released ? stock.Gate.requires : null;
            alphaHintText=null;
            if (!action.Open && stock!=null && !stock.Released && alphaRoutes!=null &&
                !alphaRoutes.Allow(action,stock,pressed,ref need)) return;
            if (!AlphaHas(need))
            {
                AlphaHint(AlphaRequirement(need),enabled:false);
                return;
            }
            bool alarm=!action.Open && stock!=null && stock.Gate.alarm && !AlphaBypassed;
            if (action.NeedsSpace || alphaHintText==null)
                AlphaHint(action.NeedsSpace ? "Step back" : action.Prompt,danger:alarm);
            else alphaDanger|=alarm;
            // Sweep the physical leaves before consuming anything or triggering a sensor.
            if (!pressed || !action.Toggle(player) || !action.Open || stock==null) return;
            if (!string.IsNullOrEmpty(need))
            {
                if (need==ItemDefinition.Cutters) SpendAlphaCutters();
                SpatialSound.PlayAt(need==ItemDefinition.Cutters ? Cue.SecurityBypass :
                    ItemSounds.Resolve(need,ItemAction.Use),action.at);
            }
            stock.Released=true;
            alphaRoutes?.Opened(action,stock);
            if (stock.Item!=null) ShowAlphaItem(action,stock);
            if (alarm) AlphaReport(action.at,"Alarm",true);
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
            var item=stock.Item;
            OpenSearch(stock.Container,()=>
            {
                // The same grid and UUID survive browsing, failed moves and re-entry.
                // StashScreen calls this once on close only when stock left the grid.
                warning=0;
                RemoveAlphaItem(stock);
                bool legal=alphaRoutes?.Legal?.Invoke(action)==true;
                alphaRoutes?.Took(action,item);
                if (!legal) AlphaReport(player.transform.position,"Theft");
            });
        }

        void CloseAlphaStorage()
        {
            var action=alphaBrowsing;
            alphaBrowsing=null;
            // Staff can temporarily open an unreleased safe. They own its close.
            if (action!=null && action.Open && alphaStock[action].Released && action.Toggle(player))
                alphaClosing.Add(action);
        }
    }
}
#endif
