using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Color Paper = new Color32(250,241,216,255);
        static readonly Color Mint = new Color32(159,228,174,255);
        static readonly Color Dark = new Color32(19,27,28,239);
        int dragging = -1;
        bool rotated;
        Vector2 grab;
        GUIStyle label;

        static void Panel(float x,float y,float w,float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Text(float x,float y,float w,float h,string text,int size,Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            label ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            label.fontSize = size;
            label.alignment = alignment;
            label.normal.textColor = color;
            GUI.Label(new Rect(x,y,w,h),text,label);
        }

        void OnGUI()
        {
            float scale = Mathf.Min(Screen.width/1080f, Screen.height/650f);
            if (scale <= 0) return;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f,0),
                Quaternion.identity, Vector3.one * scale);
            if (mode != ScreenMode.Playing)
            {
                Panel(-2000,-2000,4000,4000,new Color(0,.025f,.035f,.68f));
                if (mode == ScreenMode.Backpack) { DrawBag(); return; }
                if (mode == ScreenMode.Pause)
                {
                    Panel(-200,-100,400,200,Dark);
                    Text(-200,-78,400,68,"Paused",36,Paper);
                    if (Button(new Rect(-145,15,290,49),"ESC    Resume")) SetMode(ScreenMode.Playing);
                    return;
                }
                Panel(-230,-125,460,250,Dark);
                Text(-225,-108,450,42,"ROBBERY COMPLETE",24,Paper);
                Text(-220,-68,440,98,"$"+bag.Value,68,Mint);
                if (Button(new Rect(-145,53,290,49),"ENTER    Play again")) Restart();
                return;
            }
            if (hasFocus)
            {
                GUI.DrawTexture(new Rect(-3,-3,6,6),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0,Dark,0,3);
                GUI.DrawTexture(new Rect(-2,-2,4,4),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0,Paper,0,2);
            }
            float left = -Screen.width/(2*scale)+26, top = -Screen.height/(2*scale)+24;
            Panel(left,top,211,44,Dark);
            Text(left+12,top,84,44,"$"+bag.Value,22,Mint,TextAnchor.MiddleLeft);
            Text(left+88,top,114,44,"TAB   Backpack",14,Paper);
            string hint = warning > 0 ? message :
                focused ? (!opened ? "E   Open register" : taken == 8 ? "Register empty" : "Hold E   Take cash") :
                bag.Count > 0 ? "Leave through the front door" : "";
            if (hint.Length == 0) return;
            Panel(-158,173,316,46,Dark);
            Text(-158,173,316,46,hint,18,Paper);
            if (elapsed > 0) Panel(-158,219,316*elapsed/SecondsPerStack,4,Mint);
        }

        bool Button(Rect r,string title)
        {
            Panel(r.x,r.y,r.width,r.height,r.Contains(Event.current.mousePosition) ? Mint : Paper);
            Text(r.x,r.y,r.width,r.height,title,17,Dark);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        const int Cell = 116;
        static Rect ScreenSlot(RectInt area) => new Rect(-232+area.x*Cell,-165+area.y*Cell,
            area.width*Cell,area.height*Cell);

        void Stack(Rect r, bool valid)
        {
            float x=r.x+7,y=r.y+7,w=r.width-14,h=r.height-14;
            Panel(x,y,w,h,valid ? Mint : new Color(1,.4f,.3f));
            Panel(x+2,y+2,w-4,h-4,new Color32(47,67,58,255));
            Panel(x+15,y+15,w-30,h-26,new Color32(99,115,70,255));
            Panel(x+15,y+11,w-30,h-26,new Color32(171,188,122,255));
            Panel(x+20,y+16,w-40,h-36,new Color32(66,94,63,255));
            if (w>h) Panel(x+w/2-25,y+10,50,h-20,Paper);
            else Panel(x+12,y+h/2-22,w-24,44,Paper);
            Text(x,y-2,w,h,"$100",16,Dark);
        }

        void DrawBag()
        {
            var e = Event.current;
            Panel(-266,-260,532,520,Dark);
            Text(-232,-245,320,62,"Backpack",36,Paper,TextAnchor.MiddleLeft);
            Text(50,-245,182,62,"$"+bag.Value,30,Mint,TextAnchor.MiddleRight);
            for (int i=0;i<12;i++)
                Panel(-231+i%4*Cell,-164+i/4*Cell,Cell-2,Cell-2,new Color(1,1,1,.09f));
            for (int i=0;i<bag.Count;i++)
            {
                if (dragging == i) continue;
                var rect = ScreenSlot(bag[i]);
                Stack(rect,true);
                if (e.type != EventType.MouseDown || !rect.Contains(e.mousePosition)) continue;
                if (e.button == 1) bag.Discard(i);
                else if (e.button == 0)
                {
                    dragging = i;
                    rotated = false;
                    grab = e.mousePosition - rect.position;
                }
                e.Use();
                break;
            }
            if (dragging >= 0)
            {
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.R)
                {
                    rotated = !rotated;
                    grab = new Vector2(grab.y,grab.x);
                    e.Use();
                }
                var area = bag[dragging];
                if (rotated) area.size = new Vector2Int(area.height,area.width);
                var pos = e.mousePosition - grab + new Vector2(232,165);
                area.position = Vector2Int.RoundToInt(pos/Cell);
                Stack(ScreenSlot(area),bag.Fits(area,dragging));
                if (e.type == EventType.MouseUp && e.button == 0)
                {
                    bag.Move(dragging,area.position,rotated);
                    dragging = -1;
                    e.Use();
                }
            }
            Text(-250,193,500,54,"Drag to move     R Rotate     Right-click discard     TAB Resume",14,Paper);
        }
    }
}
