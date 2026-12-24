using UnityEngine;

namespace RobAndRepeat
{
    // Pockets are a job-owned grid. Opening one never rolls new items.
    internal sealed class Pockets
    {
        internal readonly Backpack Grid=Backpack.Pockets();
        internal readonly string Owner;
        internal CashierRagdoll Body;
        internal readonly string Title;
        internal Pockets(string owner,string title="POCKETS") { Owner=owner;Title=title; }
        internal void Give(string definition) => Grid.Receive(ItemInstance.Create(definition));
    }

    public sealed partial class Store
    {
        internal sealed partial class Witness
        {
            internal Pockets Inventory;
            internal bool Down => Activity is WitnessActivity.Surrendered or WitnessActivity.Sheltering or WitnessActivity.Restrained;
        }
        internal sealed partial class Officer
        {
            internal Pockets Inventory;
        }

        void StockPockets()
        {
            var rng=cast;
            int staff=0;
            foreach (var w in Witnesses)
            {
                if (w.Mind.Staff) staff++;
                w.Inventory=new Pockets(w.Mind.Staff ? "EMPLOYEE" : "CUSTOMER");
                w.Inventory.Give(rng.Next(2)==0 ? ItemDefinition.Change : ItemDefinition.Cash);
                if (!w.Mind.Staff && rng.Next(4)==0) w.Inventory.Give(ItemDefinition.Lockpick);
            }
            if (!Royale || staff==0) return;
            int key=rng.Next(staff), card=rng.Next(staff), index=0;
            foreach (var w in Witnesses)
            {
                if (!w.Mind.Staff) continue;
                if (index==key) w.Inventory.Give(ItemDefinition.StaffKey);
                if (index==card) w.Inventory.Give(ItemDefinition.StaffCard);
                index++;
            }
        }

        // Use the same mesh tests as melee for bodies on the ignore-raycast layer.
        internal Pockets FallenPockets(Ray ray,float limit)
        {
            Pockets result=null;
            foreach (var w in Witnesses)
                if (!w.Gone && w.Health.Incapacitated && w.Pivot.gameObject.activeInHierarchy &&
                    NearestPart(w.Parts,ray,ref limit,out _)) result=w.Inventory;
            void Check(Officer cop)
            {
                if (cop.Health.Incapacitated && cop.Pivot && cop.Pivot.gameObject.activeInHierarchy &&
                    NearestPart(cop.Parts,ray,ref limit,out _)) result=cop.Inventory;
            }
            foreach (var cop in Responders) Check(cop);
            foreach (var cop in fallen) Check(cop);
            return result;
        }

        internal static bool CanPickpocket(Witness w,Vector3 eyes)
        {
            if (w.Gone || w.Health.Incapacitated || w.Activity!=WitnessActivity.None || w.Call.Panicked) return false;
            var direction=Floor(eyes-w.Pivot.position);
            return ActorHealth.FromBehind(-w.Pivot.forward,direction) && !w.Sees(eyes);
        }

        internal Pockets PatrolPockets(Collider collider,Vector3 eyes)
        {
            var cop=OfficerAt(collider);
            if (cop==null || !cop.Ready || cop.Vision.Confirmed ||
                !ActorHealth.FromBehind(cop.Pivot.forward,eyes-cop.Pivot.position) ||
                ActorVision.CanSee(cop.Eyes,cop.Head.forward,eyes,cop.Body)) return null;
            return cop.Inventory;
        }

        internal void NoticeTheft(Vector3 eyes) => WitnessEvent(eyes);
    }

    public sealed partial class Robbery
    {
        Pockets pocketTarget;
        bool stealing;

        bool CheckPockets(Ray ray,RaycastHit hit,Store.Witness target,Pockets fallen,bool interact)
        {
            pocketTarget=null;
            stealing=false;
            if (!hasFocus) return false;
            pocketTarget=fallen;
            if (pocketTarget==null && target!=null && hit.collider==target.Body && hit.distance<=2f)
            {
                stealing=hit.distance<=1.45f && Store.CanPickpocket(target,ray.origin);
                if (stealing || target.Down) pocketTarget=target.Inventory;
            }
            if (pocketTarget==null && target==null && hit.collider && hit.distance<=1.45f)
            {
                pocketTarget=store.PatrolPockets(hit.collider,ray.origin);
                stealing=pocketTarget!=null;
            }
            if (pocketTarget==null) return false;
            canThreaten=canCompliment=false;
            if (!interact || tieElapsed>0) return false;
            if(stealing && facts!=null)
                for(int i=0;i<pocketTarget.Grid.Count;i++) facts.lifted.Add(pocketTarget.Grid.ItemAt(i).uuid);
            store.NoticeTheft(ray.origin);
            facts?.TagPockets(pocketTarget.Grid,store.AtBank ? district : store);
            stash.ShowPockets(bag,pocketTarget);
            SetMode(ScreenMode.Stash);
            return true;
        }
    }
}
