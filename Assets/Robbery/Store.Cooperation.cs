using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal sealed partial class Witness
        {
            bool shuffling,scavenging;
            float helpTime,scanDelay;
            Witness helping;
            DroppedItem loose,stolen;
            Collider[] nearby;

            internal void CancelHelp()
            {
                // A long interruption must not carry the previous scan cooldown into
                // the first decision after standing up.
                if (helping!=null || scavenging) scanDelay=0;
                helping=null;
                loose=null;
                scavenging=false;
                helpTime=0;
            }

            internal void ReturnLoot()
            {
                if (!stolen) return;
                stolen.transform.position=Pivot.position+Vector3.up*.12f;
                stolen.gameObject.SetActive(true);
                stolen=null;
            }

            // A civilian can only touch a visible, reachable item or person. No scene-wide scans.
            internal bool TryAssist(Store shop,float dt)
            {
                if (Activity!=WitnessActivity.None || Actor.Recovering || Employee || pressure>.35f || Mind.Watched || Mind.Unwatched<1.25f ||
                    Call.Calling || Call.Known>Crime.Robbery || shop.recentShot>0 || relocating)
                {
                    CancelHelp();
                    return false;
                }
                bool protector=Mind.Disposition==Disposition.Protector;
                bool opportunist=Mind.Disposition==Disposition.Opportunist;
                if (!protector && !opportunist) return false;
                var pos=Pivot.position;
                scanDelay-=dt;
                if (helping==null && !scavenging && scanDelay<=0)
                {
                    scanDelay=.45f;
                    if (protector)
                    {
                        foreach (var peer in shop.Witnesses)
                        {
                            if (!peer.Restrained || peer.Health.Incapacitated ||
                                (peer.Pivot.position-pos).sqrMagnitude>3.24f ||
                                !Walkable(shop,pos,peer.Pivot.position) || !Sees(peer.Head.position,peer.Body)) continue;
                            helping=peer;
                            break;
                        }
                    }
                    else if (ExitSafe() && shop.nextEscape<=0)
                    {
                        nearby??=new Collider[12];
                        int count=Physics.OverlapSphereNonAlloc(pos,1.45f,nearby,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                        for(int i=0;i<count;i++)
                        {
                            var box=nearby[i];
                            if (!box.TryGetComponent<DroppedItem>(out var drop) || drop.enabled ||
                                !(drop.Content.IsCash || drop.Content.IsJewelry) ||
                                !Walkable(shop,pos,Floor(drop.transform.position)) ||
                                Physics.Linecast(Head.position,drop.transform.position,out var hit) && hit.collider!=box && hit.collider!=Body) continue;
                            loose=drop;
                            scavenging=true;
                            break;
                        }
                    }
                }
                if (helping==null && !scavenging) return false;
                if (protector ? !helping.Restrained || helping.Health.Incapacitated :
                    !loose || !loose.gameObject.activeInHierarchy || !ExitSafe() || shop.nextEscape>0)
                {
                    CancelHelp();
                    return false;
                }
                var goal=protector ? helping.Pivot.position : Floor(loose.transform.position);
                var delta=goal-pos;
                if (delta.sqrMagnitude>.01f)
                    Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(-delta),320*dt);
                if (delta.sqrMagnitude>1)
                {
                    var step=Vector3.ClampMagnitude(delta,shop.TravelDistance(.95f,dt,Health));
                    step=AvoidPlayer(pos,step,Floor(shop.transform.position));
                    if (!Walkable(shop,pos,pos+step) || step.sqrMagnitude<.000001f)
                    {
                        CancelHelp();
                        return false;
                    }
                    Pivot.position+=step;
                    steps.Advance(Pivot,step,.55f);
                    return true;
                }
                helpTime+=dt;
                if (helpTime<(protector ? 2.4f : 1.1f)) return true;
                if (protector)
                {
                    helping.Release();
                    shop.nextEscape=shop.crowd.escapeSpacing;
                    Mind.Encourage();
                    Mind.Reset();
                }
                else
                {
                    stolen=loose;
                    stolen.gameObject.SetActive(false);
                    escaping=true;
                    shop.nextEscape=shop.crowd.escapeSpacing;
                    BeginFlight();
                }
                CancelHelp();
                return true;
            }
        }
    }
}
