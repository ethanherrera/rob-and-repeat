using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        Texture2D heatIcon;

        internal static float HeatDim(PoliceDispatch dispatch,int segment,float time) =>
            dispatch.Cooling && segment==(int)dispatch.Heat
                ? .42f*(1-Mathf.Cos(time*2*Mathf.PI)) : 0;

        void DrawPolice(float right,float y)
        {
            if (!heatIcon) heatIcon=Resources.Load<Texture2D>("JobUI/Heat");
            var dispatch=store.Dispatch;
            int level=(int)dispatch.Heat;
            Color accent=level==1?Yellow:level==2?Orange:Coral;
            float x=right-282;
            Panel(x,y,282,60,Chip,9);
            float pulse=6*Mathf.Clamp01((store.NoticeRemaining-1.4f)/.4f);
            GUI.DrawTexture(new Rect(x+14-pulse/2,y+12-pulse/2,34+pulse,34+pulse),heatIcon);
            Text(x+56,y+5,106,50,"HEAT "+level,31,accent,Left,headline);
            var matrix=GUI.matrix;
            for(int i=0;i<PoliceDispatch.MaxLevel;i++)
            {
                GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(right-111+i*22,y+30,0),Quaternion.Euler(0,0,13),Vector3.one);
                Color fill=i<level ? Color.Lerp(accent,Slate,HeatDim(dispatch,i+1,Time.time)) : Slate;
                Panel(-8,-10,16,20,fill,2);
            }
            GUI.matrix=matrix;
        }

        void DrawDispatchNotice(float top)
        {
            bool blocked=district && store.Dispatch.Heat!=Crime.None && district.AtExit(district.CityPoint(player.transform.position));
            if ((!blocked && store.NoticeRemaining<=0) || store.Arrest.Progress>0) return;
            bool cleared=store.Dispatch.Heat==Crime.None;
            var matrix=GUI.matrix;
            Panel(-165,top,330,56,Chip,8);
            Text(-133,top,266,56,blocked ? "CLEAR HEAT TO EXIT" : store.DispatchNotice,27,cleared?Mint:Paper,TextAnchor.MiddleCenter,headline);
            for(int sign=-1;sign<=1;sign+=2)
            {
                float edge=sign*141;
                GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(edge,top+28,0),Quaternion.Euler(0,0,16),Vector3.one);
                Panel(-9,-11,7,22,cleared?Mint:Coral,1);
                Panel(2,-11,7,22,cleared?Mint:new Color32(108,175,255,255),1);
                GUI.matrix=matrix;
            }
        }

        static readonly Color PoliceBlue=new Color32(85,186,255,255);
        static readonly Color PoliceRed=new Color32(255,85,79,255);

        // Show brief perception cues only. Weapon actions are visible on the actor.
        internal static bool OfficerMarker(ActorVision vision,float noticeSeconds) =>
            vision.AlertRemaining>0 || vision.Suspicion*noticeSeconds>=.12f;

        void DrawOfficer(float scale,Store.Officer officer,int index)
        {
            if (!officer.Ready || officer.Withdrawing) return;
            var vision=officer.Vision;
            bool calling=index==Store.SecuritySlot && store.GuardCalling;
            if (!calling && !OfficerMarker(vision,officer.Profile.noticeSeconds)) return;
            var display=markerModes[(int)(calling ? MarkerType.Calling : MarkerType.Awareness)];
            if (display==MarkerMode.Off) return;
            var eyes=officer.Head.position+Vector3.up*.18f;
            var pixel=view.WorldToScreenPoint(eyes);
            float halfW=Screen.width/(2*scale),halfH=Screen.height/(2*scale);
            var point=new Vector2(pixel.x/scale-halfW,halfH-pixel.y/scale);
            bool onscreen=pixel.z>.45f && Mathf.Abs(point.x)<halfW-33 && Mathf.Abs(point.y)<halfH;
            bool visible=onscreen && store.MarkerSight(view.transform.position,eyes);
            bool canPoint=display==MarkerMode.Always;
            if (canPoint) visible=markerTracks[index].Above(officer,visible,Time.unscaledTime);
            Color color=vision.AlertRemaining>0?PoliceRed:PoliceBlue;
            Vector2 bearing=default;
            if (!visible)
            {
                if (!canPoint) return;
                var local=player.transform.InverseTransformDirection(eyes-transform.position);
                var dir=new Vector2(local.x,-local.z).normalized;
                if (dir==Vector2.zero) dir=Vector2.down;
                point=dir*(148+(district ? index%4 : index==Store.SecuritySlot ? PoliceDispatch.MaxSquadSize : index)*76);
                bearing=dir;
            }
            else
            {
                float crown=halfH-view.WorldToScreenPoint(eyes+Vector3.up*.29f).y/scale;
                point.y=Mathf.Max(crown-40,MarkerCeiling(point.x,halfW,halfH));
            }
            if (!PlaceMarker(index,officer,visible,ref point,halfH)) return;
            if (!visible) DrawBearing(point+bearing*49,bearing,calling ? Coral : color);
            if (calling)
            {
                DrawCallMarker(point,store.GuardCall);
                return;
            }
            var matrix=GUI.matrix;
            GUI.matrix=matrix*Matrix4x4.Translate(point);
            Panel(-30,-30,60,60,vision.Confirmed ? color : Slate,30);
            Panel(-26,-26,52,52,Chip,26);
            if (!vision.Confirmed)
            {
                var origin=GUI.matrix;
                for(int i=0;i<Mathf.RoundToInt(vision.Suspicion*60);i++)
                {
                    GUI.matrix=origin*Matrix4x4.Rotate(Quaternion.Euler(0,0,i*6));
                    Panel(-2,-30,4,4,color,1);
                }
                GUI.matrix=origin;
            }
            Text(-30,-32,60,60,vision.Confirmed?"!":"?",43,color,TextAnchor.MiddleCenter,headline);
            GUI.matrix=matrix;
        }

        void DrawArrest(float y,bool compact=false)
        {
            float progress=store.Arrest.Progress;
            if (progress<=0) return;
            Panel(-202,y,404,compact?80:105,Chip,11);
            Text(-59,y+7,190,57,"ARRESTING",39,Paper,Left,headline);
            var matrix=GUI.matrix;
            GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(-100,y+36,0),Quaternion.Euler(0,0,-28),Vector3.one);
            Panel(-7,-1.7f,14,3.4f,PoliceBlue);
            for(int sign=-1;sign<=1;sign+=2)
            {
                float x=sign*16;
                Panel(x-11.5f,-11.5f,23,23,PoliceBlue,11.5f);
                Panel(x-7,-7,14,14,Chip,7);
                Panel(sign*7.5f-4.5f,-6.5f,9,13,PoliceBlue,2);
                Panel(sign*7.5f-1.5f,-2.5f,3,5,Chip,1.5f);
            }
            GUI.matrix=matrix;
            float bar=y+(compact?62:71);
            Panel(-176,bar,352,12,Slate,4);
            Panel(-176,bar,352*progress,12,PoliceBlue,4);
        }
    }
}
