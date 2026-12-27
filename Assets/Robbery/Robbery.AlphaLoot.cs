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
            internal readonly string TakePrompt;
            internal ItemInstance Item;
            internal Transform Model,Packing;
            internal bool Released;

            internal AlphaStock(AlphaJob.Gate gate,ItemInstance item=null)
            {
                Gate=gate;
                Item=item;
                if (item==null) return;
                string label=item.IsCash ? "cash" : (item.IsTool ? item.ToolName : item.UnitName).ToLowerInvariant();
                TakePrompt="Hold to take "+label+" or tap to close";
            }
        }

        readonly Dictionary<AlphaLevel.Mechanism,AlphaStock> alphaStock=new();
        AlphaLevel.Mechanism alphaTaking;
        float alphaTakeTime;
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
                if (!item.IsCash && !item.IsJewelry && !item.IsTool)
                    throw new System.InvalidOperationException(alphaJob.id+" unknown cache item "+item.definitionId);
                var stock=new AlphaStock(cache,item) { Released=action.Open };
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
            CancelAlphaTake();
        }

        void CancelAlphaTake()
        {
            alphaTaking=null;
            alphaTakeTime=0;
        }

        static string AlphaRequirement(string id) => id switch
        {
            ItemDefinition.StaffKey => "Needs staff key",
            ItemDefinition.StaffCard => "Needs staff keycard",
            _ => "Needs reserve cutters"
        };

        internal void TickAlphaLoot(AlphaLevel.Mechanism action,float dt,bool pressed,bool held)
        {
            CheckAlphaClosures();
            if (action!=alphaTaking || action==null || action.Moving || !action.Open) CancelAlphaTake();
            if (action==null) return;
            if (action.Moving)
            {
                if (action.NeedsSpace) AlphaHint("Step back",enabled:false);
                return;
            }

            var stock=AlphaContents(action);
            if (action.Open && stock?.Item!=null)
            {
                TakeAlphaItem(action,stock,dt,pressed,held);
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
        }

        void TakeAlphaItem(AlphaLevel.Mechanism action,AlphaStock stock,float dt,bool pressed,bool held)
        {
            // A fresh press must start on this open container. Holding through
            // an opening, crossing another drawer or returning from a menu cannot take.
            if (pressed) { alphaTaking=action; alphaTakeTime=0; }
            bool active=alphaTaking==action;
            AlphaHint(action.NeedsSpace ? "Step back" : stock.TakePrompt,danger:true,
                progress:active ? alphaTakeTime/LootDuration : 0);
            if (!active) return;
            if (!held)
            {
                if (alphaTakeTime<.18f && action.Toggle(player)) alphaClosing.Add(action);
                CancelAlphaTake();
                return;
            }
            if (!CashReady(ref alphaTakeTime,LootDuration,dt,pressed,held)) return;
            CancelAlphaTake();
            var item=stock.Item;
            if (!bag.Receive(item))
            {
                Notify("No space in inventory");
                return;
            }
            stock.Item=null;
            warning=0;
            RemoveAlphaItem(stock);
            SpatialSound.PlayAt(ItemSounds.Resolve(item.definitionId,ItemAction.Collect),action.at);
            bool legal=alphaRoutes?.Legal?.Invoke(action)==true;
            alphaRoutes?.Took(action,item);
            if (!legal) AlphaReport(player.transform.position,"Theft");
        }
    }
}
#endif
