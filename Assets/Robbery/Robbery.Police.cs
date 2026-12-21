using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        Texture2D heatIcon;
        string ResponseStatus => store.Dispatch.OnScene ? "Cops on scene" : "Cops inbound";
        string ResponseTime => "00:"+Mathf.CeilToInt(store.Dispatch.Remaining).ToString("00");

        void DrawPolice(float right,float y)
        {
            if (!heatIcon) heatIcon=Resources.Load<Texture2D>("JobUI/Heat");
            var dispatch=store.Dispatch;
            int level=(int)dispatch.Heat;
            Color accent=level==1?Yellow:level==2?Orange:Coral;
            float x=right-258;
            Panel(x,y,258,106,Chip,9);
            float pulse=6*Mathf.Clamp01((store.NoticeRemaining-1.4f)/.4f);
            GUI.DrawTexture(new Rect(x+14-pulse/2,y+12-pulse/2,34+pulse,34+pulse),heatIcon);
            Text(x+56,y+5,106,50,"HEAT "+level,31,accent,Left,headline);
            var matrix=GUI.matrix;
            for(int i=0;i<3;i++)
            {
                GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(right-73+i*22,y+30,0),Quaternion.Euler(0,0,13),Vector3.one);
                Panel(-8,-10,16,20,i<level?accent:Slate,2);
            }
            GUI.matrix=matrix;
            Text(x+19,y+49,192,36,ResponseStatus,21,Paper,Left,heavy);
            if (!dispatch.OnScene) Text(right-92,y+49,74,36,ResponseTime,21,accent,Right,heavy);
            Panel(x+19,y+89,220,4,Slate,2);
            float progress=1-dispatch.Remaining/PoliceDispatch.ResponseSeconds;
            if (progress>0) Panel(x+19,y+89,220*progress,4,accent,2);
        }

        void DrawDispatchNotice(float top)
        {
            if (store.NoticeRemaining<=0 || store.Arrest.Progress>0) return;
            bool cleared=store.Dispatch.Heat==Crime.None;
            var matrix=GUI.matrix;
            Panel(-165,top,330,56,Chip,8);
            Text(-133,top,266,56,store.DispatchNotice,27,cleared?Mint:Paper,TextAnchor.MiddleCenter,headline);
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

        void DrawOfficer(float scale,Store.Officer officer,int index)
        {
            var vision=officer.Vision;
            bool searching=vision.AlertRemaining<=0 && vision.Suspicion<=0 &&
                officer.Assignment is Store.Duty.Search or Store.Duty.Investigate or Store.Duty.Guard;
            if (officer.Health.Dead || (!searching && !vision.Confirmed && vision.Suspicion<=0)) return;
            bool chase=vision.Confirmed && vision.AlertRemaining<=0;
            var display=markerModes[(int)MarkerType.Awareness];
            if (display==MarkerMode.Off) return;
            var eyes=officer.Head.position+Vector3.up*.18f;
            var pixel=view.WorldToScreenPoint(eyes);
            float halfW=Screen.width/(2*scale),halfH=Screen.height/(2*scale);
            var point=new Vector2(pixel.x/scale-halfW,halfH-pixel.y/scale);
            bool onscreen=pixel.z>view.nearClipPlane && Mathf.Abs(point.x)<halfW-33 && Mathf.Abs(point.y)<halfH;
            bool visible=onscreen && !Physics.Linecast(view.transform.position,eyes,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            var partner=store.patrol[1-index];
            var sight=eyes-view.transform.position;
            if (visible && partner.Body.enabled && partner.Pivot.gameObject.activeSelf &&
                partner.Body.Raycast(new Ray(view.transform.position,sight),out _,sight.magnitude)) visible=false;
            Color color=vision.AlertRemaining>0?PoliceRed:PoliceBlue;
            if (!visible)
            {
                if (chase || searching || display!=MarkerMode.Always) return;
                var local=player.transform.InverseTransformDirection(eyes-transform.position);
                var dir=new Vector2(local.x,-local.z).normalized;
                if (dir==Vector2.zero) dir=Vector2.down;
                point=dir*(148+index*76);
                DrawBearing(point+dir*49,dir,color);
            }
            else
            {
                float crown=halfH-view.WorldToScreenPoint(eyes+Vector3.up*.29f).y/scale;
                point.y=Mathf.Max(crown-40,35-halfH);
                // Leave room for the timer when the officer is close.
                if (Mathf.Abs(point.x)<TimerHalfWidth+31 && point.y<144-halfH)
                    point.x=(point.x<0?-1:1)*(TimerHalfWidth+37);
                if (point.x>halfW-336 && point.y<270-halfH) point.x=halfW-342;
                if (point.x<460-halfW && point.y<150-halfH) point.y=154-halfH;
            }
            if (markerCount>0 && (point-markers[0]).sqrMagnitude<64*64)
                point.x+=point.x>markers[0].x?65:-65;
            markers[markerCount++]=point;
            var matrix=GUI.matrix;
            GUI.matrix=matrix*Matrix4x4.Translate(point);
            Panel(-30,-30,60,60,vision.Confirmed || searching?color:Slate,30);
            Panel(-26,-26,52,52,Chip,26);
            if (!vision.Confirmed && !searching)
            {
                var origin=GUI.matrix;
                for(int i=0;i<Mathf.RoundToInt(vision.Suspicion*60);i++)
                {
                    GUI.matrix=origin*Matrix4x4.Rotate(Quaternion.Euler(0,0,i*6));
                    Panel(-2,-30,4,4,color,1);
                }
                GUI.matrix=origin;
            }
            if (searching)
            {
                Panel(-16,-16,25,25,PoliceBlue,12.5f);
                Panel(-11,-11,15,15,Chip,7.5f);
                GUI.matrix*=Matrix4x4.Rotate(Quaternion.Euler(0,0,45));
                Panel(5,-3,16,6,PoliceBlue,3);
            }
            else if (chase) DrawRunner();
            else Text(-30,-32,60,60,vision.Confirmed?"!":"?",43,color,TextAnchor.MiddleCenter,headline);
            GUI.matrix=matrix;
        }

        static void DrawRunner()
        {
            var matrix=GUI.matrix;
            void Stroke(float x,float y,float endX,float endY)
            {
                var d=new Vector2(endX-x,endY-y);
                GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(x,y,0),
                    Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
                Panel(-2.25f,-2.25f,d.magnitude+4.5f,4.5f,PoliceBlue,2.25f);
            }
            Panel(3,-17,8,8,PoliceBlue,4);
            Stroke(-11,-1,-5,-7); Stroke(-5,-7,3,-6);
            Stroke(3,-6,8,1); Stroke(8,1,14,0);
            Stroke(3,-6,-2,4); Stroke(-2,4,6,8); Stroke(6,8,7,16);
            Stroke(-2,4,-7,11); Stroke(-7,11,-15,10);
            GUI.matrix=matrix;
        }

        void DrawArrest(float y)
        {
            float progress=store.Arrest.Progress;
            if (progress<=0) return;
            Panel(-202,y,404,105,Chip,11);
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
            Panel(-176,y+71,352,12,Slate,4);
            Panel(-176,y+71,352*progress,12,PoliceBlue,4);
        }
    }
}
