using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        bool padSettings;
        static readonly Rect DeviceTab=new(249,271,260,59);
        static readonly string[] PadOptions={"Horizontal look","Vertical look","Menu speed","Map cursor speed",
            "Invert vertical","Sprint","Crouch","Vibration","Button icons","Aim slowdown"};
        static Rect PadRow(int i)=>new(i<5?-506:28,-201+i%5*84,478,72);
        static float PadLevel(int i)=>i switch {0=>Pad.Horizontal,1=>Pad.Vertical,2=>Pad.MenuSpeed,_=>Pad.MapSpeed};
        static string PadValue(int i)=>i switch {
            4=>Pad.Invert?"On":"Off",5=>Pad.HoldSprint?"Hold":"Toggle",6=>Pad.HoldCrouch?"Hold":"Toggle",
            7=>Pad.Vibration?"On":"Off",8=>Pad.Icons==0?"Auto":Pad.Icons==1?"PlayStation":"Xbox",
            9=>Pad.Assist?"Light":"Off",_=>Mathf.RoundToInt(PadLevel(i)*100)+"%"
        };
        void ControllerTab()
        {
            controls.Button(DeviceTab,Pad.Active?"LB/RB":"TAB",padSettings?"Game settings":"Controller",Slate,
                DeviceTab.Contains(menuPointer),center:true);
        }
        void PadAdjust(int i,int step,float? level=null)
        {
            float value=Mathf.Clamp01(level??PadLevel(i)+step*.01f);
            switch(i)
            {
                case 0:Pad.Horizontal=value;break;
                case 1:Pad.Vertical=value;break;
                case 2:Pad.MenuSpeed=value;break;
                case 3:Pad.MapSpeed=value;break;
                case 4:Pad.Invert=!Pad.Invert;break;
                case 5:Pad.HoldSprint=!Pad.HoldSprint;break;
                case 6:Pad.HoldCrouch=!Pad.HoldCrouch;break;
                case 7:Pad.Vibration=!Pad.Vibration;Pad.Pulse();break;
                case 8:Pad.Icons=(Pad.Icons+step+3)%3;break;
                case 9:Pad.Assist=!Pad.Assist;break;
            }
            Pad.Save();
            if(i>=4 && menuClick)menuClick.Play();
        }
        bool UpdatePadSettings(Keyboard key,Mouse mouse)
        {
            if(graphicsOpen)return false;
            if(Pad.Tab!=0 || key.tabKey.wasPressedThisFrame || MenuClick(DeviceTab,mouse))
            {
                padSettings=!padSettings;
                pressedButton=null;
                optionIndex=0;
                return true;
            }
            if(!padSettings)return false;
            if(Pad.Back || key.escapeKey.wasPressedThisFrame || MenuClick(OptionsBack,mouse))
            {CloseSettings();return true;}
            if(Pad.TriangleHold || key.deleteKey.wasPressedThisFrame)
            {
                Pad.Load(true);
                Pad.Save();
                if(menuClick)menuClick.Play();
                return true;
            }
            optionIndex=StepMenu(key,optionIndex,PadOptions.Length);
            int step=key.leftArrowKey.wasPressedThisFrame?-1:key.rightArrowKey.wasPressedThisFrame?1:Pad.X;
            if(step!=0 || optionIndex>=4 && Enter(key))PadAdjust(optionIndex,step==0?1:step);
            for(int i=0;i<PadOptions.Length;i++)
            {
                var r=PadRow(i);
                if(!Pad.Active && r.Contains(menuPointer) && mouse.delta.ReadValue()!=Vector2.zero)optionIndex=i;
                if(i<4)
                {
                    if(mouse.leftButton.wasPressedThisFrame && r.Contains(menuPointer))pressedButton=r;
                    if(pressedButton!=r)continue;
                    optionIndex=i;
                    PadAdjust(i,0,Mathf.Round(Mathf.InverseLerp(r.x+20,r.xMax-20,menuPointer.x)*100)/100);
                    if(!mouse.leftButton.isPressed)pressedButton=null;
                }
                else if(MenuClick(r,mouse))PadAdjust(i,menuPointer.x<r.center.x?-1:1);
            }
            return true;
        }
        void DrawControllerSettings()
        {
            Card(-542,-368,1084,736);
            GUI.DrawTexture(new Rect(-505,-338,74,9),stripes);
            Text(-505,-323,650,79,"CONTROLLER",58,Paper,Left,headline);
            for(int i=0;i<PadOptions.Length;i++)
            {
                var r=PadRow(i);
                bool selected=i==optionIndex;
                Panel(r.x,r.y,r.width,r.height,Slate,6);
                if(selected)Panel(r.x,r.y+7,4,r.height-14,Yellow,2);
                float y=r.y+(i<4?0:13);
                Text(r.x+20,y,255,46,PadOptions[i],21,Paper,Left);
                Text(r.xMax-204,y,184,46,i<4?PadValue(i):"<   "+PadValue(i)+"   >",20,selected?Yellow:Mint,Right,heavy);
                if(i>=4)continue;
                float w=r.width-40;
                Panel(r.x+20,r.y+50,w,6,Chip,3);
                Panel(r.x+20,r.y+50,w*PadLevel(i),6,Mint,3);
                Panel(r.x+13+w*PadLevel(i),r.y+43,14,20,selected?Yellow:Paper,5);
            }
            Hint(-504,300,Pad.Active?"NORTH":"DEL",Pad.Active?"Hold to reset":"Reset controller",false,17);
            ControllerTab();
            DrawOptionsBack();
        }

        void DrawPadHelp()
        {
            Card(-630,-377,1260,754);
            Text(-589,-341,720,68,"CONTROLS",55,Paper,Left,headline);
            controls.Button(OpenManual,"F1","Illustrated controls",Slate,false,center:true);
            for(int col=0;col<2;col++)
            {
                int x=col==0?-589:30;
                Text(x,-270,490,36,col==0?"GAMEPLAY":"INVENTORY",17,Yellow,Left,heavy);
                var rows=col==0?ControllerGuide.PadWorld:ControllerGuide.PadBag;
                for(int i=0;i<rows.Length;i++)
                {
                    float y=-226+i*32;
                    controls.Keycap(new Rect(x,y,116,27),rows[i].Item1,Paper,Dark,16);
                    Text(x+129,y,437,28,rows[i].Item2,19,Paper,Left);
                }
            }
            Hint(-585,300,"MAP","Map");

            DrawOptionsBack();
        }
    }
}
