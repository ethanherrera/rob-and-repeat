using UnityEngine;
using UnityEngine.InputSystem;
using static RobAndRepeat.Robbery;

namespace RobAndRepeat
{
    internal sealed class StashScreen
    {
        readonly Font body = Resources.Load<Font>("JobUI/Barlow-SemiBold");
        readonly Font heavy = Resources.Load<Font>("JobUI/Barlow-ExtraBold");
        readonly Font headline = Resources.Load<Font>("JobUI/BarlowCondensed-ExtraBoldItalic");
        readonly Texture2D duffle = Resources.Load<Texture2D>("JobUI/Duffle");
        readonly Texture2D bill = Resources.Load<Texture2D>("JobUI/Bill");
        readonly Texture2D stripes = Resources.Load<Texture2D>("JobUI/Stripes");
        static readonly Rect MoveButton = new(-600,126,416,54);
        static readonly Rect AllButton = new(-600,196,416,64);
        static readonly Rect CloseButton = new(458,309,162,54);
        static readonly Rect RotateButton = new(268,309,171,54);
        GUIStyle label;
        GarageInventory inventory;
        Backpack source;
        Backpack Other => source == inventory.pack ? inventory.stash : inventory.pack;
        int selected;
        Vector2 pointer, press, grab;
        bool held, dragging, rotated;
        string message;
        float previousScale;
        public bool Open => inventory != null;

        public void Show()
        {
            inventory = GarageInventory.Load();
            source = inventory.pack.Count > 0 ? inventory.pack : inventory.stash;
            selected = source.Count - 1;
            message = "Drag between grids";
            previousScale = Time.timeScale;
            Time.timeScale = 0;
        }

        public void CancelDrag() => held = dragging = rotated = false;

        public void Close()
        {
            if (!Open) return;
            CancelDrag();
            Time.timeScale = previousScale;
            inventory = null;
        }

        static int Cell(Backpack bag) => bag.Width == Backpack.Columns ? 104 : 80;
        static Vector2 Origin(Backpack bag) => new(bag.Width == Backpack.Columns ? -600 : -40,-204);

        static Rect Slot(Backpack bag, RectInt area)
        {
            int c = Cell(bag);
            return new Rect(Origin(bag) + (Vector2)area.position*c,(Vector2)area.size*c);
        }

        Backpack UnderPointer()
        {
            var bag = pointer.x < -110 ? inventory.pack : inventory.stash;
            return Slot(bag,new RectInt(0,0,bag.Width,bag.Height)).Contains(pointer) ? bag : null;
        }

        void Changed(string text)
        {
            inventory.Save();
            message = text;
        }

        void Quick()
        {
            if (selected < 0) return;
            var target = Other;
            if (!source.QuickTransfer(selected,target)) { message = "No room · Item kept in place"; return; }
            source = target;
            selected = source.Count - 1;
            Changed(target == inventory.pack ? "Moved to backpack" : "Moved to stash");
        }

        void Rotate()
        {
            if (selected < 0 || source.IsDuffle(selected)) return;
            if (held)
            {
                grab = new Vector2(grab.y,grab.x);
                rotated = !rotated;
                dragging = true;
            }
            else if (source.Move(selected,source[selected].position,true)) Changed("Stack rotated");
            else message = "No room to rotate";
        }

        RectInt Placement(Backpack target)
        {
            var area = source[selected];
            if (rotated) area.size = new Vector2Int(area.height,area.width);
            area.position = Vector2Int.RoundToInt((pointer-Origin(target))/Cell(target)-grab);
            return area;
        }

        public void Tick(Keyboard key, Mouse mouse)
        {
            var p = mouse.position.ReadValue();
            float scale = Mathf.Min(Screen.width/1440f,Screen.height/810f);
            if (scale <= 0) return;
            pointer = new Vector2(p.x-Screen.width*.5f,Screen.height*.5f-p.y)/scale;
            bool click = mouse.leftButton.wasPressedThisFrame;
            if (key.escapeKey.wasPressedThisFrame || click && CloseButton.Contains(pointer))
            {
                if (held) CancelDrag(); else Close();
                return;
            }
            if (key.rKey.wasPressedThisFrame || click && RotateButton.Contains(pointer)) Rotate();
            var target = UnderPointer();
            if (click)
            {
                if (MoveButton.Contains(pointer)) { Quick(); return; }
                if (AllButton.Contains(pointer))
                {
                    int moved = inventory.pack.StashAll(inventory.stash);
                    source = inventory.pack.Count > 0 ? inventory.pack : inventory.stash;
                    selected = source.Count - 1;
                    Changed(moved+" stashed · "+(inventory.pack.Count == 0 ? "Backpack empty" : inventory.pack.Count+" left in backpack"));
                    return;
                }
                if (target == null) return;
                for (int i = 0; i < target.Count; i++)
                {
                    var r = Slot(target,target[i]);
                    if (!r.Contains(pointer)) continue;
                    source = target;
                    selected = i;
                    if (key.leftShiftKey.isPressed || key.rightShiftKey.isPressed) { Quick(); return; }
                    press = pointer;
                    grab = (pointer-r.position)/Cell(source);
                    held = true;
                    break;
                }
            }
            if (!held) return;
            if (Vector2.Distance(pointer,press) > 5) dragging = true;
            if (mouse.leftButton.isPressed) return;
            if (dragging)
            {
                if (target != null && source.Transfer(selected,target,Placement(target).position,rotated))
                {
                    if (source != target) selected = target.Count - 1;
                    source = target;
                    Changed("Item moved");
                }
                else message = "Doesn’t fit · Item kept in place";
            }
            CancelDrag();
        }

