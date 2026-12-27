#if UNITY_EDITOR || RR_ALPHA_LEVELS
using System;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Bind once per visit. No route is chosen at entry. Each watches the
        // same actors, hands, locks, loot and clock as the rest of the job.
        delegate bool RouteCheck(AlphaLevel.Mechanism action,AlphaStock stock,bool pressed,ref string need);
        sealed class VisitRoutes
        {
            internal Action Start,Stop;
            internal Action<float> Tick;
            internal Func<Ray,bool,bool> Interact;
            internal RouteCheck Allow;
            internal Action<AlphaLevel.Mechanism,AlphaStock> Opened;
            internal Action<AlphaLevel.Mechanism,ItemInstance> Took;
            internal Func<AlphaLevel.Mechanism,bool> Legal;
        }
        VisitRoutes alphaRoutes;

        // Resolve once at visit start. Crew order is not part of the access rules.
        AlphaActor RouteActor(string role)
        {
            foreach (var actor in alphaPeople)
                if (actor.Spec.name==role) return actor;
            throw new InvalidOperationException(alphaJob.id+" missing actor "+role);
        }

        void StartAlphaRoutes()
        {
            alphaRoutes=alphaJob.id switch
            {
                "ship"=>new VisitRoutes
                {
                    Start=StartShipRoutes, Stop=StopShipRoutes, Tick=TickShipRoutes, Interact=TryShipRoute,
                    Allow=AllowShipAction, Opened=ShipOpened, Took=ShipTook
                },
                "museum"=>new VisitRoutes
                {
                    Start=StartMuseumRoutes, Stop=StopMuseumRoutes, Tick=TickMuseumRoutes, Interact=TryMuseumRoute,
                    Allow=AllowMuseumAction, Opened=MuseumOpened, Took=MuseumTook
                },
                "hotel"=>new VisitRoutes
                {
                    Start=StartHotelRoutes, Stop=StopHotelRoutes, Tick=TickHotelRoutes, Interact=TryHotelRoute,
                    Allow=AllowHotelAction, Opened=HotelOpened, Took=HotelTook, Legal=HotelLegalTake
                },
                _=>null
            };
            alphaRoutes?.Start();
        }

        internal static ItemInstance AlphaToken(AlphaActor actor,string id)
        {
            var grid=actor.Inventory.Grid;
            for(int i=0;i<grid.Count;i++)
                if(grid.ItemAt(i).definitionId==id) return grid.ItemAt(i);
            throw new InvalidOperationException(actor.Spec.name+" missing "+id);
        }

        internal static ItemInstance AddAlphaToken(AlphaActor actor,string id)
        {
            var item=ItemInstance.Create(id);
            if(item.UnlocksLocation)
            {
                item.AlphaRestricted=true;
                item.AlphaOwner=actor.Spec.name;
            }
            if(!actor.Inventory.Grid.Receive(item))
                throw new InvalidOperationException(actor.Spec.name+" has no room for "+id);
            return item;
        }

        internal bool HoldingAlphaToken(ItemInstance item) => item!=null &&
            (CarriesToken(bag,item.uuid) || CarriesToken(pockets,item.uuid));

        static bool CarriesToken(Backpack grid,string uuid)
        {
            for(int i=0;i<grid.Count;i++)
            {
                var item=grid.ItemAt(i);
                if(item.uuid==uuid || item.extraIds.Contains(uuid)) return true;
            }
            return false;
        }

        static bool HasStaffAccess(Backpack grid,string id)
        {
            for(int i=0;i<grid.Count;i++)
            {
                var item=grid.ItemAt(i);
                if(item.definitionId==id && !item.AlphaRestricted) return true;
            }
            return false;
        }
    }
}
#endif
