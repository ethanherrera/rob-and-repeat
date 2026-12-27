using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        const float AlphaRearReach=1.45f, AlphaSearchReach=2f;
        AlphaActor alphaBashTarget;

        void StartAlphaPockets()
        {
            // A visit owns one grid per person, including after they fall.
            // Keep this stream independent of the cache rolls.
            var random=new System.Random(alphaSeed ^ 0x4B43);
            foreach(var actor in alphaPeople)
            {
                var spec=actor.Spec;
                var inventory=new Pockets(spec.name);
                // AlphaJob validates that two distinct public staff carry these.
                if (!string.IsNullOrEmpty(spec.credential)) inventory.Give(spec.credential);
                inventory.Give(random.Next(2)==0 ? ItemDefinition.Change : ItemDefinition.Cash);
                if(!spec.guard && random.Next(4)==0) inventory.Give(ItemDefinition.Lockpick);
                actor.Inventory=inventory;
                facts?.TagPockets(inventory.Grid,store);
            }
            alphaBashTarget=null;
            weapons.Impact+=AlphaPocketImpact;
        }

        void StopAlphaPockets()
        {
            if(weapons)
            {
                weapons.Impact-=AlphaPocketImpact;
                if(weapons.Bashing) weapons.InterruptAttack();
            }
            alphaBashTarget=null;
        }

        static bool AlphaRear(AlphaActor actor,Vector3 eyes) =>
            !actor.Down && !actor.Alert && ActorHealth.FromBehind(actor.Facing,eyes-actor.Pivot.position);

        // Both issuing an order and recognizing a weapon use the horizontal
        // reach of Store.CanThreatenAt, in addition to aim and line of sight.
        static bool AlphaThreatInReach(WeaponType weapon,Vector3 offset)
        {
            offset.y=0;
            return weapon==WeaponType.Pistol || weapon==WeaponType.Knife &&
                offset.sqrMagnitude<=Store.KnifeThreatRange*Store.KnifeThreatRange;
        }

        void AlphaPocketImpact(StrikeKind strike)
        {
            if(strike!=StrikeKind.Bash) return;
            var actor=alphaBashTarget;
            alphaBashTarget=null;
            // Keep the original target through wind-up. Turning away or moving
            // behind cover must never redirect a bash to another actor.
            if(actor==null || !AlphaLive || !hasFocus || mode!=ScreenMode.Playing || !actor.Pivot) return;
            var ray=new Ray(transform.position,transform.forward);
            if(AlphaRear(actor,ray.origin) && AlphaTarget(ray,AlphaRearReach)==actor) AlphaKnockout(actor);
        }

        internal bool TickAlphaPockets(Ray ray,bool hostile,bool grab,bool grabbing)
        {
            if(!AlphaLive || !hasFocus || mode!=ScreenMode.Playing || !weapons) return false;
            if(dragBody) return BodyAction(ray,default,null,grab,grabbing);
            if(weapons.Bashing)
            {
                if(alphaBashTarget!=null) AlphaHold(alphaBashTarget);
                return true;
            }
            alphaBashTarget=null;
            var weapon=weapons.ThreatWeapon;
            float range=weapon==WeaponType.Fists ? AlphaSearchReach : Store.InteractionRange;
            var actor=AlphaTarget(ray,range,out float distance);
            if(store && store.Venue)
            {
                var limit=actor==null ? AlphaSearchReach : Mathf.Min(AlphaSearchReach,distance);
                if(Physics.Raycast(ray,out var hit,limit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    limit=hit.distance;
                var fallen=store.FallenPockets(ray,limit);
                if(fallen!=null)
                {
                    if(!weapons.HandsFree || BodyAction(ray,hit,fallen,grab,grabbing)) return true;
                    AlphaHint("Loot","F",true);
                    if(canDrag) alphaSecondary="Hold to drag";
                    if(hostile) OpenSearch(fallen);
                    return true;
                }
            }
            if(actor==null) return false;
            bool rear=distance<=AlphaRearReach && AlphaRear(actor,ray.origin);
            if(actor.Down || rear)
            {
                if(distance>AlphaSearchReach) return false;
                if(!weapons.HandsFree) return true;
                AlphaHold(actor);
                AlphaHint(rear ? "Pickpocket" : "Loot","F",true);
                if(rear)
                {
                    alphaSecondary="Knock out";
                    if(grab && weapons.BeginBash())
                    {
                        alphaBashTarget=actor;
                        return true;
                    }
                }
                // Keep a carrier reachable until its last location key is removed.
                if(actor.Inventory.Body && !actor.Anchor)
                {
                    if(BodyAction(ray,default,actor.Inventory,grab,grabbing)) return true;
                    if(canDrag) alphaSecondary="Hold to drag";
                }
                if(hostile)
                {
                    if(actor.Inventory.IllegalSearch)
                        AlphaReport(player.transform.position);
                    OpenSearch(actor.Inventory);
                }
                return true;
            }
            if(!AlphaThreatInReach(weapon,actor.Pivot.position-player.transform.position)) return false;
            if(!weapons.HandsFree) return true;
            AlphaHint("Threaten","F",true);
            if(hostile) AlphaThreaten(actor);
            return true;
        }
    }
}
