using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal interface ICombatant { Collider HitBox {get;} }
        internal sealed partial class Officer : ICombatant
        {
            Collider ICombatant.HitBox => Body;
        }
        internal sealed partial class Witness : ICombatant
        {
            Collider ICombatant.HitBox => Body;
            bool identified,advancing;
            CopAim civilianAim;
            internal bool Fighting => Resistance?.Active==true;
            internal void Identify() => identified=true;

            // Move the original item only after a safe world placement succeeds.
            // In a blocked corner the weapon remains in searchable pockets.
            void Relinquish()
            {
                var item=Resistance?.CarriedWeapon;
                if (item==null || !HeldProp || !home || !home.suspect) return;
                var grid=Inventory.Grid;
                for(int i=0;i<grid.Count;i++)
                    if (grid.ItemAt(i)==item)
                    {
                        if (DroppedItem.TryRelease(home.suspect,item,null,home.root,Body,
                            Pivot.position+Vector3.up*1.12f,Quaternion.LookRotation(-Pivot.forward)))
                            grid.Discard(i);
                        return;
                    }
            }

            internal void EndFight()
            {
                if (Resistance==null) return;
                Resistance.Stop();
                HideProp();
                advancing=false;
            }

            internal void InterruptFight()
            {
                if (Health.Disarmed || Health.Incapacitated) { EndFight(); return; }
                Identify();
                Resistance?.Hit();
                if (reloadSound) reloadSound.Stop();
            }

            internal bool Defend(WeaponType threat)
            {
                if (Health.Disarmed || Resistance==null || Down || PerformingOrder || Fleeing || Actor.Recovering) return false;
                Identify();
                if (!Resistance.Challenge(threat==WeaponType.Pistol,Mind.Nerve))
                {
                    EndFight();
                    return false;
                }
                Alarm();
                if (!BankGuard) Call.Interrupt();
                return true;
            }

            internal bool Fight(Store shop,float dt,WeaponType equipped)
            {
                var ai=Resistance;
                if (ai==null || ai.Phase==ResistancePhase.Finished) return false;
                if (Health.Disarmed || Health.Incapacitated || BeingTied || Activity!=WitnessActivity.None || Gone || Actor.Recovering)
                {
                    if (Fighting) EndFight();
                    return false;
                }
                if (!Vision.Confirmed || !Call.Panicked) return false;
                if (!shop.suspect) shop.suspect=shop.GetComponentInParent<CharacterController>();
                if (!shop.targetPlayer) shop.targetPlayer=shop.GetComponent<Robbery>();
                var player=shop.suspect;
                if (!player || !shop.targetPlayer || shop.targetPlayer.Health<=0) { EndFight(); return false; }
                var center=player.transform.TransformPoint(player.center);
                var visible=(!BankGuard || MissionBend.InBank(center)) && (Sees(shop.transform.position) || Sees(center,player));
                if (visible && (equipped!=WeaponType.Fists || shop.Restricted(shop.transform.position)))
                    Identify();
                var delta=Floor(center-Pivot.position);
                var distance=delta.magnitude;
                bool aimed=visible && equipped==WeaponType.Pistol &&
                    Vector3.Dot(shop.transform.forward,(Head.position-shop.transform.position).normalized)>.94f;
                bool facing=Vector3.Dot(-Pivot.forward,delta.normalized)>.93f;
                var muzzle=Pivot.position+Vector3.up*1.4f;
                if (ai.Weapon==WeaponType.Pistol)
                {
                    var target=center+Vector3.up*(player.height*.12f);
                    bool blocked=shop.CombatTrace(this,muzzle,target,out var cover) &&
                        cover.distance<(target-muzzle).magnitude;
                    facing &= !blocked;
                    civilianAim.Observe(target,visible && !blocked,dt,ai.Profile.aimLag);
                }
                bool active=ai.Active;
                var action=ai.Tick(dt,Vision.Confirmed,identified,visible,aimed,distance,Mind.Nerve,facing);
                if (!active && !ai.Active) return false;
                if (!active)
                {
                    StopRetreat();
                    CancelHelp();
                    CancelInspection();
                    if (!BankGuard) Call.Interrupt();
                    if (handset) handset.gameObject.SetActive(false);
                    hesitation=refusedFor=0;
                    replayingGasp=false;
                }
                if (action==ResistanceAction.Surrender)
                {
                    Relinquish();
                    HideProp();
                    Call.Threaten(surrenderSeconds);
                    TakeCover();
                    return true;
                }
                if (action==ResistanceAction.Flee)
                {
                    HideProp();
                    BeginFlight();
                    return true;
                }
                if (visible && delta.sqrMagnitude>.001f && ai.Phase!=ResistancePhase.Strike)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(-delta),280*dt);
                if (action==ResistanceAction.Reveal)
                {
                    Actor.EndRetreat();
                    SpatialSound.PlayAt(ai.Weapon==WeaponType.Fists?Cue.ClothRustle:CombatSounds.Equip(ai.Weapon),Pivot.position+Vector3.up);
                }
                if (action==ResistanceAction.Fire)
                    shop.ResolveNpcShot(muzzle,civilianAim.Shot(muzzle,false,ai.Profile.accuracy),center,this);
                if (action==ResistanceAction.Reload)
                {
                    if (!reloadSound) reloadSound=SpatialSound.Attach(Pivot.gameObject,Cue.PistolReload);
                    reloadSound.Play();
                }
                if (action==ResistanceAction.Contact) ResolveContact(shop,center,visible && facing && distance<=ai.Reach);
                bool approach=visible && ai.Phase==ResistancePhase.Approach &&
                    ai.Weapon!=WeaponType.Pistol && distance>ai.Reach-.05f;
                bool moved=approach && Pursue(shop,delta,dt);
                if (moved!=advancing)
                {
                    if (moved) Actor.Walk(); else Actor.EndRetreat();
                    advancing=moved;
                }
                return true;
            }

            bool Pursue(Store shop,Vector3 delta,float dt)
            {
                shop.RefreshNavigation();
                var from=Pivot.position;
                var goal=from+delta;
                var next=Walkable(shop,from,goal) ? goal : Waypoint(shop,from,goal);
                var move=Vector3.ClampMagnitude(Floor(next-from),Mathf.Min(shop.TravelDistance(Resistance.Profile.approachSpeed,dt,Health),delta.magnitude-.82f));
                if (move.sqrMagnitude<.000001f || !Walkable(shop,from,from+move)) return false;
                foreach(var other in shop.Witnesses)
                {
                    if (other==this || other.Gone || other.Health.Incapacitated) continue;
                    var gap=other.Pivot.position-from;
                    if (gap.sqrMagnitude<.48f && Vector3.Dot(gap,move)>0) return false;
                }
                Pivot.position+=move;
                steps.Advance(Pivot,move,.6f);
                return true;
            }

            void ResolveContact(Store shop,Vector3 center,bool inRange)
            {
                var origin=Pivot.position+Vector3.up*1.29f;
                var point=center+Vector3.up*.12f;
                bool clear=inRange && (!shop.CombatTrace(this,origin,point,out var hit,StrikeKind.Swing) ||
                    hit.distance>=(point-origin).magnitude);
                bool blade=Resistance.Weapon==WeaponType.Knife;
                if (clear)
                {
                    SpatialSound.PlayAt(blade?Cue.KnifeHit:Cue.MeleeContact,point);
                    shop.targetPlayer.TakeDamage(Resistance.Damage,origin);
                }
                else SpatialSound.PlayAt(Cue.KnifeMiss,origin,blade?1:.81f);
            }
        }
    }
}
