using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        readonly MenuBackdrop backdrop = new();

        static readonly string[] ControlKeys={"WASD","SHIFT","C","SPACE","E","F","1 / 2 / 3","LMB / RMB","R","TAB"};
        static readonly string[] ControlNames={"Move","Toggle sprint while moving forward","Toggle crouch","Jump",
            "Interact / hold to collect","Threaten cashier","Knife / R19 / put away","Primary / secondary attack","Reload","Backpack"};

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
            Text(-235,-150,470,26,garage ? "G A R A G E" : "C O R N E R   S H O P",15,Muted,Left,heavy);
            Text(-235,-116,470,75,"PAUSED",64,Paper,Left,headline);
            Panel(-235,-14,470,1,Slate);
            Text(-235,1,238,50,"Backpack value",20,Paper,Left);
            Text(0,1,235,50,Money(bag.Value),40,Mint,Right,headline);
            if (ActionButton(new Rect(-235,60,470,61),"ESC",garage ? "Resume" : "Resume job",Yellow,true)) SetMode(ScreenMode.Playing);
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
            if (ActionButton(new Rect(-220,188,440,59),"ENTER","Return to garage",Yellow,true)) travel.Begin(true);
            if (ActionButton(new Rect(-103,255,206,52),"R","Play again",new Color32(255,241,206,255),true)) travel.Begin(false);
        }
    }
}
