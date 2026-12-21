using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Color Paper = new Color32(250,241,216,255);
        static readonly Color Mint = new Color32(159,228,174,255);
        static readonly Color Dark = new Color32(19,27,28,239);
        int dragging = -1, pendingDiscard = -1;
        static float UiScale => Mathf.Min(Screen.width/1080f, Screen.height/650f);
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
            label.hover.textColor = color;
            label.active.textColor = color;
            label.focused.textColor = color;
            GUI.Label(new Rect(x,y,w,h),text,label);
        }

        void OnGUI()
        {
            float scale = UiScale;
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
                    if (Button(new Rect(-145,15,290,49),"ESC","Resume")) SetMode(ScreenMode.Playing);
                    return;
                }
                Panel(-230,-125,460,250,Dark);
                Text(-225,-108,450,42,bag.Value == 0 ? "ESCAPED EMPTY-HANDED" : "ROBBERY COMPLETE",24,Paper);
                Text(-220,-68,440,98,"$"+bag.Value,68,Mint);
                if (Button(new Rect(-145,53,290,49),"ENTER","Play again")) Restart();
                return;
            }
            if (hasFocus && PointerCaptured)
            {
                GUI.DrawTexture(new Rect(-2,-2,4,4),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0,Paper,0,2);
            }
            if (!store.Health.Dead) DrawAwareness(scale);
            float left = -Screen.width/(2*scale)+26, top = -Screen.height/(2*scale)+24;
            Panel(left,top,104,44,Dark);
            Text(left,top,104,44,"$"+bag.Value,22,Mint);
            string objective = bag.Value > 0 || taken == 8 ? "Leave through the front door" :
                targetingSafe ? "Take cash" :
                store.Directed && !store.CashAvailable ? "Wait for the cashier" :
                !opened ? "Open the register" : "Take cash";
            Panel(-left-306,top,306,44,Dark);
            Text(-left-296,top,280,44,objective,17,Paper,TextAnchor.MiddleRight);
            if (pickup && warning <= 0)
            {
                Panel(-145,173,290,46,Dark);
                Hint(-125,196,"E","Pick up");
                Text(-13,173,146,46,(pickup.IsDuffle ? "Duffle  " : "")+"$"+pickup.Cash,17,Mint);
                return;
            }
            if (canCompliment || canThreaten)
            {
                bool both = canCompliment && canThreaten;
                float width = both ? 328 : 164;
                Panel(-width/2,173,width,46,Dark);
                if (canCompliment) Hint(both ? -148 : -68,196,"E","Compliment");
                if (canThreaten) Hint(both ? 20 : -64,196,"F","Threaten");
                return;
            }
            if (office != Store.OfficeTarget.None && !targetingSafe)
            {
                string label = office switch
                {
                    Store.OfficeTarget.OpenDoor => "Open door",
                    Store.OfficeTarget.CloseDoor => "Close door",
                    Store.OfficeTarget.OpenSafe => "Open safe",
                    _ => "Close safe"
                };
                Panel(-100,173,200,46,Dark);
                Hint(-70,196,"E",label);
                return;
            }
            if (warning <= 0 && !focused) return;
            Panel(-134,173,268,46,Dark);
            if (warning > 0 || LootEmpty)
                Text(-134,173,268,46,warning > 0 ? message : targetingSafe ? "Safe empty" : "Register empty",18,Paper);
            else
            {
                if (opened || targetingSafe) Text(-90,173,48,46,"Hold",17,Paper);
                string action = opened || targetingSafe ? "Take cash" : "Open register";
                Hint(opened || targetingSafe ? -34 : -83,196,"E",action);
            }
            if (elapsed > 0) Panel(-134,219,268*Mathf.Clamp01(elapsed/LootDuration),4,Mint);
        }

        void Hint(float x,float y,string key,string action)
        {
            float width = key.Length == 1 ? 30 : key.Length*10+16;
            Panel(x,y-13,width,29,new Color32(155,156,141,255));
            Panel(x,y-13,width,26,Paper);
            Text(x,y-13,width,26,key,14,Dark);
            Text(x+width+7,y-15,130,30,action,16,Paper,TextAnchor.MiddleLeft);
        }

        bool Button(Rect r,string key,string title)
        {
            Panel(r.x,r.y,r.width,r.height,r.Contains(Event.current.mousePosition) ?
                new Color32(47,90,72,255) : new Color32(43,58,56,255));
            Hint(r.center.x-(key.Length == 3 ? 62 : 82),r.center.y,key,title);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        const int Cell = 116;
        static Rect ScreenSlot(RectInt area) => new Rect(-232+area.x*Cell,-165+area.y*Cell,
            area.width*Cell,area.height*Cell);

        int HoveredStack()
        {
            if (!hasFocus || Mouse.current == null || UiScale <= 0) return -1;
            var mouse = Mouse.current.position.ReadValue();
            return StackAt(new Vector2(mouse.x - Screen.width*.5f, Screen.height*.5f - mouse.y) / UiScale);
        }

        int StackAt(Vector2 point)
        {
            for (int i=0;i<bag.Count;i++)
                if (ScreenSlot(bag[i]).Contains(point)) return i;
            return -1;
        }

        void Stack(int index, Rect r, bool selected, bool valid = true)
        {
            float x=r.x+7,y=r.y+7,w=r.width-14,h=r.height-14;
            Color accent = valid ? Mint : new Color(1,.4f,.3f);
            if (selected) Panel(x-4,y-4,w+8,h+8,accent);
            Panel(x,y,w,h,selected ? accent : new Color32(85,109,94,255));
            Panel(x+2,y+2,w-4,h-4,new Color32(47,67,58,255));
            if (bag.IsDuffle(index))
            {
                var strap = new Color32(28,48,51,255);
                var leather = new Color32(225,124,65,255);
                Text(x,y+8,w,32,"DUFFLE",17,Paper);
                Panel(x+70,y+48,78,36,strap);
                Panel(x+81,y+58,56,25,new Color32(47,67,58,255));
                Panel(x+82,y+46,54,13,leather);
                Panel(x+15,y+91,188,61,strap);
                Panel(x+18,y+94,182,51,new Color32(96,133,121,255));
                Panel(x+30,y+76,158,81,strap);
                Panel(x+34,y+80,150,65,new Color32(72,107,99,255));
                Panel(x+55,y+77,14,76,strap);
                Panel(x+149,y+77,14,76,strap);
                Panel(x+76,y+98,66,45,new Color32(96,133,121,255));
                Panel(x+78,y+102,62,5,strap);
                Panel(x+96,y+117,26,10,leather);
                if (selected) Panel(x+2,y+2,w-4,h-4,new Color(accent.r,accent.g,accent.b,.16f));
                Text(x,y+162,w,32,"$"+bag.StoredAt(index)+" / $"+Backpack.DuffleCapacity,19,Paper);
                Panel(x+24,y+198,w-48,5,strap);
                if (bag.StoredAt(index) > 0) Panel(x+24,y+198,(w-48)*bag.StoredAt(index)/Backpack.DuffleCapacity,5,Mint);
                return;
            }
            Panel(x+15,y+15,w-30,h-26,new Color32(99,115,70,255));
            Panel(x+15,y+11,w-30,h-26,new Color32(171,188,122,255));
            Panel(x+20,y+16,w-40,h-36,new Color32(66,94,63,255));
            if (selected) Panel(x+2,y+2,w-4,h-4,new Color(accent.r,accent.g,accent.b,.32f));
            if (w>h) Panel(x+w/2-36,y+10,72,h-20,Paper);
            else Panel(x+12,y+h/2-22,w-24,44,Paper);
            Text(x,y-18+h/2,w,36,"$"+Backpack.StackValue,17,Dark);
        }

        void DrawBag()
        {
            var e = Event.current;
            Panel(-278,-260,556,524,Dark);
            Text(-232,-245,320,62,"Backpack",36,Paper,TextAnchor.MiddleLeft);
            Text(50,-245,182,62,"$"+bag.Value,30,Mint,TextAnchor.MiddleRight);
            for (int i=0;i<12;i++)
                Panel(-231+i%4*Cell,-164+i/4*Cell,Cell-2,Cell-2,new Color(1,1,1,.09f));
            int hover = dragging < 0 ? HoveredStack() : -1;
            int target = dragging >= 0 && !bag.IsDuffle(dragging) ? StackAt(e.mousePosition) : -1;
            bool overDuffle = bag.IsDuffle(target);
            bool hasRoom = overDuffle && bag.StoredAt(target) + Backpack.StackValue <= Backpack.DuffleCapacity;
            int selected = pendingDiscard >= 0 ? pendingDiscard : overDuffle ? target : hover;
            for (int i=0;i<bag.Count;i++)
                if (dragging != i) Stack(i,ScreenSlot(bag[i]),i == selected,!overDuffle || i != target || hasRoom);

            if (pendingDiscard >= 0)
            {
                Panel(-278,-260,556,524,new Color(0,0,0,.66f));
                Panel(-221,-103,442,206,Dark);
                bool duffle = bag.IsDuffle(pendingDiscard);
                Text(-210,-85,420,45,duffle ? "Discard duffle and $"+bag.StoredAt(pendingDiscard)+"?" :
                    "Discard $"+Backpack.StackValue+"?",26,Paper);
                Text(-210,-41,420,45,"This cannot be recovered.",18,Paper);
                Hint(-149,47,"ESC","Cancel");
                Hint(20,47,"Q","Confirm discard");
                return;
            }
            if (hover >= 0 && e.type == EventType.MouseDown && e.button == 0)
            {
                dragging = hover;
                rotated = false;
                grab = e.mousePosition - ScreenSlot(bag[hover]).position;
                e.Use();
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
                Stack(dragging,ScreenSlot(area),true,overDuffle ? hasRoom : bag.Fits(area,dragging));
                if (e.type == EventType.MouseUp && e.button == 0)
                {
                    if (overDuffle)
                    {
                        if (!bag.MoveToDuffle(dragging,target)) InventoryNotice("Duffle full");
                    }
                    else bag.Move(dragging,area.position,rotated);
                    dragging = -1;
                    e.Use();
                }
            }
            if (Time.unscaledTime < noticeUntil)
                Text(-232,185,464,35,inventoryNotice,17,Paper);
            Hint(-229,233,"LMB","Drag");
            if (dragging >= 0 && !bag.IsDuffle(dragging)) Hint(-47,233,"R","Rotate");
            Hint(111,233,"TAB","Resume");
            if (hover >= 0 && dragging < 0) DrawItemTooltip(hover);
        }

        void DrawItemTooltip(int index)
        {
            // Anchor to the outer edge of the slot so the pointer never covers a hint.
            var slot = ScreenSlot(bag[index]);
            bool duffle = bag.IsDuffle(index);
            bool transfer = duffle ? bag.StoredAt(index) > 0 : bag.HasDuffle;
            const float width = 214;
            float height = transfer ? 132 : 94;
            float x = slot.center.x < 0 ? slot.xMin - width - 10 : slot.xMax + 10;
            float y = slot.center.y - height / 2;
            Panel(x+3,y+4,width,height,new Color(0,0,0,.24f));
            Panel(x,y,width,height,new Color32(19,27,28,255));
            Panel(slot.center.x < 0 ? x+width-3 : x,y,3,height,Mint);
            float row = y+28;
            if (transfer)
            {
                Hint(x+19,row,duffle ? "E" : "W",duffle ? "Withdraw $100" : "Move to duffle");
                row += 38;
            }
            Hint(x+19,row,"G","Drop");
            Hint(x+19,row+38,"Q","Discard");
        }
    }
}
