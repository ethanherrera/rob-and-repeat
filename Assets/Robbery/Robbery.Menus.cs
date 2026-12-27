using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        readonly MenuBackdrop backdrop = new();

        static readonly string[] ControlKeys={"WASD","SHIFT","C","SPACE","E","F","G",null,"LMB / RMB","R","TAB","ESC"};
        static readonly string[] ControlNames={"Move","Toggle sprint while moving forward","Toggle crouch","Jump",
            "Interact / hold to collect","Threaten / steal / smash glass","Knock out from behind / hold to drag",null,"Fire or swing / knife stab","Reload","Backpack","Pause"};

        static readonly (string key,string action)[] InventoryBindings={
            ("LMB","Select item"), ("DRAG LMB","Move, stack, deposit or swap weapons"), ("SHIFT + LMB","Quick transfer in stash"),
            ("E","Combine, deposit or withdraw one"), ("HOLD E","Repeat withdrawal or split stack"),
            ("SHIFT + E","Combine matching stacks only"), ("HOLD F","Use selected medicine"),
            ("R","Rotate item"), ("G","Drop on the ground"), ("Q","Discard · press Q again to confirm"),
            ("ESC","Cancel action or close"), ("TAB","Close inventory")
        };

        WeaponLoadout titleLoadout;
        bool settingsOpen, graphicsOpen;
        const string CameraKey = "Sensitivity.Camera";
        // Preserve the original stash slider value across upgrades.
        const string MenuSensitivityKey = "Sensitivity.Inventory";
        float cameraLevel, menuLevel;
        // Both sliders show 1x at the midpoint and span half to double the default.
        static float Sensitivity(float level) => Mathf.Pow(2f,2f*level-1f);
        internal static float CameraSpeed(float level) => .12f * Sensitivity(level);
        internal static float PointerSpeed(float level) => 3.4f * Sensitivity(level);
        float MenuSpeed => PointerSpeed(menuLevel);

        static readonly Rect MasterTrack = new(-505,-182,470,44);
        static readonly Rect EffectsTrack = new(-505,-90,470,44);
        static readonly Rect MusicTrack = new(-505,2,470,44);
        static readonly Rect CameraTrack = new(-505,102,470,44);
        static readonly Rect MenuTrack = new(-505,194,470,44);
        static readonly Rect[] Tracks = { MasterTrack, EffectsTrack, MusicTrack, CameraTrack, MenuTrack };

        static readonly string[] NotificationNames={"Downed","Zip-tied","Suspicion & alert","Calls to cops","Handling cash"};
        int SliderCount => graphicsOpen ? 0 : Tracks.Length;
        int ChoiceCount => graphicsOpen ? DisplaySettings.Names.Length : markerModes.Length;
        Rect SettingRow(int i) => graphicsOpen ? new Rect(-269,-210+i*69,538,63) : new Rect(35,-234+i*82,470,64);

        void ChangeChoice(int index,int step)
        {
            optionIndex=SliderCount+index;
            if (menuClick) menuClick.Play();
            if (graphicsOpen)
            {
                DisplaySettings.Change(index,step);
                return;
            }
            int value=((int)markerModes[index]+step+3)%3;
            markerModes[index]=(MarkerMode)value;
            PlayerPrefs.SetInt(MarkerKey((MarkerType)index),value);
        }

        void DrawChoices()
        {
            for (int i=0;i<ChoiceCount;i++)
            {
                var row=SettingRow(i);
                bool active=optionIndex==SliderCount+i;
                string name=graphicsOpen ? DisplaySettings.Names[i] : NotificationNames[i];
                string value=graphicsOpen ? DisplaySettings.Value(i) : markerModes[i] switch
                {
                    MarkerMode.Visible=>"Visible only", MarkerMode.Always=>"Always", _=>"Off"
                };
                Panel(row.x,row.y,row.width,row.height,Slate,6);
                if (active) Panel(row.x,row.y+10,4,row.height-20,Yellow,2);
                Text(row.x+20,row.y,230,row.height,name,21,Paper,Left);
                var color=active?Yellow:Mint;
                Text(row.xMax-209,row.y,35,row.height,"<",20,color,TextAnchor.MiddleCenter,heavy);
                Text(row.xMax-174,row.y,130,row.height,value,20,color,TextAnchor.MiddleCenter,heavy);
                Text(row.xMax-44,row.y,35,row.height,">",20,color,TextAnchor.MiddleCenter,heavy);
            }
        }

        void DrawGraphics()
        {
            Card(-306,-368,612,736);
            GUI.DrawTexture(new Rect(-269,-338,74,9),stripes);
            Text(-269,-324,538,72,"GRAPHICS SETTINGS",55,Paper,Left,headline);
            DrawChoices();
            Text(-269,138,538,35,DisplaySettings.Description(optionIndex),19,Muted,Left);
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if(!Pad.Active)Text(-269,185,538,35,"Cmd + F   Toggle fullscreen",19,Mint,Left,heavy);
#elif UNITY_EDITOR
            Text(-269,185,538,35,"Display changes apply in the standalone game.",18,Mint,Left);
#endif
            DrawOptionsBack();
        }

        void CloseSettings()
        {
            graphicsOpen=settingsOpen=padSettings=false;
            pressedButton=null;
            PlayerPrefs.Save();
        }

        void UpdateSettingsSliders(UnityEngine.InputSystem.Mouse mouse)
        {
            var key = UnityEngine.InputSystem.Keyboard.current;
            optionIndex = StepMenu(key,optionIndex,SliderCount+ChoiceCount);
            int direction = ((key.rightArrowKey.wasPressedThisFrame || Pad.X>0) ? 1 : 0) - ((key.leftArrowKey.wasPressedThisFrame || Pad.X<0) ? 1 : 0);
            for (int i=0;i<ChoiceCount;i++)
            {
                var row=SettingRow(i);
                if (!pressedButton.HasValue && mouse.delta.ReadValue()!=Vector2.zero && row.Contains(menuPointer))
                    optionIndex=SliderCount+i;
                if (!MenuClick(row,mouse)) continue;
                ChangeChoice(i,menuPointer.x>=row.xMax-209 && menuPointer.x<row.xMax-115 ? -1 : 1);
                pressedButton=null;
                return;
            }
            if (mouse.leftButton.wasReleasedThisFrame && pressedButton.HasValue &&
                System.Array.IndexOf(Tracks,pressedButton.Value)<0 && pressedButton!=OptionsBack) pressedButton=null;
            if (direction!=0 && optionIndex>=SliderCount)
                ChangeChoice(optionIndex-SliderCount,direction);
            else if (direction!=0)
            {
                float current = optionIndex switch {0=>SpatialSound.Master,1=>SpatialSound.Effects,
                    2=>MusicLevel,3=>cameraLevel,_=>menuLevel};
                SetOption(Tracks[optionIndex],Mathf.Clamp01(current + direction*.01f));
            }
            if (graphicsOpen) return;
            var button=mouse.leftButton;
            if (button.wasPressedThisFrame)
            {
                foreach (var area in Tracks)
                    if (area.Contains(menuPointer)) pressedButton=area;
            }
            if (!pressedButton.HasValue || System.Array.IndexOf(Tracks,pressedButton.Value)<0) return;
            var track=pressedButton.Value;
            float value=Mathf.Round(Mathf.InverseLerp(track.xMin,track.xMax,menuPointer.x)*100)/100f;
            optionIndex=System.Array.IndexOf(Tracks,track);
            SetOption(track,value);
            if (button.wasReleasedThisFrame) pressedButton=null;
        }

        void SetOption(Rect track,float value)
        {
            if (track==MasterTrack && value!=SpatialSound.Master) SpatialSound.SetMaster(value);
            if (track==EffectsTrack && value!=SpatialSound.Effects) SpatialSound.SetEffects(value);
            if (track==MusicTrack && value!=MusicLevel)
            {
                MusicLevel=value;
                PlayerPrefs.SetFloat(SceneMusic.Key,value);
            }
            if (track==CameraTrack && value!=cameraLevel)
            {
                cameraLevel=value;
                PlayerPrefs.SetFloat(CameraKey,value);
            }
            if (track==MenuTrack && value!=menuLevel)
            {
                menuLevel=value;
                PlayerPrefs.SetFloat(MenuSensitivityKey,value);
            }
        }

        void DrawSlider(Rect track,string title,float value)
        {
            float y=track.center.y;
            Text(track.x,y-59,340,36,title,21,Paper,Left);
            bool sensitivity=track==CameraTrack || track==MenuTrack;
            string label=sensitivity ? Sensitivity(value).ToString("0.00")+"×" : Mathf.RoundToInt(value*100)+"%";
            Text(track.xMax-100,y-59,100,36,label,21,Mint,Right,heavy);
            Panel(track.x,y-5,track.width,10,Slate,5);
            if (value>0) Panel(track.x,y-5,track.width*value,10,Mint,5);
            if (sensitivity) Panel(track.center.x-1,y-9,2,18,Paper);
            bool active=optionIndex<Tracks.Length && Tracks[optionIndex]==track || pressedButton==track;
            Panel(track.x+track.width*value-9,y-13,18,26,active?Yellow:Paper,5);
        }

        void DrawPause()
        {
            if(journal) { DrawJournal();return; }
            if (settingsOpen)
            {
                if (graphicsOpen) { DrawGraphics(); return; }
                if(padSettings){DrawControllerSettings();return;}
                Card(-542,-368,1084,736);
                Panel(0,-310,1,550,Slate);
                Text(35,-324,470,72,"NOTIFICATIONS",43,Paper,Left,headline);
                DrawChoices();
                Text(35,179,470,32,"Visible only shows markers above people in sight.",18,Muted,Left);
                Text(35,210,470,32,"Always includes off-screen directions.",18,Muted,Left);
                GUI.DrawTexture(new Rect(-505,-338,74,9),stripes);
                Text(-505,-324,470,72,"GAME SETTINGS",58,Paper,Left,headline);
                DrawSlider(MasterTrack,"Master volume",SpatialSound.Master);
                DrawSlider(EffectsTrack,"Sound effects",SpatialSound.Effects);
                DrawSlider(MusicTrack,"Music",MusicLevel);
                DrawSlider(CameraTrack,"Camera sensitivity",cameraLevel);
                DrawSlider(MenuTrack,"Menu sensitivity",menuLevel);
                ControllerTab();
                DrawOptionsBack();
                return;
            }
            if (controlsOpen)
            {
                if (manual) { DrawGuide(); return; }
                if(Pad.Active){DrawPadHelp();return;}
                Card(-630,-377,1260,754);
                controls.Button(OpenManual,"F1","Illustrated controls",Slate,OpenManual.Contains(menuPointer),center:true);
                GUI.DrawTexture(new Rect(-589,-337,74,9),stripes);
                Text(-589,-317,720,70,"CONTROLS",58,Paper,Left,headline);
                Text(-589,-247,540,30,"GAMEPLAY",17,Yellow,Left,heavy);
                Text(32,-247,540,30,"INVENTORY",17,Yellow,Left,heavy);
                Panel(0,-239,1,474,Slate);
                var gear=weapons ? weapons.Loadout : (titleLoadout ??= WeaponLoadout.Load());
                for (int i=0;i<ControlKeys.Length;i++)
                {
                    Key(-589,-190+i*37,ControlKeys[i] ?? gear.Bindings);
                    Text(-429,-213+i*37,419,46,ControlNames[i] ?? gear.Names,20,Paper,Left);
                }
                for (int i=0;i<InventoryBindings.Length;i++)
                {
                    var binding=InventoryBindings[i];
                    Key(32,-190+i*37,binding.key);
                    Text(192,-213+i*37,410,46,binding.action,20,Paper,Left);
                }
                DrawOptionsBack();
                return;
            }
            DrawPauseChoices();
        }

        void DrawReceipt()
        {
            bool escaped=outcome==JobOutcome.Escaped;
            var center=TextAnchor.MiddleCenter;
            Text(-390,escaped?-260:-120,780,142,escaped?"ESCAPED":outcome==JobOutcome.Busted?"BUSTED":"KILLED",115,escaped?Mint:Coral,center,headline);
            if(escaped)
            {
                Text(-300,-122,600,44,JobTitle,24,Paper,center,heavy);
                void Row(float y,string label,string value)
                {
                    Text(-275,y,250,51,label,24,Paper,Left);
                    Text(-40,y,315,51,value,24,Mint,Right,heavy);
                }
                Panel(-275,-62,550,2,Slate);
#if UNITY_EDITOR || RR_ALPHA_LEVELS
                if(AlphaLive)
                {
                    Row(-47,"Cash secured",Money(CarriedCash));
                    Row(8,"Jewelry value",Money(CarriedValue-CarriedCash));
                    if(alphaSecuredGoods>0) Row(59,"Goods secured",alphaSecuredGoods.ToString());
                }
                else
#endif
                {
                    Row(-47,"Cash secured",Money(facts?.cash??bag.Value));
                    Row(8,"Jewelry value",Money(facts?.jewelry??0));
                    if(facts?.goods>0) Row(59,"Goods secured",facts.goods.ToString());
                    if(facts?.summary!=null) Row(108,facts.chapterCompleted?"Chapter complete":"Completed",facts.summary);
                }
            }
            var destination="Return to garage";
#if UNITY_EDITOR || RR_ALPHA_LEVELS
            if(AlphaLive) destination="Alpha Levels";
#endif
            if(ActionButton(new Rect(-164,escaped?165:65,328,66),"ENTER",destination,Yellow,true)) LeaveResults();
        }
    }
}
