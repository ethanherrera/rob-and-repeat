using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Capture once per pause. Downsampling avoids a full-resolution blur on every frame.
        RenderTexture backdrop;
        bool capturing;
        System.Collections.IEnumerator CaptureBackdrop()
        {
            capturing=true;
            yield return new WaitForEndOfFrame();
            capturing=false;
            if (mode==ScreenMode.Playing || !isActiveAndEnabled) yield break;
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGBA32,true);
            frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
            frame.Apply(true,true);
            backdrop=RenderTexture.GetTemporary(Mathf.Max(1,Screen.width/14),Mathf.Max(1,Screen.height/14),0);
            backdrop.filterMode=FilterMode.Bilinear;
            Graphics.Blit(frame,backdrop);
            Destroy(frame);
        }

        void ReleaseBackdrop()
        {
            if (backdrop) RenderTexture.ReleaseTemporary(backdrop);
            backdrop=null;
        }

        void DrawBackdrop(float w,float h)
        {
            if (backdrop) GUI.DrawTexture(new Rect(-w,-h,2*w,2*h),backdrop,ScaleMode.StretchToFill,false);
            Panel(-w,-h,2*w,2*h,new Color(.025f,.075f,.08f,.92f));
        }

        static readonly string[] ControlKeys={"WASD","SHIFT","C","SPACE","E","F","1 / 2","LMB / RMB","R","TAB"};
        static readonly string[] ControlNames={"Move","Toggle sprint while moving forward","Toggle crouch","Jump",
            "Interact / hold to collect","Threaten cashier","Switch weapons","Primary / secondary attack","Reload","Backpack"};

        bool settingsOpen;
        static readonly Rect MasterTrack = new(-235,-100,470,44);
        static readonly Rect EffectsTrack = new(-235,1,470,44);
        static readonly Rect MusicTrack = new(-235,102,470,44);

        void CloseSettings()
        {
            settingsOpen=false;
            pressedButton=null;
            PlayerPrefs.Save();
        }

        void UpdateVolumeSliders(UnityEngine.InputSystem.Mouse mouse)
        {
            var button=mouse.leftButton;
            if (button.wasPressedThisFrame)
            {
                if (MasterTrack.Contains(menuPointer)) pressedButton=MasterTrack;
                else if (EffectsTrack.Contains(menuPointer)) pressedButton=EffectsTrack;
                else if (MusicTrack.Contains(menuPointer)) pressedButton=MusicTrack;
            }
            if (pressedButton!=MasterTrack && pressedButton!=EffectsTrack && pressedButton!=MusicTrack) return;
            var track=pressedButton.Value;
            float value=Mathf.Round(Mathf.InverseLerp(track.xMin,track.xMax,menuPointer.x)*100)/100f;
            if (track==MasterTrack && value!=SpatialSound.Master) SpatialSound.SetMaster(value);
            if (track==EffectsTrack && value!=SpatialSound.Effects) SpatialSound.SetEffects(value);
            if (track==MusicTrack && value!=MusicLevel)
            {
                MusicLevel=value;
                PlayerPrefs.SetFloat(SceneMusic.Key,value);
            }
            if (button.wasReleasedThisFrame) pressedButton=null;
        }

        void DrawVolume(Rect track,string title,float value)
        {
            float y=track.center.y;
            Text(track.x,y-59,340,36,title,21,Paper,Left);
            Text(track.xMax-100,y-59,100,36,Mathf.RoundToInt(value*100)+"%",21,Mint,Right,heavy);
            Panel(track.x,y-5,track.width,10,Slate,5);
            if (value>0) Panel(track.x,y-5,track.width*value,10,Mint,5);
            bool active=pressedButton==track || track.Contains(menuPointer);
            Panel(track.x+track.width*value-9,y-13,18,26,active?Yellow:Paper,5);
        }

        void DrawPause()
        {
            if (settingsOpen)
            {
                Card(-272,-288,544,576);
                GUI.DrawTexture(new Rect(-235,-254,74,9),stripes);
                Text(-235,-238,470,72,"SETTINGS",58,Paper,Left,headline);
                DrawVolume(MasterTrack,"Master volume",SpatialSound.Master);
                DrawVolume(EffectsTrack,"Sound effects",SpatialSound.Effects);
                DrawVolume(MusicTrack,"Music",MusicLevel);
                if (ActionButton(new Rect(-235,189,470,61),"ESC","Back to pause",Slate)) CloseSettings();
                return;
            }
            if (controlsOpen)
            {
                Card(-405,-377,810,754);
                GUI.DrawTexture(new Rect(-365,-337,74,9),stripes);
                Text(-365,-311,720,74,"CONTROLS",64,Paper,Left,headline);
                for (int i=0;i<ControlKeys.Length;i++)
                {
                    Key(-365,-200+i*47,ControlKeys[i]);
                    Text(-215,-223+i*47,560,46,ControlNames[i],21,Paper,Left);
                }
                if (ActionButton(new Rect(-365,269,730,64),"ESC","Back to pause",Slate)) controlsOpen=false;
                return;
            }
            Card(-272,-222,544,444);
            GUI.DrawTexture(new Rect(-235,-185,74,9),stripes);
            Text(-235,-150,470,26,"C O R N E R   S H O P",15,Muted,Left,heavy);
            Text(-235,-116,470,75,"PAUSED",64,Paper,Left,headline);
            Panel(-235,-14,470,1,Slate);
            Text(-235,1,238,50,"Backpack value",20,Paper,Left);
            Text(0,1,235,50,Money(bag.Value),40,Mint,Right,headline);
            if (ActionButton(new Rect(-235,60,470,61),"ESC","Resume job",Yellow,true)) SetMode(ScreenMode.Playing);
            if (ActionButton(new Rect(-235,136,228,51),null,"View controls",Slate)) controlsOpen=true;
            if (ActionButton(new Rect(7,136,228,51),null,"Settings",Slate)) settingsOpen=true;
        }

        void DrawReceipt()
        {
            int loose=0;
            for (int i=0;i<bag.Count;i++) if (!bag.IsDuffle(i)) loose++;
            int looseCash=loose*Backpack.StackValue;
            GUI.DrawTexture(new Rect(-270,-331,540,662),receipt,ScaleMode.StretchToFill,true,0,
                Tint(new Color32(255,247,225,255)),0,0);
            Text(-211,-252,246,39,"ROB & REPEAT",29,Dark,Left,headline);
            Text(29,-252,182,39,"C O R N E R   S H O P",15,Dark,Right,heavy);
            for (int x=-211;x<208;x+=10)
            {
                Panel(x,-186,6,2,Slate);
                Panel(x,-2,6,2,Slate);
            }
            Text(-211,-174,422,80,JobHaul<=0?"NO NEW CASH":"ROBBERY COMPLETE",
                JobHaul<=0?38:54,Dark,Left,headline);
            Text(-211,-89,290,34,"Loose cash × "+loose,20,Dark,Left);
            Text(-211,-49,290,34,"Cash in duffles",20,Dark,Left);
            Text(75,-89,136,34,Money(looseCash),21,Dark,Right,heavy);
            Text(75,-49,136,34,Money(bag.Value-looseCash),21,Dark,Right,heavy);
            Text(-211,13,116,88,"N E T",15,Slate,Left,heavy);
            Text(-88,10,299,96,Money(JobHaul),77,Dark,Right,headline);
            if (startingCash > 0)
                Text(-211,103,422,42,"Backpack total " + Money(bag.Value) + "   /   Started with " + Money(startingCash),19,Slate);
            if (ActionButton(new Rect(-220,188,440,59),"ENTER","Return to garage",Yellow,true)) travel.Begin(true);
            if (ActionButton(new Rect(-103,255,206,52),"R","Play again",new Color32(255,241,206,255),true)) travel.Begin(false);
        }
    }
}
