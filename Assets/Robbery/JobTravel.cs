using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    // One instance per scene. Travel and arrival timing also work on the paused results screen.
    internal sealed class JobTravel
    {
        // Draw once per visit. All map and interaction paths use the chosen end.
        internal static (T arrival,T extraction) AssignEnds<T>(T first,T second,int roll) =>
            (roll & 1)==0 ? (first,second) : (second,first);

        internal static bool AtExit(Vector3 position,Vector3 extraction)
        {
            var delta=position-extraction;
            delta.y=0;
            return delta.sqrMagnitude<=2.89f;
        }

        const float TravelSeconds = 1.65f;
        static readonly Color Dark = new Color32(19,34,36,255);
        static readonly Color Paper = new Color32(255,245,222,255);
        static readonly Color Yellow = new Color32(255,202,72,255);
        static readonly Color Muted = new Color32(180,195,188,255);
        static readonly Color Slate = new Color32(43,60,62,255);
        readonly Font body = Resources.Load<Font>("JobUI/Barlow-SemiBold");
        readonly Font bold = Resources.Load<Font>("JobUI/Barlow-ExtraBold");
        readonly Font display = Resources.Load<Font>("JobUI/BarlowCondensed-ExtraBoldItalic");
        readonly Texture2D stripes = Resources.Load<Texture2D>("JobUI/Stripes");
        readonly Texture2D fade = Resources.Load<Texture2D>("JobUI/TravelFade");
        readonly Texture2D flag = Resources.Load<Texture2D>("JobUI/Flag");
        readonly Texture2D shop = Resources.Load<Texture2D>("JobUI/ShopFront");
        readonly Texture2D royale = Resources.Load<Texture2D>("JobUI/RoyaleBrief");
        readonly Texture2D market = Resources.Load<Texture2D>("JobUI/EightTwelve");
        readonly Texture2D district = Resources.Load<Texture2D>("JobUI/MissionBendBrief");
        float arrived;
        Camera destinationCamera;
        int readyFrames;
        int lastRenderFrame = -1;
        GUIStyle label;
        AsyncOperation load;
        bool home;
        float departed;

        internal JobTravel(Camera camera, bool garage)
        {
            destinationCamera = camera;
            home = garage;
            RenderPipelineManager.endCameraRendering += CameraRendered;
        }

        internal bool Loading => load != null || destinationCamera != null;
        float Progress => load == null ? .95f : Mathf.Clamp01((Time.unscaledTime-departed)/TravelSeconds);

        static bool CompilingShaders
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.ShaderUtil.anythingCompiling;
#else
                return false;
#endif
            }
        }

        // Scene activation precedes Start and the first URP render. Only count the
        // player's camera, never the Editor's Scene view or an asset preview.
        void CameraRendered(ScriptableRenderContext context, Camera camera)
        {
            if (camera != destinationCamera || lastRenderFrame == Time.frameCount) return;
            lastRenderFrame = Time.frameCount;
            readyFrames = CompilingShaders ? 0 : readyFrames + 1;
        }

        internal void Begin(bool toGarage)
        {
            if (Loading) return;
            home = toGarage;
            departed = Time.unscaledTime;
            load = LoadScene(home ? "Garage" : "Prototype");
            if (load != null) load.allowSceneActivation = false;
        }

        internal static AsyncOperation LoadScene(string destination)
        {
#if UNITY_EDITOR
            // A running Editor can retain the old scene list after a workspace update.
            return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                $"Assets/Scenes/{destination}.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            return SceneManager.LoadSceneAsync(destination);
#endif
        }

        internal void Tick()
        {
            if (load != null)
            {
                if (Progress >= 1) Release();
                return;
            }

            // Reveal in Update, after two distinct frames have finished behind the cover.
            if (CompilingShaders) readyFrames = 0;
            if (readyFrames < 2) return;
            Release();
            arrived = Time.unscaledTime;
        }

        // Don't block the async scene queue if the owner is disabled during travel.
        internal void Release()
        {
            RenderPipelineManager.endCameraRendering -= CameraRendered;
            destinationCamera = null;
            if (load != null && !load.allowSceneActivation) load.allowSceneActivation = true;
        }

        static Color Tint(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

        static void Box(float x,float y,float w,float h,Color c,float radius=0)
        {
            if (w > 0 && h > 0)
                GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(c),0,radius);
        }

        void Text(Rect r,string value,Font font,int size,Color color,bool center=false)
        {
            label ??= new GUIStyle();
            label.font = font;
            label.fontSize = size;
            label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            label.normal.textColor = label.hover.textColor = Tint(color);
            GUI.Label(r,value,label);
        }

        internal void DrawTravel(float w,float h)
        {
            Box(-w,-h,2*w,2*h,Dark);
            GUI.DrawTexture(new Rect(-37,-115,74,9),stripes);
            Text(new Rect(-350,-80,700,32),load == null ? "L O A D I N G" : home ? "R E T U R N I N G   T O" : "H E A D I N G   T O",bold,18,Yellow,true);
            Text(new Rect(-500,-43,1000,112),home ? "GARAGE" : GameSession.JobName,display,94,Paper,true);
            Box(-96,105,192,2,Slate);
            Box(-102,100,12,12,Paper,6);
            Box(90,100,12,12,Yellow,6);
            Box(-90+180*Progress,102,8,8,Yellow,4);
            float fraction = load == null ? .95f : Mathf.Min(.95f * Progress, load.progress);
            Box(-w,h-5,2*w*fraction,5,Yellow);
        }

        internal void DrawArrival(bool garage,float w,float h)
        {
            float t = Time.unscaledTime-arrived;
            if (t >= 2.6f) return;
            Color previous = GUI.color;
            float alpha = Mathf.SmoothStep(0,1,t/.32f)*Mathf.SmoothStep(0,1,(2.6f-t)/.46f);
            GUI.color = new Color(1,1,1,alpha);
            float x = 49-w-18*(1-alpha), y = h-282;
            GUI.DrawTexture(new Rect(-w,h-414,2*w,414),fade,ScaleMode.StretchToFill,true,0,
                Tint(new Color(.01f,.04f,.04f,.81f)),0,0);
            GUI.DrawTexture(new Rect(x,y,94,10),stripes);
            Text(new Rect(x,y+20,540,30),garage ? "B A C K   A T   T H E   H I D E O U T" : GameSession.Selected==GameSession.Job.MissionBend || GameSession.MapIndex>=0 ? "F R E E   R O A M" : "J O B   S T A R T E D",bold,18,Yellow);
            Text(new Rect(x,y+46,640,94),garage ? "GARAGE" : GameSession.JobName,display,GameSession.JobName.Length>14 ? 62 : 82,Paper);
            GUI.color = previous;
        }

        void Step(float y,string title,string description,bool exit)
        {
            Box(BriefX-267,y,44,44,Slate,7);
            if (exit)
            {
                Box(BriefX-257,y+11,3,22,Yellow);
                Box(BriefX-257,y+11,13,3,Yellow);
                Box(BriefX-257,y+30,13,3,Yellow);
                Text(new Rect(BriefX-251,y+2,26,38),">",bold,26,Yellow,true);
            }
            else GUI.DrawTexture(new Rect(BriefX-259,y+8,28,28),flag,ScaleMode.ScaleToFit,true,0,Tint(Yellow),0,0);
            Text(new Rect(BriefX-205,y-3,440,21),title,bold,15,Muted);
            Text(new Rect(BriefX-205,y+17,475,32),description,body,22,Paper);
        }

        internal void DrawExitWarning(Robbery ui,bool garage, System.Action cancel, System.Action confirm)
        {
            Box(-312,-177,624,354,Dark,10);
            GUI.DrawTexture(new Rect(-277,-143,74,9),stripes);
            Text(new Rect(-278,-126,556,77),garage ? "LEAVE THE GARAGE?" : "LEAVE THE JOB?",display,58,Paper);
            Text(new Rect(-276,-42,552,38),"You left something on the ground.",bold,23,Robbery.Coral);
            Text(new Rect(-276,3,552,38),"Anything you leave behind will be discarded.",body,22,Paper);
            Box(-276,65,552,1,Slate);
            if (ui.ActionButton(new Rect(-276,84,212,60),"ESC","Stay here",Slate)) cancel();
            else if (ui.ActionButton(new Rect(-48,84,324,60),"ENTER","Discard and leave",Yellow,true)) confirm();
        }

        const float BriefX=186;
        readonly string[] shortcuts={"1","2","3","4","5","6"};
        Texture2D picture;
        int pictured=-2;

        internal void DrawBrief(Robbery ui,float w,float h,System.Action cancel,System.Action start)
        {
            Box(-w,-h,2*w,2*h,new Color(.01f,.04f,.04f,.86f));
            for (int i=0;i<=AlphaLevel.Maps.Length;i++)
            {
                var job=GameSession.Destination(i);
                bool active=job==GameSession.Selected;
                var title=i==0 ? "San Rosario" : AlphaLevel.Maps[i-1].label;
                if (ui.ActionButton(new Rect(-485,-218+82*i,345,71),Pad.Active ? null : shortcuts[i],
                    title,active ? Yellow : Slate,active)) ui.SelectJob(job);
            }
            int map=GameSession.MapIndex;
            if (map!=pictured)
            {
                pictured=map;
                picture=map<0 ? district : AlphaLevel.Maps[map].Asset<Texture2D>("Preview.jpg");
            }
            Box(BriefX-299,-229,598,503,Dark,10);
            GUI.DrawTexture(new Rect(BriefX-299,-219,598,198),picture,ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(new Rect(BriefX-299,-201,598,180),fade,ScaleMode.StretchToFill,true,0,
                Tint(new Color(.01f,.04f,.04f,.97f)),0,0);
            Box(BriefX-269,-204,119,34,Yellow,3);
            Text(new Rect(BriefX-269,-204,119,34),"FREE ROAM",bold,16,Dark,true);
            Text(new Rect(BriefX-267,-126,534,90),GameSession.JobName,display,GameSession.JobName.Length>14 ? 53 : 69,Paper);
            Step(10,"O B J E C T I V E","Choose your targets.",false);
            Box(BriefX-246,58,2,19,Slate);
            Step(82,"E S C A P E",Pad.Active?"Clear Heat and find your exit on the map.":"Clear Heat and find your exit on the map (M).",true);
            Box(BriefX-267,153,534,1,Slate);
            if (ui.ActionButton(new Rect(BriefX-267,179,190,62),"ESC","Stay here",Slate)) cancel();
            if (ui.ActionButton(new Rect(BriefX-61,179,328,62),"ENTER","Leave garage",Yellow,true)) start();
        }
    }
}
