using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        readonly MenuBackdrop backdrop = new();

        static readonly string[] ControlKeys={"WASD","SHIFT","C","SPACE","E","F",null,"LMB / RMB","R","TAB","ESC"};
        static readonly string[] ControlNames={"Move","Toggle sprint while moving forward","Toggle crouch","Jump",
            "Interact / hold to collect","Threaten civilian",null,"Primary / secondary attack","Reload","Backpack","Pause"};

        WeaponLoadout titleLoadout;
        bool settingsOpen;
        const string CameraKey = "Sensitivity.Camera";
        // Preserve the original stash slider value across upgrades.
        const string MenuSensitivityKey = "Sensitivity.Inventory";
        float cameraLevel, menuLevel;
        // Equal slider travel halves or doubles the original speed.
        static float Sensitivity(float level) => Mathf.Pow(2f,2f*level-1f);
        float MenuSpeed => 3f * Sensitivity(menuLevel);

        static readonly Rect MasterTrack = new(-505,-182,470,44);
        static readonly Rect EffectsTrack = new(-505,-90,470,44);
        static readonly Rect MusicTrack = new(-505,2,470,44);
        static readonly Rect CameraTrack = new(-505,102,470,44);
        static readonly Rect MenuTrack = new(-505,194,470,44);
        static readonly Rect[] Tracks = { MasterTrack, EffectsTrack, MusicTrack, CameraTrack, MenuTrack };

        static readonly string[] NotificationNames={"Downed","Zip-tied","Suspicion & alert","Police calls","Handling cash"};
        static Rect NotificationRow(int index) => new(35,-234+index*82,470,64);

        void ChangeNotification(int index,int step)
        {
            optionIndex=Tracks.Length+index;
            int value=((int)markerModes[index]+step+3)%3;
            markerModes[index]=(MarkerMode)value;
            PlayerPrefs.SetInt(MarkerKey((MarkerType)index),value);
        }

        void DrawNotifications()
        {
            Text(35,-324,470,72,"NOTIFICATIONS",43,Paper,Left,headline);
            for (int i=0;i<markerModes.Length;i++)
            {
                var row=NotificationRow(i);
                bool active=optionIndex==Tracks.Length+i || row.Contains(menuPointer);
                Panel(row.x,row.y,row.width,row.height,Slate,6);
                if (active) Panel(row.x,row.y+10,4,row.height-20,Yellow,2);
                Text(row.x+20,row.y,230,row.height,NotificationNames[i],21,Paper,Left);
                string value=markerModes[i] switch { MarkerMode.Visible=>"Visible only", MarkerMode.Always=>"Always", _=>"Off" };
                Text(row.xMax-209,row.y,188,row.height,"<   "+value+"   >",20,active?Yellow:Mint,TextAnchor.MiddleCenter,heavy);
            }
            Text(35,179,470,32,"Visible only shows markers above people in sight.",18,Muted,Left);
            Text(35,210,470,32,"Always includes off-screen directions.",18,Muted,Left);
        }

        void CloseSettings()
        {
            settingsOpen=false;
            pressedButton=null;
            PlayerPrefs.Save();
        }

        void UpdateSettingsSliders(UnityEngine.InputSystem.Mouse mouse)
        {
            var key = UnityEngine.InputSystem.Keyboard.current;
            optionIndex = StepMenu(key,optionIndex,Tracks.Length+markerModes.Length);
            int direction = (key.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (key.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            for (int i=0;i<markerModes.Length;i++)
            {
                var row=NotificationRow(i);
                if (!MenuClick(row,mouse)) continue;
                ChangeNotification(i,menuPointer.x>=row.xMax-209 && menuPointer.x<row.xMax-115 ? -1 : 1);
                pressedButton=null;
                return;
            }
            if (mouse.leftButton.wasReleasedThisFrame && pressedButton.HasValue &&
                System.Array.IndexOf(Tracks,pressedButton.Value)<0 && pressedButton!=OptionsBack) pressedButton=null;
            if (direction!=0 && optionIndex>=Tracks.Length)
                ChangeNotification(optionIndex-Tracks.Length,direction);
            else if (direction!=0)
            {
                float current = optionIndex switch {0=>SpatialSound.Master,1=>SpatialSound.Effects,
                    2=>MusicLevel,3=>cameraLevel,_=>menuLevel};
                SetOption(Tracks[optionIndex],Mathf.Clamp01(current + direction*.01f));
            }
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
            if (settingsOpen)
            {
                Card(-542,-368,1084,736);
                Panel(0,-310,1,550,Slate);
                DrawNotifications();
                GUI.DrawTexture(new Rect(-505,-338,74,9),stripes);
                Text(-505,-324,470,72,"SETTINGS",58,Paper,Left,headline);
                DrawSlider(MasterTrack,"Master volume",SpatialSound.Master);
                DrawSlider(EffectsTrack,"Sound effects",SpatialSound.Effects);
                DrawSlider(MusicTrack,"Music",MusicLevel);
                DrawSlider(CameraTrack,"Camera sensitivity",cameraLevel);
                DrawSlider(MenuTrack,"Menu sensitivity",menuLevel);
                DrawOptionsBack();
                return;
            }
            if (controlsOpen)
            {
                Card(-405,-377,810,754);
                GUI.DrawTexture(new Rect(-365,-337,74,9),stripes);
                Text(-365,-311,720,74,"CONTROLS",64,Paper,Left,headline);
                var gear=weapons ? weapons.Loadout : (titleLoadout ??= WeaponLoadout.Load());
                for (int i=0;i<ControlKeys.Length;i++)
                {
                    Key(-365,-205+i*43,ControlKeys[i] ?? gear.Bindings);
                    Text(-215,-228+i*43,560,46,ControlNames[i] ?? gear.Names,21,Paper,Left);
                }
                DrawOptionsBack();
                return;
            }
            DrawPauseChoices();
        }

        void DrawReceipt()
        {
            if (busted)
            {
                Card(-310,-205,620,410);
                Panel(-270,-163,74,8,Coral);
                Text(-270,-147,540,104,"BUSTED",88,Coral,Left,headline);
                Text(-270,-40,540,36,"A witness called the police.",25,Paper,Left,heavy);
                Text(-270,0,540,36,"You lost this job’s haul.",21,Muted,Left);
                if (ActionButton(new Rect(-270,94,328,66),"ENTER","Return to garage",Yellow,true)) LeaveResults(true);
                else if (ActionButton(new Rect(73,94,197,66),"R","Play again",Slate)) LeaveResults(false);
                return;
            }
            int loose=0,looseCash=0;
            for (int i=0;i<bag.Count;i++) if (bag.IsCash(i)) { loose++; looseCash+=bag.ItemAt(i).Cash; }
            GUI.DrawTexture(new Rect(-270,-331,540,662),receipt,ScaleMode.StretchToFill,true,0,
                Tint(new Color32(255,247,225,255)),0,0);
            Text(-211,-284,246,39,"ROB & REPEAT",29,Dark,Left,headline);
            Text(29,-284,182,39,"C O R N E R   S H O P",15,Dark,Right,heavy);
            for (int x=-211;x<208;x+=10)
            {
                Panel(x,-223,6,2,Slate);
                Panel(x,5,6,2,Slate);
            }
            var grade = ResultGrade;
            Color stamp = !grade.Passed ? new Color32(164,54,39,255) : Dark;
            Panel(119,-208,92,90,stamp,7);
            Text(119,-205,92,23,"G R A D E",13,Paper,TextAnchor.MiddleCenter,heavy);
            Text(119,-188,92,69,grade.Letter,63,grade.Letter=="S" ? Yellow : Paper,TextAnchor.MiddleCenter,headline);
            Text(-211,-212,323,55,grade.Passed ? "ROBBERY COMPLETE" : "ROBBERY FAILED",39,Dark,Left,headline);
            string loot = Money(System.Math.Max(0,JobHaul))+" / "+Money(store.PotentialLoot);
            Text(-211,-162,319,36,grade.Passed ? "Loot taken   "+loot+"   ·   "+grade.Percent+"%" : "Loot taken   "+loot,
                19,Dark,Left,heavy);
            Text(-211,-116,290,31,"Loose cash × "+loose,19,Dark,Left);
            Text(-211,-84,290,31,"Cash in duffles",19,Dark,Left);
            Text(75,-116,136,31,Money(looseCash),20,Dark,Right,heavy);
            Text(75,-84,136,31,Money(bag.Value-looseCash),20,Dark,Right,heavy);
            StopwatchIcon(-199,-28,.8f,Dark,new Color32(255,240,204,255));
            Text(-176,-48,240,40,"Robbery time",20,Dark,Left);
            Text(55,-55,156,54,RobberyTime,36,Dark,Right,headline);
            Text(-211,13,116,88,"N E T",15,Slate,Left,heavy);
            Text(-88,10,299,96,Money(JobHaul),77,Dark,Right,headline);
            if (startingCash > 0)
                Text(-211,103,422,42,"Backpack total " + Money(bag.Value) + "   /   Started with " + Money(startingCash),19,Slate);
            if (ActionButton(new Rect(-220,188,440,59),"ENTER","Return to garage",Yellow,true)) LeaveResults(true);
            if (ActionButton(new Rect(-103,255,206,52),"R","Play again",new Color32(255,241,206,255),true)) LeaveResults(false);
        }
    }
}
