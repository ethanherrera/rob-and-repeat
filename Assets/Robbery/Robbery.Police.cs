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
            var gun=officer.Gun;
            bool lethal=officer!=store.Security && store.Dispatch.Heat>=Crime.Killing;
            bool warning=lethal && gun.Tracking;
            bool reload=lethal && gun.State==CopPistol.Phase.Reload;
            bool charging=store.Taser.Owner==index;
            bool chase=vision.Confirmed && vision.AlertRemaining<=0;
            var display=markerModes[(int)MarkerType.Awareness];
            if (display==MarkerMode.Off) return;
            var eyes=officer.Head.position+Vector3.up*.18f;
            var pixel=view.WorldToScreenPoint(eyes);
            float halfW=Screen.width/(2*scale),halfH=Screen.height/(2*scale);
            var point=new Vector2(pixel.x/scale-halfW,halfH-pixel.y/scale);
            bool onscreen=pixel.z>view.nearClipPlane && Mathf.Abs(point.x)<halfW-33 && Mathf.Abs(point.y)<halfH;
            bool visible=onscreen && (!Physics.Linecast(view.transform.position,eyes,out var hit,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.collider==officer.Body);
            Color color=vision.AlertRemaining>0?PoliceRed:PoliceBlue;
            if (!visible)
            {
                if (display!=MarkerMode.Always || !warning && (charging || chase || searching)) return;
                if (warning) color=PoliceRed;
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
            if (warning || reload)
            {
                Panel(-31,-31,62,62,Chip,31);
                var origin=GUI.matrix;
                var ink=reload ? PoliceBlue : PoliceRed;
                if (gun.State!=CopPistol.Phase.Burst)
                {
                    Panel(-29,-29,58,58,Slate,29);
                    int steps=Mathf.RoundToInt(gun.Progress*60);
                    for(int i=0;i<steps;i++)
                    {
                        GUI.matrix=origin*Matrix4x4.Rotate(Quaternion.Euler(0,0,i*6));
                        Panel(-2,-29,4,5,ink,1);
                    }
                    GUI.matrix=origin;
                    Panel(-24,-24,48,48,Chip,24);
                }
                if (reload)
                {
                    GUI.matrix*=Matrix4x4.Rotate(Quaternion.Euler(0,0,15));
                    Panel(-7,-14,14,25,ink,2);
                    Panel(-9,12,18,4,ink,1);
                    for (int i=0;i<3;i++) Panel(-2,-9+i*6,4,4,Chip,2);
                }
                else
                {
                    Panel(-13,-13,26,26,ink,13);
                    Panel(-10,-10,20,20,Chip,10);
                    Panel(-2,-2,4,4,ink,2);
                    for (int i=0;i<4;i++)
                    {
                        Panel(-1.5f,-18,3,11,ink,1);
                        GUI.matrix*=Matrix4x4.Rotate(Quaternion.Euler(0,0,90));
                    }
                }
                GUI.matrix=matrix;
                return;
            }
            if (charging)
            {
                Panel(-32,-32,64,64,Chip,32);
                Panel(-30,-30,60,60,Slate,30);
                Panel(-25,-25,50,50,Chip,25);
                var baseMatrix=GUI.matrix;
                for (int i=0;i<Mathf.RoundToInt(store.Taser.Progress*72);i++)
                {
                    GUI.matrix=baseMatrix*Matrix4x4.Rotate(Quaternion.Euler(0,0,i*5));
                    Panel(-2,-30,4,5,Yellow,1);
                }
                GUI.matrix=baseMatrix;
                DrawBolt();
                GUI.matrix=matrix;
                return;
            }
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
            else if (chase) DrawRunner(PoliceBlue);
            else Text(-30,-32,60,60,vision.Confirmed?"!":"?",43,color,TextAnchor.MiddleCenter,headline);
            GUI.matrix=matrix;
        }

        static void DrawRunner(Color ink)
        {
            var matrix=GUI.matrix;
            void Stroke(float x,float y,float endX,float endY)
            {
                var d=new Vector2(endX-x,endY-y);
                GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(x,y,0),
                    Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
                Panel(-2.25f,-2.25f,d.magnitude+4.5f,4.5f,ink,2.25f);
            }
            Panel(3,-17,8,8,ink,4);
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
