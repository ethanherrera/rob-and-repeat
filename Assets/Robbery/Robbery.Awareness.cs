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
            return AlphaLive ? AlphaUnobstructed(view.transform.position,head,player) :
                store.MarkerSight(view.transform.position,head);
        }

        internal struct MarkerTrack
        {
            object owner;
            float last,lastBlocked;
            bool overhead;
            Vector2 previous;

            // Switch to a bearing immediately, then require a clear view before returning.
            internal bool Above(object actor,bool clear,float now)
            {
                if (!clear) lastBlocked=now;
                else if (actor!=owner || now-last>.22f) lastBlocked=float.NegativeInfinity;
                return clear && now-lastBlocked>=.12f;
            }

            internal void Place(object actor,bool above,ref Vector2 point,float now)
            {
                float dt=now-last;
                if (actor==owner && above==overhead && dt<=.22f && dt>0 &&
                    (point-previous).sqrMagnitude<120*120)
                    point=Vector2.Lerp(previous,point,1-Mathf.Exp(-24*dt));
                previous=point;
                owner=actor;
                overhead=above;
                last=now;
            }
        }
        MarkerTrack[] markerTracks=new MarkerTrack[Store.SecuritySlot+1+16];
        Vector2[] markers=new Vector2[Store.SecuritySlot+1+16];

        void ReserveWitnessMarkers(int witnesses)
        {
            int count=Store.SecuritySlot+1+witnesses;
            if (count<=markerTracks.Length) return;
            System.Array.Resize(ref markerTracks,count);
            System.Array.Resize(ref markers,count);
        }
        int markerCount;

        float MarkerCeiling(float x,float w,float h)
        {
            float top=Mathf.Lerp(156,38,Mathf.InverseLerp(470,560,x+w));
            if (!district) top=Mathf.Max(top,Mathf.Lerp(156,38,
                Mathf.InverseLerp(38,128,Mathf.Abs(x)-TimerHalfWidth)));
            float right=ToastVisible ? 335 : store && store.Dispatch.Heat!=Crime.None ? 238 : 156;
            top=Mathf.Max(top,Mathf.Lerp(right,38,Mathf.InverseLerp(390,480,w-x)));
            return top-h;
        }

        bool PlaceMarker(int slot,object actor,bool above,ref Vector2 point,float h)
        {
            if ((uint)slot>=markerTracks.Length || markerCount>=markers.Length) return false;
            for(int i=0;i<markerCount;i++)
            {
                var gap=point-markers[i];
                if (Mathf.Abs(gap.x)>=90 || Mathf.Abs(gap.y)>=66) continue;
                float offset=gap.y<0 && markers[i].y>72-h || markers[i].y>h-108 ? -66 : 66;
                float blend=Mathf.InverseLerp(90,62,Mathf.Abs(gap.x));
                point.y=Mathf.SmoothStep(point.y,markers[i].y+offset,blend);
            }
            markerTracks[slot].Place(actor,above,ref point,Time.unscaledTime);
            markers[markerCount++]=point;
            return true;
        }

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

        void DrawCallMarker(Vector2 point,WitnessCall call)
        {
            int frame=Mathf.FloorToInt(call.RingProgress*63);
            var previous=GUI.color;
            GUI.color=Tint(new Color(1,.34f,.3f));
            GUI.DrawTextureWithTexCoords(new Rect(point.x-31,point.y-31,62,62),
                rings,new Rect(frame%8/8f,(7-frame/8)/8f,.125f,.125f));
            GUI.color=previous;
            GUI.DrawTexture(new Rect(point.x-19,point.y-19,38,38),callIcon,
                ScaleMode.ScaleToFit,true,0,Tint(Paper),0,0);
        }

        void DrawAwareness(float scale,Store.Witness witness,int index,bool sheltering=false)
        {
            bool sleeping=AlphaLive && witness.Health.KnockedOut && !witness.Health.Dead && witness.Inventory.Body;
            if ((!sleeping && witness.Health.Incapacitated) || witness.Gone || witness.Fleeing) return;
            var vision = witness.Vision;
            bool calling=store && !sleeping && witness.Dialing;
            bool handlingCash=witness.Activity==Store.WitnessActivity.HandlingCash;
            bool activity=sleeping || sheltering || witness.Restrained || calling || handlingCash || witness.Activity==Store.WitnessActivity.Surrendered;
            if (!activity && vision.Suspicion <= 0 && vision.AlertRemaining <= 0) return;

            var type=witness.Restrained ? MarkerType.Restrained : calling ? MarkerType.Calling :
                handlingCash ? MarkerType.HandlingCash : activity ? MarkerType.Downed : MarkerType.Awareness;
            var display=markerModes[(int)type];
            if (display==MarkerMode.Off) return;

            var world = sleeping ? witness.Inventory.Body.Center : witness.Head.position + Vector3.up*.4f;
            var pixel = view.WorldToScreenPoint(world);
            var point = new Vector2(pixel.x - Screen.width * .5f, Screen.height * .5f - pixel.y) / scale;
            // Leave a constant gap above the hair even across the store.
            point.y -= 43;
            float halfWidth = Screen.width / (2 * scale), halfHeight = Screen.height / (2 * scale);
            bool overhead=pixel.z>.45f && Mathf.Abs(point.x)<halfWidth-39 && point.y<halfHeight-35 &&
                pixel.y<Screen.height+scale*60;
            int slot=Store.SecuritySlot+1+index;
            if ((uint)slot>=markerTracks.Length) return;
            bool Visible() => sleeping ? AlphaUnobstructed(transform.position,world,player) : HeadVisible(witness);
            if (display==MarkerMode.Always)
                overhead=markerTracks[slot].Above(witness,overhead && Visible(),Time.unscaledTime);
            if (overhead)
            {
                point.y=Mathf.Max(point.y,MarkerCeiling(point.x,halfWidth,halfHeight));
                if (display==MarkerMode.Visible && !Visible()) return;
            }
            else if (display==MarkerMode.Visible || sleeping) return;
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
                if (direction.sqrMagnitude < .0001f) direction = Vector2.down;
                direction.Normalize();
                point = direction * (AlphaLive ? Mathf.Min(halfHeight-252,144) : Mathf.Min(halfHeight-64,112+index*76));
            }

            if (!PlaceMarker(slot,witness,overhead,ref point,halfHeight))
            {
                GUI.color=previous;
                return;
            }
            if (AlphaLive && !AlphaMarkerSpace(point,halfWidth,halfHeight,ToastVisible))
            {
                markerCount--;
                GUI.color=previous;
                return;
            }
            if (sleeping)
            {
                GUI.color=previous;
                DrawSleepMarker(point.x,point.y);
                return;
            }
            if (!overhead) DrawBearing(point+direction*49,direction,calling ? Coral : activity ? Mint : alert ? Orange : Paper);

            if (calling)
            {
                GUI.color=previous;
                DrawCallMarker(point,witness.BankGuard ? store.GuardCall : witness.Call);
                return;
            }
            int frame = activity ? 0 : alert ? 63 : Mathf.RoundToInt(Mathf.Clamp01(vision.Suspicion)*62);
            float radius = activity ? 31 : alert ? 30 + 6*Mathf.Clamp01((vision.AlertRemaining-.82f)/.18f) : 29;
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
                GUI.DrawTexture(new Rect(point.x-19,point.y-19,38,38),surrenderIcon,
                    ScaleMode.ScaleToFit,true,0,Tint(Mint),0,0);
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
