using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly MenuChoice[] AlphaChoices={MenuChoice.Resume,MenuChoice.Options,MenuChoice.Controls,MenuChoice.Abandon};
        bool alphaPicker;
        int alphaSelection, alphaPreviewIndex=-1;
        Texture2D alphaPreview;
        AlphaLevel alpha;
        internal AlphaLevel Visiting => alpha;
        AlphaLevel.Point alphaFocus, reading;
        GameObject alphaWorld;
        Material[] alphaPaints;
        float resetBelow;
        Vector3 titlePosition;
        Quaternion titleRotation;
        AmbientMode priorAmbient;
        Color priorAmbientLight;
        CameraClearFlags priorClear;
        float priorNear, priorFar, priorFov;

        void SelectAlphaLevels()
        {
            alphaPicker=true;
            pressedButton=null;
            menuPointer=Vector2.zero;
        }

        static Rect AlphaRow(int index) => new(-641,-127+index*76,401,66);
        static readonly Rect AlphaBack=new(-641,290,401,57);

        void UpdateAlphaPicker(Keyboard key, Mouse mouse)
        {
            if (key.escapeKey.wasPressedThisFrame || Pad.Back || MenuClick(AlphaBack,mouse))
            {
                alphaPicker=false;
                if (titleChoices==null) LoadTitleChoices();
                menuIndex=System.Array.IndexOf(titleChoices,MenuChoice.AlphaLevels);
                pressedButton=null;
                return;
            }
            alphaSelection=StepMenu(key,alphaSelection,AlphaLevel.Maps.Length);
            for (int i=0;i<AlphaLevel.Maps.Length;i++)
            {
                Rect rect=AlphaRow(i);
                if (!Pad.Active && rect.Contains(menuPointer) && mouse.delta.ReadValue()!=Vector2.zero)
                    alphaSelection=i;
                bool tour=alphaSelection==i && (key.spaceKey.wasPressedThisFrame || Pad.Triangle);
                if (!tour && !MenuClick(rect,mouse) && !(alphaSelection==i && Enter(key))) continue;
                if (menuClick) menuClick.Play();
                if(tour) EnterAlphaLevel(i);
                else EnterAlphaJob(i,UnityEngine.Random.Range(1,int.MaxValue));
                return;
            }
        }

        void DrawAlphaPicker(float w,float h)
        {
            Panel(-w,-h,2*w,2*h,new Color(.02f,.07f,.09f,.73f));
            GUI.DrawTexture(new Rect(-641,-325,92,15),stripes);
            Text(-530,-338,400,40,"ROB & REPEAT",21,Paper,Left,heavy);
            Text(-648,-299,890,104,"ALPHA LEVELS",88,Yellow,Left,headline);
            Text(-640,-204,1080,42,"Take what you can and extract. Alpha jobs don’t affect your career.",24,Paper,Left);
            for (int i=0;i<AlphaLevel.Maps.Length;i++)
            {
                bool current=alphaSelection==i;
                Rect rect=AlphaRow(i);
                Panel(rect.x,rect.y,rect.width,rect.height,current ? Yellow : Slate,7);
                Text(rect.x+22,rect.y,290,rect.height,AlphaLevel.Maps[i].label,31,current?Dark:Paper,Left,heavy);
                if (current) controls.Key(rect.xMax-90,rect.center.y,"ENTER",true);
            }
            Hint(323,-174,Pad.Active?"NORTH":"SPACE","Walkthrough",size:18);
            controls.Button(AlphaBack,"ESC","Main menu",Chip,AlphaBack.Contains(menuPointer));
            var selected=AlphaLevel.Maps[alphaSelection];
            if (alphaPreviewIndex!=alphaSelection)
            {
                alphaPreview=selected.Asset<Texture2D>("Preview.jpg");
                alphaPreviewIndex=alphaSelection;
            }
            Card(-199,-127,840,474);
            if (alphaPreview) GUI.DrawTexture(new Rect(-199,-127,840,366),alphaPreview,ScaleMode.ScaleAndCrop);
            Text(-171,264,760,57,selected.title,43,Paper,Left,headline);
        }

        internal void EnterAlphaLevel(int index)
        {
            var map=AlphaLevel.Maps[index];
            var data=AlphaLevel.Read(map);
            var prefab=map.Asset<GameObject>("World.fbx");
            if (data==null || !prefab)
            {
                Debug.LogError("Missing alpha level "+map.id);
                return;
            }
            alphaSelection=index;
            alpha=data;
            alphaWorld=alpha.Build(prefab,out alphaPaints);
            alphaWorld.name=map.title;
            resetBelow=alpha.spawn.y-3;
            foreach (var box in alpha.boxes)
                resetBelow=Mathf.Min(resetBelow,box.center.y-box.size.y*.5f-2);
            titlePosition=transform.position;
            titleRotation=transform.rotation;
            view=GetComponent<Camera>();
            priorNear=view.nearClipPlane;
            priorFar=view.farClipPlane;
            priorFov=view.fieldOfView;
            priorClear=view.clearFlags;
            priorAmbient=RenderSettings.ambientMode;
            priorAmbientLight=RenderSettings.ambientLight;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.78f,.81f,.86f);
            view.clearFlags=CameraClearFlags.Skybox;
            view.nearClipPlane=.08f;
            view.farClipPlane=300;
            view.fieldOfView=WalkFov;
            if (titleScreen && shopMusic) shopMusic.Pause();
            CreateWalker(alpha.spawn);
            PlaceVisitor(alpha.spawn,alpha.yaw);
            pressedButton=null;
            ignoreLookUntil=Time.frameCount+2;
        }

        internal void PlaceVisitor(Vector3 feet,float heading,float tilt=0)
        {
            motion.ResetTravel();
            crouched=sprinting=false;
            alphaFocus=reading=null;
            player.enabled=false;
            ResizePlayer(StandingHeight);
            yaw=heading;
            pitch=tilt;
            player.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,yaw,0));
            transform.localPosition=Vector3.up*1.62f;
            transform.localRotation=Quaternion.Euler(pitch,0,0);
            player.enabled=true;
        }

        internal void LeaveAlphaLevel()
        {
            if (!alphaWorld) return;
            if (AlphaLive && !PracticeJob)
            {
                // Regular travel owns the player, weapons and scene lifetime.
                StopMapSystems();
                FreeMapMaterials();
                alphaJob=null;
                return;
            }
            if (AlphaLive) StopAlphaJob();
            if (shopMusic) shopMusic.UnPause();
            view.nearClipPlane=priorNear;
            view.farClipPlane=priorFar;
            view.fieldOfView=priorFov;
            view.clearFlags=priorClear;
            RenderSettings.ambientLight=priorAmbientLight;
            RenderSettings.ambientMode=priorAmbient;
            transform.SetParent(null);
            transform.SetPositionAndRotation(titlePosition,titleRotation);
            player.enabled=false;
            alphaWorld.SetActive(false);
            Destroy(player.gameObject);
            Destroy(alphaWorld);
            FreeMapMaterials();
            player=null;
            alphaWorld=null;
            alphaPaints=null;
            alpha=null;
            alphaFocus=reading=null;
            motion=default;
            crouched=sprinting=false;
            yaw=pitch=0;
            SelectAlphaLevels();
        }

        void FreeMapMaterials()
        {
            foreach (var paint in alphaPaints) Destroy(paint);
            if (alpha.Atlas) Destroy(alpha.Atlas);
        }

        void WalkAlpha(Keyboard key,Mouse mouse)
        {
            if (key.escapeKey.wasPressedThisFrame || Pad.Pause)
            {
                LeaveAlphaLevel();
                return;
            }
            if (key.rKey.wasPressedThisFrame || Pad.Triangle)
            {
                alpha.ResetMechanisms();
                PlaceVisitor(alpha.spawn,alpha.yaw);
                return;
            }
            ReadLook(mouse);
            transform.localRotation=Quaternion.Euler(pitch,0,0);
            Walk(key,false);
            UpdateEye();
            UpdateFov();
            if (player.transform.position.y<resetBelow)
            {
                PlaceVisitor(alpha.spawn,alpha.yaw);
                return;
            }
            alpha.Advance(Time.deltaTime,player);
            alphaFocus=alpha.Focus(player.transform.position,transform);
            if (reading!=alphaFocus) reading=null;
            if (alphaFocus==null || !(key.eKey.wasPressedThisFrame || Pad.Interact)) return;
            if (alphaFocus is AlphaLevel.Mechanism action) action.Toggle(player);
            else if (alphaFocus.Travel) PlaceVisitor(alphaFocus.to,alphaFocus.yaw);
            else reading=reading==alphaFocus ? null : alphaFocus;
        }

        void DrawAlphaVisit(float w,float h)
        {
            InteractionUI.Crosshair();
            Panel(-w+24,-h+24,362,52,Chip,7);
            Hint(-w+39,-h+50,Pad.Active?"PAUSE":"ESC","Levels",size:18);
            Hint(-w+224,-h+50,Pad.Active?"NORTH":"R","Restart",size:18);
            if (reading!=null) DrawInspection(h);
            else if (alphaFocus is AlphaLevel.Mechanism action)
            {
                if (!action.Moving) controls.Prompt(h-83,action.Prompt);
            }
            else if (alphaFocus!=null)
                controls.Prompt(h-83,alphaFocus.Travel ? alphaFocus.label : "Inspect "+alphaFocus.label);
        }

        void DrawInspection(float h)
        {
            Card(-530,h-145,1060,116);
            Text(-501,h-139,760,50,reading.label,31,Yellow,Left,headline);
            Text(-501,h-86,1005,44,reading.detail,21,Paper,Left);
            Hint(390,h-114,"E","Close",size:19);
        }
    }
}
