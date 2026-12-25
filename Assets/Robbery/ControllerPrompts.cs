using UnityEngine;
using static RobAndRepeat.Robbery;

namespace RobAndRepeat
{
    // UI tokens describe the action in its current screen. In particular, world F
    // and the relay's confirm action must never share a controller hint.
    internal static class ControllerPrompts
    {
        internal static string Label(string token,bool sony) => token switch
        {
            "ENTER" or "SPACE" or "OK" or "LMB" => sony?"Cross":"A",
            "ESC" or "TAB / ESC" => sony?"Circle":"B",
            "E" or "R" or "WEST" or "SHIFT + LMB"=>sony?"Square":"X",
            "F" or "NORTH"=>sony?"Triangle":"Y",
            "RB"=>sony?"R1":"RB",
            "G" or "LB"=>sony?"L1":"LB",
            "RT"=>sony?"R2":"RT",
            "LT"=>sony?"L2":"LT",
            "LT/RT"=>sony?"L2 / R2":"LT / RT",
            "LB/RB"=>sony?"L1 / R1":"LB / RB",
            "F1" or "L3"=>sony?"L3":"LS",
            "R3"=>sony?"R3":"RS",
            "TAB"=>"↓",
            "1"=>"←",
            "2"=>"→",
            "3"=>"↑",
            "MAP" or "M"=>sony?"Touchpad":"View",
            "PAUSE"=>sony?"Options":"Menu",
            _=>token
        };
        // Original artwork drawn in a 32-unit button space. Physical position stays
        // the same when the player changes the icon family in Settings.
        static readonly Color Shell=new Color32(23,25,31,255);
        static readonly Color Rim=new Color32(166,174,188,255);
        static readonly Color White=new Color32(244,246,250,255);
        static readonly Color Shade=new Color(0,0,0,.45f);
        internal static Color Symbol(string name) => name switch
        {
            "Cross"=>new Color32(113,174,255,255),
            "Circle"=>new Color32(255,107,108,255),
            "Square"=>new Color32(252,148,213,255),
            "Triangle"=>new Color32(83,239,198,255),
            "A"=>new Color32(134,222,72,255),
            "B"=>new Color32(255,90,77,255),
            "X"=>new Color32(74,178,255,255),
            "Y"=>new Color32(255,211,59,255),
            _=>White
        };
        internal static float Width(string token) => token switch
        {
            "LB/RB" or "LT/RT" or "CROUCH" or "JUMP"=>86,
            "Left stick" or "Right stick"=>40,
            "G" or "RB" or "LB" or "RT" or "LT"=>40,
            "MAP" or "M" when Pad.Sony=>50,
            _=>32
        };

        static void Cap(float w,float h,float radius)
        {
            Panel(-w/2,2-h/2,w,h,Shade,radius);
            Panel(-w/2,-h/2,w,h,Rim,radius);
            Panel(1.5f-w/2,1.5f-h/2,w-3,h-3,Shell,radius-1.5f);
        }
        static void Line(float x,float y,float length,float angle,Color ink)
        {
            var matrix=GUI.matrix;
            GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(x,y),Quaternion.Euler(0,0,angle),Vector3.one);
            Panel(-length/2,-1.5f,length,3,ink,1);
            GUI.matrix=matrix;
        }
        static void Direction(string name)
        {
            Panel(-6,-15,12,30,Rim,3);
            Panel(-15,-6,30,12,Rim,3);
            Panel(-4.5f,-13.5f,9,27,Shell,2);
            Panel(-13.5f,-4.5f,27,9,Shell,2);
            if(name is "←" or "← / →" or "D-pad")Panel(-13,-4,9,8,White,1);
            if(name is "→" or "← / →" or "D-pad")Panel(4,-4,9,8,White,1);
            if(name is "↑" or "↑ / ↓" or "D-pad")Panel(-4,-13,8,9,White,1);
            if(name is "↓" or "↑ / ↓" or "D-pad")Panel(-4,4,8,9,White,1);
        }
        internal static bool Draw(Rect r,string token,GUIStyle style)
        {
            if(!Pad.Active)return false;
            if(token is "LB/RB" or "LT/RT" or "CROUCH" or "JUMP")
            {
                var (first,second)=token switch
                {
                    "LT/RT"=>("LT","RT"),
                    "CROUCH"=>("ESC","R3"),
                    "JUMP"=>("OK","RB"),
                    _=>("LB","RB")
                };
                Draw(new Rect(r.center.x-43,r.y,40,r.height),first,style);
                Draw(new Rect(r.center.x+3,r.y,40,r.height),second,style);
                return true;
            }
            string name=Label(token,Pad.Sony);
            var matrix=GUI.matrix;
            float scale=Mathf.Min(r.width/Width(token),r.height/32);
            GUI.matrix=matrix*Matrix4x4.TRS(r.center,Quaternion.identity,Vector3.one*scale);
            try { return Icon(name,style); }
            finally { GUI.matrix=matrix; }
        }

        static bool Icon(string name,GUIStyle style)
        {
            var ink=Symbol(name);
            int size=17;
            switch(name)
            {
                case "←":case "→":case "↑":case "↓":case "← / →":case "↑ / ↓":case "D-pad":
                    Direction(name);return true;
                case "Touchpad":
                    Cap(49,29,6);
                    for(int i=-3;i<=3;i++)for(int j=-1;j<=1;j++)Panel(i*5-1,j*5-1,2,2,Rim,1);
                    return true;
                case "Menu":case "Options":
                    if(name=="Menu")Cap(32,32,16);else Cap(24,32,10);
                    for(int i=-1;i<=1;i++)Panel(-7,i*5-1.2f,14,2.4f,White,1);
                    return true;
                case "View":
                    Cap(32,32,16);
                    Panel(-9,-7,13,11,White,1);Panel(-7,-5,9,7,Shell);
                    Panel(-4,-4,15,13,Shell);Panel(-3,-3,13,11,White,1);Panel(-1,-1,9,7,Shell);
                    return true;
                case "LT":case "RT":case "L2":case "R2":Cap(35,32,10);break;
                case "LB":case "RB":case "L1":case "R1":Cap(40,25,6);break;
                case "Left stick":case "Right stick":
                    Cap(32,32,16);Panel(-12,-12,24,24,Slate,12);
                    name=name=="Left stick"?"L":"R";break;
                case "L3":case "R3":case "LS":case "RS":
                    Cap(32,32,16);size=15;break;
                case "A":case "B":case "X":case "Y":Cap(32,32,16);size=23;break;
                case "Cross":
                    Cap(32,32,16);Line(0,0,21,45,ink);Line(0,0,21,-45,ink);return true;
                case "Circle":
                    Cap(32,32,16);Panel(-10,-10,20,20,ink,10);Panel(-7,-7,14,14,Shell,7);return true;
                case "Square":
                    Cap(32,32,16);Panel(-8.5f,-8.5f,17,17,ink,1);Panel(-5.5f,-5.5f,11,11,Shell);return true;
                case "Triangle":
                    Cap(32,32,16);Line(-4.5f,-1,20,-60,ink);Line(4.5f,-1,20,60,ink);Line(0,7,20,0,ink);return true;
                default:return false;
            }
            style.fontSize=size;
            style.normal.textColor=style.hover.textColor=Tint(ink);
            GUI.Label(new Rect(-20,-17,40,33),name,style);
            return true;
        }
    }
}
