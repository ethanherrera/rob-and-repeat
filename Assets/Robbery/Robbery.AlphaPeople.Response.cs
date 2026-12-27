using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        const float AlphaSearchTime=6f;
        Vector3 AlphaChest => player.transform.position+Vector3.up*(player.height*.72f);

        bool ObservesAct(AlphaActor actor,Vector3 at)
        {
            // A pocket is on the witness, but the thief can be behind them.
            // Test the player first and, for remote acts, the fixture as well.
            if (!actor.Sees(AlphaChest,player)) return false;
            var delta=at-player.transform.position;
            return delta.sqrMagnitude<2.25f || actor.Sees(at,player);
        }

        internal bool AlphaWitnessed(Vector3 at)
        {
            foreach (var actor in alphaPeople)
                if (ObservesAct(actor,at)) return true;
            return false;
        }

        static bool ArmedGuard(AlphaActor actor) => actor.Spec.guard && !actor.Rig.Health.Disarmed &&
            actor.Rig.Resistance?.Armed==true && actor.Rig.Resistance.Phase!=ResistancePhase.Finished;

        static void Frighten(AlphaActor actor)
        {
            actor.Walk(false);
            actor.Searching=0;
            if (actor.Fear<=0 && !actor.Rig.Call.Panicked) actor.Rig.Actor.Threaten();
            actor.Fear=actor.Rig.Profile.surrender.x;
        }

        static void IdentifyPlayer(AlphaActor actor,Vector3 at)
        {
            actor.Incident=at;
            actor.Rig.Vision.Confirm();
            if (ArmedGuard(actor)) actor.Searching=AlphaSearchTime;
            else Frighten(actor);
        }

        void InvestigateAlphaIncident(Vector3 at)
        {
            // An investigation lead is neither visual identification nor a call.
            foreach (var actor in alphaPeople)
            {
                if (!actor.Down && ArmedGuard(actor) && !actor.Rig.Vision.Confirmed)
                {
                    var delta=actor.Pivot.position-at;
                    if (Mathf.Abs(delta.y)>2f || delta.sqrMagnitude>24*24) continue;
                    actor.Incident=at;
                    actor.Searching=AlphaSearchTime;
                }
            }
        }

        internal void AlphaThreaten(AlphaActor actor)
        {
            if (actor.Down) return;
            AlphaReport(player.transform.position,witness:actor);
            if (store && !actor.Spec.guard)
            {
                actor.Fear=0;
                actor.Rig.Surrender(0);
            }
        }

        void TickFear(AlphaActor actor,float dt)
        {
            var rig=actor.Rig;
            rig.Vision.Advance(false,dt);
            // Surrender ends in Witness.AdvanceCall when compliance runs out.
            if (rig.Activity==Store.WitnessActivity.Surrendered) return;
            actor.Fear-=dt;
            if (!actor.Sheltering)
            {
                actor.Face(actor.Incident,dt);
                if (actor.Fear>rig.Profile.surrender.x-.65f) return;
                rig.HideProp();
                rig.TakeCover(voluntary:true);
            }
            if (actor.Fear>0 || Time.frameCount<=actor.HoldFrame) return;
            rig.Call.Settle();
            actor.Fear=0;
            rig.Vision.ResetSight();
            rig.StandUp();
            rig.RefreshBodyHeight();
        }

        internal void TickAlphaPeople(float dt)
        {
            if (dt<=0 || mode!=ScreenMode.Playing || !AlphaLive) return;
            var weapon=weapons.ThreatWeapon;
            var feet=player.transform.position;
            foreach (var actor in alphaPeople)
            {
                var rig=actor.Rig;
                if (rig.Flash>0 && (rig.Flash-=dt)<=0)
                    foreach (var part in rig.Parts) part.SetPropertyBlock(null);
                if (rig.Health.Incapacitated)
                {
                    if (actor.Anchor && !rig.CarriesCredential)
                    {
                        actor.Anchor.constraints=RigidbodyConstraints.None;
                        actor.Anchor=null;
                    }
                    continue;
                }
                if (!actor.Spec.guard && rig.Call.Calling && !actor.Sheltering)
                {
                    actor.Walk(false);
                    actor.Face(actor.Incident,dt);
                    continue;
                }
                if (actor.Fear>0 || actor.Sheltering) { TickFear(actor,dt); continue; }
                if (rig.Actor.Recovering) continue;
                if (rig.Actor.IsPanicked && !rig.Fighting) rig.Actor.Settle();

                var offset=feet-actor.Pivot.position;
                bool armed=Store.ThreatInReach(weapon,offset);
                bool seenWeapon=armed && actor.Sees(WeaponPosition,player);
                bool searching=actor.Searching>0;
                // A counter can screen the torso while the weapon and face are
                // still visible. As in Store.Resistance, keep sight and aim separate.
                bool sees=seenWeapon || searching && rig.Vision.Confirmed &&
                    (actor.Sees(transform.position,player) || actor.Sees(AlphaChest,player));
                if (rig.Vision.Advance(sees,dt,
                    actor.Spec.guard ? alphaProfiles.patrol.noticeSeconds : rig.Profile.noticeSeconds))
                {
                    // Other witnesses build their own suspicion before identifying a weapon.
                    if (store) store.WitnessOffense(rig,Crime.Robbery,feet);
                    IdentifyPlayer(actor,feet);
                    AlertResidents(feet,false);
                    if (actor.Fear>0) continue;
                }

                if (actor.Searching>0)
                {
                    if (sees && rig.Vision.Confirmed)
                    {
                        actor.Searching=AlphaSearchTime;
                        actor.Incident=feet;
                    }
                    else actor.Searching=Mathf.Max(0,actor.Searching-dt);
                    if (actor.Searching<=0)
                    {
                        Holster(actor);
                        rig.Call.Settle();
                        rig.Vision.ResetSight();
                    }
                    else if (rig.Vision.Confirmed)
                    {
                        GuardAction(actor,sees,dt);
                        if (mode!=ScreenMode.Playing || !AlphaLive) return;
                        if (sees || actor.Fear>0) continue;
                    }
                }
                actor.PosePatrol();
                if (seenWeapon && !rig.Vision.Confirmed)
                {
                    actor.Walk(false);
                    actor.Face(feet,dt);
                    continue;
                }
                actor.Patrol(dt,alphaProfiles.patrol.searchSpeed);
            }
        }

        // Coordinates are centred, in the same reference space as DrawHud.
        internal static bool AlphaMarkerSpace(Vector2 point,float w,float h,bool toast)
        {
            float top=h+point.y, left=w+point.x, right=w-point.x, bottom=h-point.y;
            if (Mathf.Min(left,right)<33 || Mathf.Min(top,bottom)<33) return false;
            if (left<240 && top<222) return false; // compass
            if (Mathf.Abs(point.x)<200 && top<149) return false; // timer
            if (right<440 && top<(toast ? 242 : 136)) return false; // pack and notice
            if (left<464 && bottom<206) return false; // weapon, stamina and health
            return Mathf.Abs(point.x)>380 || bottom>164;
        }

        void DrawAlphaPeople(float scale)
        {
            if (Event.current.type!=EventType.Repaint) return;
            if (!store) markerCount=0;
            for (int i=0;i<alphaPeople.Count;i++)
            {
                var actor=alphaPeople[i];
                DrawAwareness(scale,actor.Rig,i,actor.Sheltering);
            }
        }
    }
}