        void Text(Rect rect, string text, int size, Color color, Font font = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            label ??= new GUIStyle { clipping = TextClipping.Clip };
            label.font = font ? font : body;
            label.fontSize = size;
            label.alignment = align;
            label.normal.textColor = label.hover.textColor = Tint(color);
            GUI.Label(rect,text,label);
        }

        void Button(Rect r, string text, bool primary = false, bool enabled = true)
        {
            bool hot = enabled && r.Contains(pointer);
            Panel(r.x,r.y,r.width,r.height,enabled && (primary || hot) ? Yellow : Slate,6);
            Text(r,text,primary ? 29 : 22,!enabled ? Muted : primary || hot ? Dark : Paper,
                primary ? headline : heavy,TextAnchor.MiddleCenter);
        }

        void Item(Backpack bag, int i, Rect r, bool active, bool valid = true)
        {
            var border = !valid ? Coral : active ? Yellow : new Color32(83,125,115,255);
            var fill = !valid ? new Color32(102,48,43,255) : active ? new Color32(66,76,55,255) : new Color32(44,75,69,255);
            Panel(r.x+3,r.y+3,r.width-6,r.height-6,border,7);
            Panel(r.x+5,r.y+5,r.width-10,r.height-10,fill,5);
            bool large = bag.IsDuffle(i);
            if (large) GUI.DrawTexture(new Rect(r.x+12,r.y+8,r.width-24,r.height-28),duffle,ScaleMode.ScaleToFit);
            else
            {
                var prior = GUI.matrix;
                if (r.height > r.width) GUIUtility.RotateAroundPivot(90,r.center);
                float w = Mathf.Max(r.width,r.height)*.78f;
                GUI.DrawTexture(new Rect(r.center.x-w/2,r.center.y-w*.27f,w,w*.54f),bill,ScaleMode.ScaleToFit);
                GUI.matrix = prior;
            }
            float width = large ? 84 : 60;
            var price = new Rect(r.xMax-width-9,r.yMax-36,width,27);
            Panel(price.x,price.y,width,27,Chip,4);
            Text(price,Money(large ? bag.StoredAt(i) : Backpack.StackValue),17,Mint,heavy,TextAnchor.MiddleCenter);
        }

        void Grid(Backpack bag, string title, string caption)
        {
            var origin = Origin(bag);
            float x = origin.x;
            int c = Cell(bag), width = c*bag.Width;
            Card(x-31,-341,width+62,641);
            Text(new Rect(x,-323,270,28),caption,16,Yellow,heavy);
            Text(new Rect(x,-299,width-128,72),title,54,Paper,headline);
            Text(new Rect(x+width-170,-283,166,40),bag.Used+" / "+(bag.Width*bag.Height)+" cells",20,Muted,body,TextAnchor.MiddleRight);
            for (int row = 0; row < bag.Height; row++)
                for (int col = 0; col < bag.Width; col++)
                {
                    var r = new Rect(x+col*c,origin.y+row*c,c,c);
                    Panel(r.x+3,r.y+3,c-6,c-6,new Color32(30,46,49,255),6);
                    Text(r,"+",19,new Color32(105,126,123,255),body,TextAnchor.MiddleCenter);
                }
            for (int i = 0; i < bag.Count; i++)
            {
                var r = Slot(bag,bag[i]);
                bool active = source == bag && selected == i;
                if (!active || !dragging) Item(bag,i,r,active || !dragging && r.Contains(pointer));
            }
        }

        public void Draw(float w, float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            Panel(-w,-h,2*w,2*h,new Color32(9,19,21,188));
            Grid(inventory.pack,"BACKPACK","O N   Y O U");
            Grid(inventory.stash,"STASH","G A R A G E    /    R O B M E");
            GUI.DrawTexture(new Rect(526,-318,70,12),stripes,ScaleMode.ScaleToFit);
            string action = selected < 0 ? "Select an item" :
                (source == inventory.pack ? "Stash " : "Take ") + (source.IsDuffle(selected) ? "cash duffle bag" : "cash stack");
            Button(MoveButton,action,false,selected >= 0);
            Button(AllButton,"STASH ALL  >",true,inventory.pack.Count > 0);
            Panel(-631,310,1262,58,Dark,8);
            Text(new Rect(-606,313,383,50),message,20,Mint,heavy);
            Text(new Rect(-192,313,435,50),"Shift + Click    Quick transfer",20,Paper);
            Button(RotateButton,"R    Rotate",false,selected >= 0 && !source.IsDuffle(selected));
            Button(CloseButton,"Esc    Close");
            if (!dragging) return;
            var target = UnderPointer();
            var grid = target ?? source;
            var area = Placement(grid);
            var rect = Slot(grid,area);
            if (target == null) rect.position = pointer-grab*Cell(grid);
            Item(source,selected,rect,true,target != null && target.Fits(area,target == source ? selected : -1));
        }
    }
}
