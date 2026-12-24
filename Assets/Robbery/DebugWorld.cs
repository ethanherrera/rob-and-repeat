#if UNITY_EDITOR || DEBUG
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        void Quiet()
        {
            if(debug.Silent && store) SetHeat(0);
        }
        string SetHeat(int level)
        {
            var target=Shop;
            if(level>0 && (debug.NoHeat || debug.Silent)) throw new ArgumentException("Enable wanted and detection first");
            target.DebugHeat((Crime)level);
            return "Heat "+level;
        }
        string Preset(string name)
        {
            if(name is not ("normal" or "explore" or "stealth" or "combat" or "robbery")) throw new ArgumentException("See help preset");
            if(name=="combat") _=Shop;
            if(debug.Fly) Flight(false);
            DebugSettings.Current=debug=new DebugSettings();
            if(store) { SetHeat(0);store.DismissCops(); }
            debug.NoCops=name is "explore" or "stealth" or "robbery";
            debug.NoAlerts=debug.Stamina=debug.Bypass=name=="explore";
            debug.Tools=name=="robbery";
            if(debug.Tools)
            {
                if(bag.PickCount==0) Give("lockpick");
                if(bag.ZipTieIndex<0) Give("ziptie");
                if(bag.PickCount==0 || bag.ZipTieIndex<0) return "Robbery active   Make space for tools and reapply";
            }
            if(name=="combat") { debug.God=debug.Ammo=true; SetHeat(5); }
            return name+" active";
        }
        static readonly (string name,string id)[] Grants={
            ("lockpick",ItemDefinition.Lockpick),("ziptie",ItemDefinition.ZipTie),
            ("key",ItemDefinition.StaffKey),("card",ItemDefinition.StaffCard),
            ("magazine",ItemDefinition.Magazine),("bullet",ItemDefinition.Bullet),
            ("ibuprofen",ItemDefinition.Ibuprofen),("adrenaline",ItemDefinition.Adrenaline),
            ("duffle",ItemDefinition.Duffle)
        };
        static System.Collections.Generic.IEnumerable<(string name,string id)> GrantCatalog()
        {
            foreach(var grant in Grants) yield return grant;
            yield return ("cutters",ItemDefinition.Cutters);
            yield return ("adrenaline shot",ItemDefinition.Adrenaline);
            yield return ("pistol bullets",ItemDefinition.Bullet);
            yield return ("cash 50",ItemDefinition.Change);
            yield return ("cash 100",ItemDefinition.Cash);
            foreach(var spec in BagCatalog.All) yield return (spec.title,spec.id);
            foreach(var piece in Jewelry.All) yield return (piece.title,piece.id);
        }

        static string ItemKey(string value)=>value.Replace('_',' ').ToLowerInvariant();

        string ListItems(string filter)
        {
            int count=0;
            foreach(var entry in GrantCatalog())
            {
                if(!ItemKey(entry.name+" "+entry.id).Contains(ItemKey(filter))) continue;
                LogLine(entry.name+"    "+entry.id);
                count++;
            }
            return count+" matches   Page Up / Down to scroll";
        }

        static string ResolveGrant(string name)
        {
            string key=ItemKey(name);
            foreach(var entry in GrantCatalog())
                if(ItemKey(entry.id)==key || ItemKey(entry.name)==key) return entry.id;
            return null;
        }

        string Give(string args)
        {
            if(args=="all")
            {
                int received=0;
                foreach(var grant in Grants) if(bag.Receive(ItemInstance.Create(grant.id))) received++;
                if(bag.ReceivePayout(100)) received++;
                return $"Received {received}/{Grants.Length+1} item types";
            }
            // Cash uses a dollar amount. An explicit cash_50 or cash_100 ID uses a piece count.
            if(args=="cash" || args.StartsWith("cash ",StringComparison.Ordinal))
            {
                int requested=args=="cash"?100:CountArg(args.Substring(5),1,100000);
                if(requested%50!=0) throw new ArgumentException("Use multiples of $50");
                return bag.ReceivePayout(requested)?"Received $"+requested:"Backpack full   Kept what fit";
            }
            // Match the entire name first so names ending in numbers still work.
            string item=args;
            var id=ResolveGrant(item);
            int quantity=1;
            int split=args.LastIndexOf(' ');
            if(id==null && split>=0)
            {
                item=args.Substring(0,split);
                id=ResolveGrant(item);
                if(id!=null) quantity=CountArg(args.Substring(split+1),1,100000);
            }
            if(item=="gold") throw new ArgumentException("Gold has no inventory item yet");
            if(id==null) throw new ArgumentException("Unknown item   Try items");
            int amount=0;
            while(amount<quantity && bag.Receive(ItemInstance.Create(id))) amount++;
            return $"Received {amount}/{quantity} {item}";
        }

        string Flight(bool enable)
        {
            if(enable==debug.Fly) return State(enable);
            if(enable)
            {
                if(dragBody) throw new ArgumentException("Release the body first");
                landing=player.transform.position;
                player.enabled=false;
            }
            else
            {
                var pos=player.transform.position;
                if(Physics.Raycast(pos+Vector3.up*.25f,Vector3.down,out var hit,20f,~0,QueryTriggerInteraction.Ignore)
                    && hit.normal.y>.8f && !Physics.CheckCapsule(hit.point+Vector3.up*(player.radius+.03f),
                    hit.point+Vector3.up*(player.height-player.radius+.03f),player.radius,~0,QueryTriggerInteraction.Ignore))
                    landing=hit.point+Vector3.up*.02f;
                player.transform.position=landing;
                player.enabled=true;
                RefreshDistrict();
            }
            return State(debug.Fly=enable);
        }
        void Fly(Keyboard key,Vector3 move)
        {
            float up=(key.spaceKey.isPressed?1:0)-(key.ctrlKey.isPressed?1:0);
            var offset=transform.TransformDirection(move)+Vector3.up*up;
            player.transform.position+=Vector3.ClampMagnitude(offset,1)*7*debug.Speed*Time.deltaTime;
        }
        string Teleport(string name)
        {
            if(!district) throw new ArgumentException("Enter San Rosario first");
            if(dragBody) throw new ArgumentException("Release the body first");
            if(debug.Fly) Flight(false);
            var destination=district.DebugPoint(name,out float angle);
            player.enabled=false;
            player.transform.position=destination+Vector3.up*.1f;
            yaw=angle;pitch=0;
            RefreshDistrict();
            player.transform.rotation=Quaternion.Euler(0,yaw,0);
            ApplyAim();
            player.enabled=true;
            Physics.SyncTransforms();
            return "Arrived at "+name;
        }
    }

    internal sealed partial class MissionBend
    {
        internal Vector3 DebugPoint(string name,out float angle)
        {
            angle=180-Heading(0);
            if(name=="bank") return WorldPoint(BankEntrance+Vector3.forward*2);
            if(name=="vault") return WorldPoint(BankEntrance+new Vector3(7.25f,0,-25.5f));
            var site=sites[name switch { "corner"=>0,"market"=>1,"jewelry"=>2,_=>throw new ArgumentException("See help tp") }];
            angle=site.eulerAngles.y;
            return site.TransformPoint(Vector3.back*6.8f);
        }
    }

    public sealed partial class PoliceDispatch
    {
        internal void DebugClear()
        {
            Incidents.Resolve();
            Heat=Peak=Crime.None;
            Requested=losses=0;
            Remaining=unseen=0;
            Cooling=Replacement=Pursued=false;
        }
    }

    public sealed partial class Store
    {
        internal void DebugUnlock()
        {
            doorLock?.UnlockWithCredential();
            safeLock?.UnlockWithCredential();
            foreach(var door in doors) door.Puzzle?.UnlockWithCredential();
        }
        internal void DismissCops()
        {
            StopTaser();
            for(int i=0;i<patrol.Length;i++)
            {
                Arrest.Interrupt(i);
                var cop=patrol[i];
                if(cop.Pivot.gameObject.activeSelf && !cop.Health.Incapacitated) cop.EndPursuit();
            }
        }
        internal void DebugHeat(Crime level)
        {
            var peak=Dispatch.Peak;
            Dispatch.DebugClear();
            foreach(var shop in GetComponents<Store>())
            {
                shop.StopDial();shop.StopTaser();shop.StopAlarm();
                shop.CancelGuardReport();shop.alarmRemaining=0;shop.alarmTriggered=false;
                if(shop.Security!=null)
                {
                    Arrest.Interrupt(SecuritySlot);
                    if(shop.Security.Ready) shop.Security.StandDown();
                }
                foreach(var w in shop.Witnesses) { if (w.Fighting) w.EndFight(); w.Call.Acknowledge(Crime.Lockdown); w.Vision.ResetSight(); }
            }
            if(CityShop) city.EndIncident(peak);
            else EndCityIncident(peak);
            for(int i=0;i<patrol.Length;i++)
            {
                Arrest.Interrupt(i);
                if(patrol[i].Ready) patrol[i].StandDown();
            }
            if(level!=Crime.None) ReportCrime(level);
        }
        internal sealed partial class Witness
        {
            internal Vector3[] DebugRoute=>route;
            internal Vector3 DebugGoal=>route==null?Pivot.position:Floor(route[stop]);
        }

        internal string DebugResistance(WeaponType type)
        {
            Witness selected=null;
            float closest=float.PositiveInfinity;
            foreach(var w in Witnesses)
            {
                if (w.Resistance!=null || w.Health.Incapacitated || w.Activity!=WitnessActivity.None ||
                    w.Call.Panicked || w.BeingTied) continue;
                float distance=(w.Head.position-transform.position).sqrMagnitude;
                if (distance>=closest) continue;
                selected=w;
                closest=distance;
            }
            if (selected==null) throw new ArgumentException("No calm civilian available");
            selected.AssignResistance(type);
            return selected.Pivot.name+" ready ("+type+"). Trigger an alert in sight.";
        }

        internal string DebugSpawn(bool cops,int count)
        {
            int made=0;
            Physics.SyncTransforms();
            if(cops)
            {
                for(int i=0;i<patrol.Length && made<count;i++)
                {
                    var cop=patrol[i];
                    if(cop.Pivot.gameObject.activeSelf || cop.Health.Incapacitated) continue;
                    for(int n=0;n<24;n++)
                    {
                        var p=Floor(transform.position)+Quaternion.Euler(0,15*n,0)*Floor(transform.forward).normalized*(3+n%3);
                        if(Physics.CheckCapsule(p+Vector3.up*.4f,p+Vector3.up*1.55f,.32f,~0,QueryTriggerInteraction.Ignore)) continue;
                        if(CityShop && !city.Routes.Open(city.CityPoint(p))) continue;
                        if(CityShop) SpawnCity(i,p,transform.position);
                        else { cop.Spawn(p,true);cop.EquipPistol(Lethal); }
                        made++;Physics.SyncTransforms();break;
                    }
                }
            }
            else
            {
                int original=sales.routes.Length;
                for(int i=Royale?2:1;i<=original && made<count;i++)
                {
                    var route=Witnesses[i].DebugRoute;
                    for(int j=0;j<route.Length && made<count && Witnesses.Length<16;j++)
                    {
                        var p=Floor(route[j]);
                        if(Physics.CheckCapsule(p+Vector3.up*.42f,p+Vector3.up*1.55f,.34f,~0,QueryTriggerInteraction.Ignore)) continue;
                        var path=new Vector3[route.Length];
                        for(int k=0;k<path.Length;k++) path[k]=route[(j+k)%route.Length];
                        var actor=Instantiate(Resources.Load<GameObject>("CustomerWomanA"),root,false).GetComponent<CashierReactions>();
                        var extra=ApplyPaints(actor.transform);
                        int old=materialsToRelease.Length;
                        Array.Resize(ref materialsToRelease,old+extra.Length);
                        extra.CopyTo(materialsToRelease,old);
                        int index=Witnesses.Length;
                        Array.Resize(ref shoppers,index);
                        Array.Resize(ref Witnesses,index+1);
                        shoppers[index-1]=actor;
                        AddCustomer(index,path);
                        var w=Witnesses[index];
                        w.home=this;w.Inventory=new Pockets("CUSTOMER");w.Inventory.Give(ItemDefinition.Change);
                        made++;Physics.SyncTransforms();
                    }
                }
            }
            return $"Spawned {made}/{count}";
        }
    }
}
#endif
