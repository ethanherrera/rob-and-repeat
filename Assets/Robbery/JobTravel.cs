using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    // One instance per scene. Travel and arrival timing also work on the paused results screen.
    internal sealed class JobTravel
    {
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
            string destination = home ? "Garage" : "Prototype";
#if UNITY_EDITOR
            // A running Editor can retain the old scene list after a workspace update.
            load = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                $"Assets/Scenes/{destination}.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            load = SceneManager.LoadSceneAsync(destination);
#endif
            if (load != null) load.allowSceneActivation = false;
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
            Text(new Rect(-500,-43,1000,112),home ? "GARAGE" : "CORNER SHOP",display,94,Paper,true);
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
            float x = 49-w-18*(1-alpha), y = h-188;
            GUI.DrawTexture(new Rect(-w,h-320,2*w,320),fade,ScaleMode.StretchToFill,true,0,
                Tint(new Color(.01f,.04f,.04f,.81f)),0,0);
            GUI.DrawTexture(new Rect(x,y,94,10),stripes);
            Text(new Rect(x,y+20,540,30),garage ? "B A C K   A T   T H E   H I D E O U T" : "J O B   S T A R T E D",bold,18,Yellow);
            Text(new Rect(x,y+46,640,94),garage ? "GARAGE" : "CORNER SHOP",display,82,Paper);
            GUI.color = previous;
        }

        void Step(float y,string title,string description,bool exit)
        {
            Box(-267,y,44,44,Slate,7);
            if (exit)
            {
                Box(-257,y+11,3,22,Yellow);
                Box(-257,y+11,13,3,Yellow);
                Box(-257,y+30,13,3,Yellow);
                Text(new Rect(-251,y+2,26,38),">",bold,26,Yellow,true);
            }
            else GUI.DrawTexture(new Rect(-259,y+8,28,28),flag,ScaleMode.ScaleToFit,true,0,Tint(Yellow),0,0);
            Text(new Rect(-205,y-3,440,21),title,bold,15,Muted);
            Text(new Rect(-205,y+17,475,32),description,body,22,Paper);
        }

        bool Button(Rect r,string key,string title,bool primary)
        {
            Color fill = primary ? Yellow : Slate;
            Color ink = primary ? Dark : Paper;
            Box(r.x,r.y,r.width,r.height,r.Contains(Event.current.mousePosition) ? Color.Lerp(fill,Paper,.16f) : fill,6);
            float x = r.center.x-(primary ? 87 : 76);
            float width = primary ? 74 : 49;
            Box(x,r.center.y-16,width,32,ink,5);
            Text(new Rect(x,r.center.y-16,width,32),key,bold,17,primary ? Paper : Dark,true);
            Text(new Rect(x+width+12,r.y,130,r.height),title,body,21,ink);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        internal void DrawBrief(float w,float h,System.Action cancel)
        {
            Box(-w,-h,2*w,2*h,new Color(.01f,.04f,.04f,.86f));
            Box(-299,-274,598,548,Dark,10);
            GUI.DrawTexture(new Rect(-299,-274,598,253),shop,ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(new Rect(-299,-201,598,180),fade,ScaleMode.StretchToFill,true,0,
                Tint(new Color(.01f,.04f,.04f,.97f)),0,0);
            Box(-269,-250,119,34,Yellow,3);
            Text(new Rect(-269,-250,119,34),"NEXT JOB",bold,16,Dark,true);
            Text(new Rect(-267,-126,534,90),"CORNER SHOP",display,69,Paper);
            Step(10,"O B J E C T I V E","Take cash from the register.",false);
            Box(-246,58,2,19,Slate);
            Step(82,"E S C A P E","Reach the yellow marker outside the shop.",true);
            Box(-267,153,534,1,Slate);
            if (Button(new Rect(-267,179,190,62),"ESC","Stay here",false)) cancel();
            if (Button(new Rect(-61,179,328,62),"ENTER","Start job",true)) Begin(false);
        }
    }
}
