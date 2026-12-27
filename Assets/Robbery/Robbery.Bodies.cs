using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        CashierRagdoll dragBody;
        Collider bashTarget;
        bool canDrag,canBash;

        void ResetBodyAction()
        {
            dragBody=null;
            bashTarget=null;
            canDrag=canBash=false;
            if (weapons && weapons.Bashing) weapons.InterruptAttack();
        }

        bool BodyAction(Ray ray,RaycastHit hit,Pockets fallen,bool pressed,bool held)
        {
            canDrag=canBash=false;
            if (!hasFocus || Stunned || activeLock!=null)
            {
                ResetBodyAction();
                return false;
            }
            if (dragBody)
            {
                if (!held || !dragBody.isActiveAndEnabled) dragBody=null;
                else ObserveBodyDrag(ray.origin);
                return true;
            }
            if (weapons.Bashing) return true;
            if (!weapons.HandsFree || tieElapsed>0) return false;
            canDrag=fallen?.Body;
            canBash=fallen==null && store.RearTarget(hit,ray.origin);
            if (!pressed) return false;
            if (canDrag && held)
            {
                dragBody=fallen.Body;
                sprinting=false;
                motion.ClearJump();
                SpatialSound.PlayAt(Cue.ClothRustle,dragBody.Center);
                ObserveBodyDrag(ray.origin);
            }
            else if (canBash && weapons.BeginBash()) bashTarget=hit.collider;
            else return false;
            canDrag=canBash=false;
            return true;
        }

        void ObserveBodyDrag(Vector3 eyes)
        {
#if UNITY_EDITOR || RR_ALPHA_LEVELS
            if (AlphaLive)
            {
                AlphaReport(player.transform.position,"Dragging");
                return;
            }
#endif
            store.ObserveDrag(eyes,dragBody.Center);
        }

        void FixedUpdate()
        {
            if (dragBody && (!dragBody.isActiveAndEnabled || !dragBody.Pull(player.transform))) dragBody=null;
        }

        void DrawKnockouts(float scale)
        {
            if (markerModes[(int)MarkerType.Downed]==MarkerMode.Off) return;
            foreach (var w in store.Witnesses)
                if (!w.Gone) DrawSleeping(w.Health,w.Inventory,scale);
            void OfficerMarker(Store.Officer cop)
            {
                DrawSleeping(cop.Health,cop.Inventory,scale);
            }
            if (store.Security!=null) OfficerMarker(store.Security);
            foreach (var cop in store.patrol) OfficerMarker(cop);
            var previous=store.FallenOfficers();
            while (previous.MoveNext()) OfficerMarker(previous.Current);
        }

        internal bool SleepMarker(ActorHealth health,Pockets pockets,out Vector3 pixel)
        {
            pixel=default;
            if (!health.KnockedOut || !pockets?.Body || !pockets.Body.isActiveAndEnabled) return false;
            var center=pockets.Body.Center;
            pixel=view.WorldToScreenPoint(center);
            return pixel.z>view.nearClipPlane && pixel.z<view.farClipPlane &&
                pixel.x>0 && pixel.x<Screen.width && pixel.y>0 && pixel.y<Screen.height &&
                store.MarkerSight(view.transform.position,center);
        }

        void DrawSleeping(ActorHealth health,Pockets pockets,float scale)
        {
            if (!SleepMarker(health,pockets,out var pixel)) return;
            float x=(pixel.x-Screen.width*.5f)/scale,y=(Screen.height*.5f-pixel.y)/scale-54;
            DrawSleepMarker(x,y);
        }

        void DrawSleepMarker(float x,float y)
        {
            Panel(x-25,y-22,50,44,Ink,18);
            Text(x-20,y-15,26,32,"Z",24,Paper,TextAnchor.MiddleCenter,heavy);
            Text(x+2,y-22,20,27,"z",18,Paper,TextAnchor.MiddleCenter,heavy);
        }
    }
}
