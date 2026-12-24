using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RobAndRepeat
{
    // Desktop preferences live outside career saves. Never resize the Editor's Game view.
    internal static class DisplaySettings
    {
        const string Windowed = "Display.Windowed", Width = "Display.Width", Height = "Display.Height";
        const string Scale = "Display.RenderPercent", Samples = "Display.Samples", Sync = "Display.VSync";
        static readonly int[] Percentages = { 50, 67, 75, 85, 100 };
        static readonly int[] SampleCounts = { 1, 2, 4 };
        internal static readonly string[] Names = { "Display mode", "3D resolution", "Anti-aliasing", "VSync", "Gore" };
        const string GoreKey="Display.Gore";
        internal static int Gore { get; private set; }=2;
        static bool windowed, vsync;
        static int percent, samples;
        static bool Live => !Application.isEditor && !Application.isBatchMode;

        internal static Vector2Int WindowSize(int width,int height,int savedWidth,int savedHeight)
        {
            int maxWidth=Mathf.Max(1,width*95/100), maxHeight=Mathf.Max(1,height*90/100);
            if (savedWidth<=0 || savedHeight<=0)
                return new Vector2Int(Mathf.Max(1,width*4/5),Mathf.Max(1,height*4/5));
            return new Vector2Int(Mathf.Clamp(savedWidth,Mathf.Min(800,maxWidth),maxWidth),
                Mathf.Clamp(savedHeight,Mathf.Min(450,maxHeight),maxHeight));
        }

        internal static int Select(int[] choices,int value,int step,int fallback)
        {
            int index=System.Array.IndexOf(choices,value);
            if (index<0) index=System.Array.IndexOf(choices,fallback);
            return choices[(index+step+choices.Length)%choices.Length];
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            Gore=Mathf.Clamp(PlayerPrefs.GetInt(GoreKey,2),0,2);
            windowed=PlayerPrefs.GetInt(Windowed,0)==1;
            percent=Select(Percentages,PlayerPrefs.GetInt(Scale,100),0,100);
            samples=Select(SampleCounts,PlayerPrefs.GetInt(Samples,2),0,2);
            vsync=PlayerPrefs.GetInt(Sync,1)==1;
            if (!Live) return;
            ApplyMode();
            ApplyGraphics();
            Application.quitting+=RememberWindow;
        }

        static void RememberWindow()
        {
            if (!Live || !windowed || Screen.fullScreen || Screen.width<=0 || Screen.height<=0) return;
            PlayerPrefs.SetInt(Width,Screen.width);
            PlayerPrefs.SetInt(Height,Screen.height);
        }

        static void ApplyMode()
        {
            if (!Live) return;
            var display=Screen.mainWindowDisplayInfo;
            int width=display.width, height=display.height;
            if (width<=0 || height<=0)
            {
                width=Display.main.systemWidth;
                height=Display.main.systemHeight;
            }
            var size=windowed ? WindowSize(width,height,PlayerPrefs.GetInt(Width),PlayerPrefs.GetInt(Height))
                : new Vector2Int(width,height);
            if (size.x>0 && size.y>0)
                Screen.SetResolution(size.x,size.y,windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        }

        static void ApplyGraphics()
        {
            if (!Live) return;
            QualitySettings.vSyncCount=vsync ? 1 : 0;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                pipeline.renderScale=percent/100f;
                pipeline.msaaSampleCount=samples;
            }
        }

        internal static void ConfigureCamera(Camera camera)
        {
            if (!Live || !camera) return;
            // Use one AA method in every scene, including the dynamically created garage view.
            camera.allowMSAA=true;
            if (camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                data.antialiasing=AntialiasingMode.None;
        }

        internal static string Description(int index) => index switch
        {
            0 => "Fullscreen uses your display’s native resolution.",
            1 => "Lower the 3D resolution to improve frame rate. UI stays sharp.",
            2 => "Smooth jagged edges. Higher settings use more GPU power.",
            4 => "Controls blood and dismemberment on new hits.",
            _ => "Sync frames with your display to reduce screen tearing."
        };

        internal static string Value(int index) => index switch
        {
            0 => windowed ? "Windowed" : "Fullscreen",
            1 => percent==100 ? "Native" : percent+"%",
            2 => samples==1 ? "Off" : samples+"× MSAA",
            4 => Gore==0 ? "Off" : Gore==1 ? "Blood only" : "Full",
            _ => vsync ? "On" : "Off"
        };

        internal static void Change(int index,int step)
        {
            switch (index)
            {
                case 0:
                    RememberWindow();
                    windowed=!windowed;
                    PlayerPrefs.SetInt(Windowed,windowed ? 1 : 0);
                    ApplyMode();
                    break;
                case 1:
                    percent=Select(Percentages,percent,step,100);
                    PlayerPrefs.SetInt(Scale,percent);
                    ApplyGraphics();
                    break;
                case 2:
                    samples=Select(SampleCounts,samples,step,2);
                    PlayerPrefs.SetInt(Samples,samples);
                    ApplyGraphics();
                    break;
                case 4:
                    Gore=(Gore+step+3)%3;
                    PlayerPrefs.SetInt(GoreKey,Gore);
                    break;
                case 3:
                    vsync=!vsync;
                    PlayerPrefs.SetInt(Sync,vsync ? 1 : 0);
                    ApplyGraphics();
                    break;
            }
        }
    }
}
