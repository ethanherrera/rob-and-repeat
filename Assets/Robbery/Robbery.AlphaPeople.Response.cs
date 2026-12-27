#if UNITY_EDITOR || RR_ALPHA_LEVELS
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
            if (actor.Fear<=0) actor.Rig.Actor.Threaten();
            actor.Fear=actor.Rig.Profile.surrender.x;
        }

        static void IdentifyPlayer(AlphaActor actor,Vector3 at)
        {
            actor.Incident=at;
            actor.Rig.Vision.Confirm();
            if (ArmedGuard(actor)) actor.Searching=AlphaSearchTime;
            else Frighten(actor);
        }

        internal void AlphaDispatch(Vector3 at)
        {
            // Receive a lead once. Other rooms learn a position, never a shot
            // solution. No calls back into the security reporting path.
            foreach (var actor in alphaPeople)
            {
                if (actor.Down) continue;
                if (ObservesAct(actor,at)) IdentifyPlayer(actor,at);
                else if (ArmedGuard(actor))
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
            IdentifyPlayer(actor,player.transform.position);
            AlphaReport(player.transform.position,"Threat",true);
        }

        void TickFear(AlphaActor actor,float dt)
        {
            var rig=actor.Rig;
            rig.Vision.Advance(false,dt);
            actor.Fear-=dt;
            if (!actor.Sheltering)
            {
                actor.Face(actor.Incident,dt);
                if (actor.Fear>rig.Profile.surrender.x-.65f) return;
                rig.HideProp();
                rig.Actor.TakeCover();
                SpatialSound.PlayAt(Cue.ClothRustle,actor.Pivot.position+Vector3.up);
                actor.Sheltering=true;
                rig.Body.size=new Vector3(.69f,1.05f,.69f);
                rig.Body.center=Vector3.down*.445f;
            }
            if (actor.Fear>0 || Time.frameCount<=actor.HoldFrame) return;
            actor.Sheltering=false;
            actor.Fear=0;
            rig.Body.size=new Vector3(.65f,1.94f,.45f);
            rig.Body.center=Vector3.zero;
            rig.Vision.ResetSight();
            rig.Actor.Recover();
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
                if (actor.Fear>0 || actor.Sheltering) { TickFear(actor,dt); continue; }
                if (rig.Actor.Recovering) continue;
                if (rig.Actor.IsPanicked && !rig.Fighting) rig.Actor.Settle();

                var offset=feet-actor.Pivot.position;
                bool armed=AlphaThreatInReach(weapon,offset);
                bool seenWeapon=armed && actor.Sees(WeaponPosition,player);
                bool onCall=actor.Searching>0;
                bool sees=onCall && actor.Sees(AlphaChest,player);
                if (rig.Vision.Advance(seenWeapon || sees,dt,
                    actor.Spec.guard ? alphaProfiles.patrol.noticeSeconds : rig.Profile.noticeSeconds))
                {
                    actor.Incident=feet;
                    IdentifyPlayer(actor,feet);
                    if (!onCall) AlphaReport(feet,"Weapon seen",true);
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
                        rig.Vision.ResetSight();
                    }
                    else if (rig.Vision.Confirmed)
                    {
                        GuardAction(actor,sees,dt);
                        if (mode!=ScreenMode.Playing || !AlphaLive) return;
                        if (sees || actor.Fear>0) continue;
                    }
                }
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
            if (left<240 && top<286) return false; // compass and destination
            if (Mathf.Abs(point.x)<200 && top<181) return false; // timer and security
            if (right<440 && top<(toast ? 242 : 136)) return false; // pack and notice
            if (left<464 && bottom<206) return false; // weapon, stamina and health
            return Mathf.Abs(point.x)>380 || bottom>164;
        }

        void DrawAlphaPeople(float w,float h)
        {
            if (Event.current.type!=EventType.Repaint) return;
            markerCount=0;
            for (int i=0;i<alphaPeople.Count;i++)
            {
                var actor=alphaPeople[i];
                var rig=actor.Rig;
                var vision=rig.Vision;
                if (rig.Health.Dead) continue;
                bool sleeping=rig.Health.KnockedOut;
                if (!actor.Down && vision.Suspicion<=0 && vision.AlertRemaining<=0) continue;
                var type=actor.Down ? MarkerType.Downed : MarkerType.Awareness;
                var display=markerModes[(int)type];
                if (display==MarkerMode.Off) continue;
                var anchor=sleeping ? actor.Inventory.Body.Center : rig.Head.position;
                var pixel=view.WorldToViewportPoint(anchor);
                var point=new Vector2((pixel.x*2-1)*w,(1-pixel.y*2)*h-60);
                bool overhead=pixel.z>view.nearClipPlane && pixel.z<view.farClipPlane &&
                    AlphaMarkerSpace(point,w,h,ToastVisible) && AlphaUnobstructed(transform.position,anchor,player);
                var direction=Vector2.zero;
                if (!overhead)
                {
                    if (display!=MarkerMode.Always || sleeping) continue;
                    var local=player.transform.InverseTransformDirection(anchor-transform.position);
                    direction=new Vector2(local.x,-local.z).normalized;
                    if (direction.sqrMagnitude<.001f) direction=Vector2.down;
                    point=direction*Mathf.Min(h-252,144);
                }
                if (!PlaceMarker(i,actor,overhead,ref point,h)) continue;
                if (!AlphaMarkerSpace(point,w,h,ToastVisible))
                {
                    markerCount--;
                    continue;
                }
                if (!overhead)
                    DrawBearing(point+direction*49,direction,actor.Sheltering ? Mint : vision.Confirmed ? Orange : Paper);
                if (sleeping)
                {
                    Panel(point.x-25,point.y-22,50,44,Ink,18);
                    Text(point.x-20,point.y-15,26,32,"Z",24,Paper,TextAnchor.MiddleCenter,heavy);
                    Text(point.x+2,point.y-22,20,27,"z",18,Paper,TextAnchor.MiddleCenter,heavy);
                    continue;
                }
                bool alert=vision.Confirmed;
                int frame=actor.Sheltering ? 0 : alert ? 63 : Mathf.RoundToInt(vision.Suspicion*62);
                GUI.DrawTextureWithTexCoords(new Rect(point.x-29,point.y-29,58,58),rings,
                    new Rect(frame%8/8f,(7-frame/8)/8f,.125f,.125f));
                if (actor.Sheltering)
                    GUI.DrawTexture(new Rect(point.x-19,point.y-19,38,38),surrenderIcon,
                        ScaleMode.ScaleToFit,true,0,Tint(Mint),0,0);
                else Text(point.x-29,point.y-31,58,58,alert?"!":"?",40,
                    alert?Orange:Yellow,TextAnchor.MiddleCenter,headline);
            }
        }
    }
}
#endif
