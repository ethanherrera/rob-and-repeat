using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Color Orange = new Color32(255, 119, 71, 255);
        static readonly Color Ink = new Color32(32, 23, 17, 245);

        enum MarkerType { Downed, Restrained, Awareness, Calling, HandlingCash }
        enum MarkerMode { Visible, Always, Off }
        readonly MarkerMode[] markerModes=new MarkerMode[5];

        static string MarkerKey(MarkerType type) => "Notifications."+type;

        void LoadNotifications()
        {
            for (int i=0;i<markerModes.Length;i++)
            {
                var type=(MarkerType)i;
                var fallback=type is MarkerType.Downed or MarkerType.Restrained ? MarkerMode.Visible : MarkerMode.Always;
                markerModes[i]=(MarkerMode)Mathf.Clamp(PlayerPrefs.GetInt(MarkerKey(type),(int)fallback),0,2);
            }
        }

        bool HeadVisible(Store.Witness witness)
        {
            var head=witness.Head.position;
            var screen=view.WorldToViewportPoint(head);
            if (screen.z<=view.nearClipPlane || screen.z>=view.farClipPlane ||
                screen.x<0 || screen.x>1 || screen.y<0 || screen.y>1) return false;
            return !Physics.Linecast(view.transform.position,head,out var hit,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.collider==witness.Body;
        }

        readonly Vector2[] markers=new Vector2[6+PoliceDispatch.MaxSquadSize];
        int markerCount;

        void DrawConversation(float scale)
        {
            var speaker=store.Speaker;
            if (speaker==null || !HeadVisible(speaker)) return;
            var mouth=speaker.Mouth;
            var pixel=view.WorldToScreenPoint(mouth);
            if (pixel.z<.4f || pixel.z>11) return;
            float side=Vector3.Dot(view.transform.right,store.Listener.Pivot.position-mouth)<0 ? -1 : 1;
            var point=new Vector3(pixel.x-Screen.width*.5f,Screen.height*.5f-pixel.y)/scale;
            var prior=GUI.matrix;
            float size=Mathf.Clamp(5/pixel.z,.65f,1.25f);
            for(int i=-1;i<=1;i++)
            {
                float length=(i==0 ? 11 : 7)+2*Mathf.Sin(Time.time*14+i);
                GUI.matrix=prior*Matrix4x4.TRS(point,Quaternion.Euler(0,0,i*28),new Vector3(side*size,size,1));
                Panel(6,-2.5f,length+2,5,Ink,2);
                Panel(7,-1.5f,length,3,Paper,1.5f);
            }
            GUI.matrix=prior;
        }

        void DrawAwareness(float scale,Store.Witness witness,int index)
        {
            if (witness.Health.Dead || witness.Gone || witness.Fleeing) return;
            var vision = witness.Vision;
            bool calling=witness.Call.Calling;
            bool handlingCash=witness.Activity==Store.WitnessActivity.HandlingCash;
            bool activity=witness.Restrained || calling || handlingCash || witness.Activity==Store.WitnessActivity.Surrendered;
            if (!activity && vision.Suspicion <= 0 && vision.AlertRemaining <= 0) return;

            var type=witness.Restrained ? MarkerType.Restrained : calling ? MarkerType.Calling :
                handlingCash ? MarkerType.HandlingCash : activity ? MarkerType.Downed : MarkerType.Awareness;
            var display=markerModes[(int)type];
            if (display==MarkerMode.Off) return;

            var world = witness.Head.position + Vector3.up*.4f;
            var pixel = view.WorldToScreenPoint(world);
            var point = new Vector2(pixel.x - Screen.width * .5f, Screen.height * .5f - pixel.y) / scale;
            // Leave a constant gap above the hair even across the store.
            point.y -= 43;
            float halfWidth = Screen.width / (2 * scale), halfHeight = Screen.height / (2 * scale);
            bool overhead = pixel.z > view.nearClipPlane &&
                Mathf.Abs(point.x) < halfWidth - 55 && Mathf.Abs(point.y) < halfHeight - 35;
            if (overhead && point.y < -halfHeight + 156 &&
                (point.x < -halfWidth + 470 || point.x > halfWidth - 390 || Mathf.Abs(point.x) < TimerHalfWidth + 38))
                overhead = false;
            if (overhead && (ToastVisible || store.Dispatch.Heat!=Crime.None) && point.y < -halfHeight + 280 + (ToastVisible ? 100 : 0) &&
                point.x > halfWidth - ToastWidth - 77) overhead = false;
            // Never turn a hidden overhead marker into a compass bearing.
            if (display==MarkerMode.Visible && (!overhead || !HeadVisible(witness))) return;
            bool alert = vision.Confirmed;
            Color previous = GUI.color;
            float opacity = !activity && alert ? Mathf.Clamp01(vision.AlertRemaining / .22f) : 1;
            GUI.color = new Color(1, 1, 1, opacity);

            Vector2 direction=Vector2.zero;
            if (!overhead)
            {
                // Behind the camera, projection mirrors left and right. Use a horizontal
                // compass bearing there, with directly behind always pointing down.
                var local = player.transform.InverseTransformDirection(world - transform.position);
                direction = new Vector2(local.x, -local.z);
                if (local.z > 0 && pixel.z > view.nearClipPlane)
                    direction = point;
                if (direction.sqrMagnitude < .0001f) direction = Vector2.down;
                direction.Normalize();
                point = direction * (112+index*76);
            }

            // Keep adjacent callers legible even when two bearings coincide.
            for (int j=0;j<markerCount;j++)
            {
                Vector2 gap=point-markers[j];
                if (Mathf.Abs(gap.x)>=106 || Mathf.Abs(gap.y)>=68) continue;
                point.y=markers[j].y+(markers[j].y>halfHeight-105 ? -72 : 72);
                if (j>0 && Mathf.Abs(point.y-markers[0].y)<68)
                    point.x+=point.x>0 ? -110 : 110;
            }
            markers[markerCount++]=point;
            if (!overhead) DrawBearing(point+direction*49,direction,calling ? Coral : activity ? Mint : alert ? Orange : Paper);

            int frame = calling ? Mathf.FloorToInt(witness.Call.RingProgress*63) :
                activity ? 0 : alert ? 63 : Mathf.RoundToInt(Mathf.Clamp01(vision.Suspicion)*62);
            float radius = activity ? 31 : alert ? 30 + 6*Mathf.Clamp01((vision.AlertRemaining-.82f)/.18f) : 29;
            if (calling) GUI.color=Tint(new Color(1,.34f,.3f));
            GUI.DrawTextureWithTexCoords(new Rect(point.x-radius,point.y-radius,2*radius,2*radius),
                rings,new Rect(frame%8/8f,(7-frame/8)/8f,.125f,.125f));
            if (activity)
            {
                GUI.color=previous;
                if (witness.Restrained)
                {
                    GUI.DrawTexture(new Rect(point.x-20,point.y-20,40,40),restrainedIcon,ScaleMode.ScaleToFit);
                    return;
                }
                if (handlingCash)
                {
                    Text(point.x-31,point.y-33,62,62,"$",45,Mint,TextAnchor.MiddleCenter,heavy);
                    return;
                }
                GUI.DrawTexture(new Rect(point.x-19,point.y-19,38,38),calling?callIcon:surrenderIcon,
                    ScaleMode.ScaleToFit,true,0,Tint(calling?Paper:Mint),0,0);
                return;
            }
            Text(point.x-radius,point.y-radius-2,2*radius,2*radius,alert?"!":"?",(int)(radius*1.38f),
                alert?Orange:Yellow,TextAnchor.MiddleCenter,headline);
            GUI.color = previous;
        }

        static void DrawBearing(Vector2 tip, Vector2 direction, Color color)
        {
            var matrix = GUI.matrix;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90;
            for (int side = -1; side <= 1; side += 2)
            {
                GUI.matrix = matrix * Matrix4x4.TRS(tip, Quaternion.Euler(0,0,angle + side*52), Vector3.one);
                GUI.DrawTexture(new Rect(-3,-3,6,19), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tint(Ink), 0, 3);
                GUI.DrawTexture(new Rect(-1.5f,-1.5f,3,16), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tint(color), 0, 1.5f);
            }
            GUI.matrix = matrix;
        }
    }
}
