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
        readonly Texture2D pick=Resources.Load<Texture2D>("JobUI/HookPick"), picks=Resources.Load<Texture2D>("JobUI/Lockpicks");
        readonly Texture2D tie=Resources.Load<Texture2D>("JobUI/ZipTie"), bundle=Resources.Load<Texture2D>("JobUI/TieBundle");
        readonly Texture2D duffle = Resources.Load<Texture2D>("JobUI/Duffle");
        readonly Texture2D bill = Resources.Load<Texture2D>("JobUI/Bill");
        readonly Texture2D stripes = Resources.Load<Texture2D>("JobUI/Stripes");
        static readonly Rect CashButton = new(-600,86,416,55);
        static readonly Rect DropButton = new(-600,151,201,53);
        static readonly Rect DiscardButton = new(-385,151,201,53);
        static readonly Rect MoveButton = new(-600,217,201,58);
        static readonly Rect AllButton = new(-385,217,201,58);
        static readonly Rect CloseButton = new(458,311,162,54);
        static readonly Rect RotateButton = new(268,311,171,54);
        static readonly Rect CancelButton = new(-236,59,200,60);
        static readonly Rect ConfirmButton = new(36,59,200,60);
        readonly System.Func<ItemInstance,bool> drop;
        readonly System.Action pickupSound, fullSound;
        bool confirming;
        readonly InteractionUI controls;
        Rect? pressed;
        GUIStyle label;
        internal StashScreen(InteractionUI controls, System.Func<ItemInstance,bool> drop,
            System.Action pickupSound, System.Action fullSound)
        {
            this.controls = controls;
            this.drop = drop;
            this.pickupSound = pickupSound;
            this.fullSound = fullSound;
        }
        GarageInventory inventory;
        Backpack source;
        Backpack Other => source == inventory.pack ? inventory.stash : inventory.pack;
        int selected;
        Vector2 pointer, press, grab;
        bool held, dragging, rotated;
        string message;

        public bool Open => inventory != null;

        public void Show(GarageInventory data)
        {
            inventory = data;
            inventory.stash.DuffleFilled += fullSound;
            confirming = false;
            source = inventory.pack.Count > 0 ? inventory.pack : inventory.stash;
            selected = source.Count - 1;
            message = selected < 0 ? "Both inventories empty" : source == inventory.pack ? "Selected in backpack" : "Selected in stash";
        }

        public void CancelDrag()
        {
            held = dragging = rotated = false;
            pressed = null;
        }

        public void Close()
        {
            if (!Open) return;
            CancelDrag();
            inventory.stash.DuffleFilled -= fullSound;
            inventory = null;
        }

        static int Cell(Backpack bag) => bag.Width == Backpack.Columns ? 92 : 80;
        static Vector2 Origin(Backpack bag) => new(bag.Width == Backpack.Columns ? -576 : -40,-204);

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

        int IndexAt(Backpack bag)
        {
            if (bag != null)
                for (int i = 0; i < bag.Count; i++)
                    if (Slot(bag,bag[i]).Contains(pointer)) return i;
            return -1;
        }

        void Changed(string text)
        {
            message = text;
        }

        void Quick()
        {
            if (selected < 0) return;
            var target = Other;
            string id=source.ItemAt(selected).uuid;
            if (!source.QuickTransfer(selected,target)) { message = "No room · Item kept in place"; return; }
            source = target;
            selected = source.Count - 1;
            for (int i=0;i<source.Count;i++)
            {
                var stack=source.ItemAt(i);
                if (stack.uuid==id || stack.extraIds?.Contains(id)==true) { selected=i; break; }
            }
            pickupSound();
            Changed(target == inventory.pack ? "Moved to backpack" : "Moved to stash");
        }

        void Rotate()
        {
            if (!CanRotate) return;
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

        bool CanRotate => selected>=0 && source.IsCash(selected) && !source.ItemAt(selected).IsChange;
        bool CanUseCash => selected >= 0 && (source.IsDuffle(selected) ?
            source.StoredAt(selected) > 0 : source.IsCash(selected) && source.HasDuffle);

        void UseCash()
        {
            if (selected < 0) return;
            if (source.IsTool(selected)) return;
            int amount=source.ItemAt(selected).Withdrawal;
            bool duffleItem = source.IsDuffle(selected);
            if (!CanUseCash) { message = duffleItem ? "Duffle empty" : "No duffle in this grid"; return; }
            if (duffleItem ? !source.Withdraw(selected) : !source.MoveToDuffle(selected))
            {
                message = duffleItem ? "No space in inventory" : "Duffle full";
                return;
            }
            selected = Mathf.Min(selected,source.Count-1);
            pickupSound();
            Changed(duffleItem ? "Withdrew "+Money(amount) : "Moved to duffle");
        }

        void Remove(bool physical)
        {
            if (selected < 0) return;
            if (physical && !drop(source.ItemAt(selected)))
            {
                message = "No room to drop here";
                return;
            }
            source.Discard(selected);
            selected = Mathf.Min(selected,source.Count-1);
            confirming = false;
            Changed(physical ? "Dropped in garage" : "Item discarded");
        }

        Rect? ButtonAtPointer()
        {
            if (confirming)
            {
                if (CancelButton.Contains(pointer)) return CancelButton;
                if (ConfirmButton.Contains(pointer)) return ConfirmButton;
                return null;
            }
            if (selected >= 0 && DropButton.Contains(pointer)) return DropButton;
            if (selected >= 0 && DiscardButton.Contains(pointer)) return DiscardButton;
            if (CanUseCash && CashButton.Contains(pointer)) return CashButton;
            if (CloseButton.Contains(pointer)) return CloseButton;
            if (MoveButton.Contains(pointer) && selected >= 0) return MoveButton;
            if (AllButton.Contains(pointer) && inventory.pack.Count > 0) return AllButton;
            if (RotateButton.Contains(pointer) && CanRotate) return RotateButton;
            return null;
        }

        void Activate(Rect button)
        {
            if (button == CancelButton) confirming = false;
            else if (button == ConfirmButton) Remove(false);
            else if (button == DiscardButton) confirming = true;
            else if (button == DropButton) Remove(true);
            else if (button == CashButton) UseCash();
            else if (button == CloseButton) Close();
            else if (button == MoveButton) Quick();
            else if (button == RotateButton) Rotate();
            else if (button == AllButton)
            {
                int moved = inventory.pack.StashAll(inventory.stash);
                source = inventory.pack.Count > 0 ? inventory.pack : inventory.stash;
                selected = source.Count - 1;
                if (moved > 0) pickupSound();
                Changed(moved+" stashed · "+(inventory.pack.Count == 0 ? "Backpack empty" : inventory.pack.Count+" left in backpack"));
            }
        }

        public void Tick(Keyboard key, Mouse mouse, Vector2 menuPointer)
        {
            pointer = menuPointer;
            if (key.escapeKey.wasPressedThisFrame || key.tabKey.wasPressedThisFrame)
            {
                if (confirming) { confirming = false; pressed = null; }
                else if (held) CancelDrag();
                else Close();
                return;
            }
            if (confirming && key.qKey.wasPressedThisFrame) { Remove(false); pressed = null; return; }
            if (!confirming && key.rKey.wasPressedThisFrame)
            {
                var grid = UnderPointer();
                int over = IndexAt(grid);
                if (!held && over >= 0) { source = grid; selected = over; }
                Rotate();
            }
            bool click = mouse.leftButton.wasPressedThisFrame;
            if (click) pressed = ButtonAtPointer();
            if (pressed.HasValue)
            {
                if (mouse.leftButton.isPressed) return;
                var button = pressed.Value;
                pressed = null;
                if (mouse.leftButton.wasReleasedThisFrame && ButtonAtPointer() == button) Activate(button);
                return;
            }
            if (confirming) return;
            var target = UnderPointer();
            bool right = mouse.rightButton.wasPressedThisFrame;
            if (!held && (right || key.eKey.wasPressedThisFrame || key.gKey.wasPressedThisFrame || key.qKey.wasPressedThisFrame))
            {
                int hover = IndexAt(target);
                if (hover >= 0) { source = target; selected = hover; }
                else if (right) return;
                if (selected < 0) return;
                if (right || key.qKey.wasPressedThisFrame) confirming = true;
                else if (key.gKey.wasPressedThisFrame) Remove(true);
                else UseCash();
                return;
            }
            if (click)
            {
                if (target == null) return;
                for (int i = 0; i < target.Count; i++)
                {
                    var r = Slot(target,target[i]);
                    if (!r.Contains(pointer)) continue;
                    source = target;
                    selected = i;
                    message = source == inventory.pack ? "Selected in backpack" : "Selected in stash";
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
                int over = IndexAt(target);
                if (target == source && source.IsCash(selected) && source.IsDuffle(over))
                {
                    if (source.MoveToDuffle(selected,over))
                    {
                        selected = over - (selected < over ? 1 : 0);
                        pickupSound();
                        Changed("Moved to duffle");
                    }
                    else message = "Duffle full";
                }
                else if (target != null && source.Transfer(selected,target,Placement(target).position,rotated))
                {
                    if (source != target) pickupSound();
                    selected=IndexAt(target);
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

        void Button(Rect r, string key, string text, bool enabled, bool primary = false)
        {
            controls.Button(r,key,text,primary && enabled ? Yellow : Slate,!held && r.Contains(pointer),
                light:primary && enabled,center:true,enabled:enabled);
        }

        void Item(Backpack bag, int i, Rect r, bool active, bool valid = true)
        {
            var border = !valid ? Coral : active ? Yellow : new Color32(83,125,115,255);
            var fill = !valid ? new Color32(102,48,43,255) : active ? new Color32(66,76,55,255) : new Color32(44,75,69,255);
            Panel(r.x+3,r.y+3,r.width-6,r.height-6,border,7);
            Panel(r.x+5,r.y+5,r.width-10,r.height-10,fill,5);
            if (!active && !dragging && r.Contains(pointer)) Panel(r.x+5,r.y+5,r.width-10,r.height-10,new Color(1,1,1,.12f),5);
            bool large = bag.IsDuffle(i);
            if (bag.IsTool(i))
            {
                int count=bag.ItemAt(i).Quantity;
                Panel(r.x+6,r.y+6,r.width-12,r.height-12,new Color32(210,214,187,255),4);
                GUI.DrawTexture(new Rect(r.x+8,r.y+8,r.width-16,r.height-16),bag.ItemAt(i).IsLockpick ? (count==1?pick:picks) : count==1?tie:bundle,ScaleMode.ScaleToFit);
                var badge=new Rect(r.xMax-45,r.yMax-29,38,22);
                Panel(badge.x,badge.y,badge.width,badge.height,Chip,4);
                Text(badge,"×"+count,15,Paper,heavy,TextAnchor.MiddleCenter);
                return;
            }
            if (large) GUI.DrawTexture(new Rect(r.x+12,r.y+8,r.width-24,r.height-28),duffle,ScaleMode.ScaleToFit);
            else InteractionUI.CashIcon(r,bill);
            float width = large ? 84 : Mathf.Min(60,r.width-18);
            var price = new Rect(r.xMax-width-9,r.yMax-36,width,27);
            Panel(price.x,price.y,width,27,Chip,4);
            Text(price,Money(bag.ItemAt(i).Cash),17,Mint,heavy,TextAnchor.MiddleCenter);
        }

        void Grid(Backpack bag, string title, string caption)
        {
            var origin = Origin(bag);
            float x = origin.x;
            int c = Cell(bag), width = c*bag.Width;
            bool pack = bag == inventory.pack;
            Card(pack ? -631 : x-31,-341,pack ? 478 : width+62,641);
            Text(new Rect(x,-323,270,28),caption,16,Yellow,heavy);
            Text(new Rect(x,-299,width-128,72),title,54,Paper,headline);
            Text(new Rect(x+width-170,-283,166,40),bag.Used+" / "+(bag.Width*bag.Height)+" cells",20,Muted,body,TextAnchor.MiddleRight);
            for (int row = 0; row < bag.Height; row++)
                for (int col = 0; col < bag.Width; col++)
                {
                    var r = new Rect(x+col*c,origin.y+row*c,c,c);
                    controls.Cell(r.x+3,r.y+3,c-6);
                }
            for (int i = 0; i < bag.Count; i++)
            {
                var r = Slot(bag,bag[i]);
                bool active = source == bag && selected == i;
                if (!active || !dragging) Item(bag,i,r,active);
            }
        }

        public void Draw(Vector2 menuPointer)
        {
            pointer = menuPointer;
            if (Event.current.type != EventType.Repaint) return;
            Grid(inventory.pack,"BACKPACK","O N   Y O U");
            Grid(inventory.stash,"STASH","G A R A G E    /    R O B M E");
            GUI.DrawTexture(new Rect(526,-318,70,12),stripes,ScaleMode.ScaleToFit);
            bool hasItem = selected >= 0;
            bool isBag = hasItem && source.IsDuffle(selected);
            string action = source == inventory.pack ? "Stash item" : "Take item";
            if (hasItem && source.IsTool(selected)) Text(CashButton,source.ItemAt(selected).ToolName.ToUpperInvariant()+"  "+source.ItemAt(selected).Quantity+" / "+ItemInstance.StackLimit,19,Paper,heavy,TextAnchor.MiddleCenter);
            else Button(CashButton,"E",isBag ? "Withdraw "+Money(source.ItemAt(selected).Withdrawal) : "Move to duffle",CanUseCash);
            Button(DropButton,"G","Drop",hasItem);
            controls.Button(DiscardButton,"Q","Discard",Slate,!held && DiscardButton.Contains(pointer),
                danger:true,center:true,enabled:hasItem);
            Button(MoveButton,null,action,hasItem);
            Button(AllButton,null,"Stash all",inventory.pack.Count > 0,true);
            Panel(-631,306,1262,64,Dark,8);
            Text(new Rect(-606,313,325,50),message,18,Mint,heavy);
            controls.Hint(-264,338,"LMB","Drag",false,18);
            controls.Hint(-112,338,"SHIFT + LMB","Quick transfer",false,18);
            Button(RotateButton,"R","Rotate",CanRotate);
            Button(CloseButton,"ESC","Close",true);
            if (dragging) DrawDrag();
            if (confirming)
            {
                Panel(-640,-350,1280,728,new Color(.01f,.06f,.07f,.79f),9);
                Card(-273,-152,546,304);
                Text(new Rect(-236,-122,472,32),"P E R M A N E N T   A C T I O N",15,Coral,heavy);
                string item = source.IsTool(selected) ? source.ItemAt(selected).ToolLabel.ToUpperInvariant() : isBag ? "DUFFLE AND "+Money(source.StoredAt(selected)) : Money(source.ItemAt(selected).Cash);
                Text(new Rect(-236,-81,472,54),"DISCARD "+item+"?",38,Paper,headline);
                Text(new Rect(-236,-18,472,55),"You can’t recover this. Drop it instead to pick it up later.",18,Muted);
                Button(CancelButton,"ESC","Cancel",true);
                controls.Button(ConfirmButton,"Q","Discard",Coral,ConfirmButton.Contains(pointer),light:true,center:true);
            }
        }

        void DrawDrag()
        {
            var target = UnderPointer();
            var grid = target ?? source;
            var area = Placement(grid);
            var rect = Slot(grid,area);
            if (target == null) rect.position = pointer-grab*Cell(grid);
            int over = IndexAt(target);
            bool deposit = target == source && source.IsCash(selected) && source.IsDuffle(over);
            bool valid = deposit ? source.StoredAt(over)+source.ItemAt(selected).Cash <= Backpack.DuffleCapacity :
                target != null && (target.Fits(area,target == source ? selected : -1) || target.CanMergeAt(source.ItemAt(selected),area.position));
            Item(source,selected,InteractionUI.VisibleDrag(rect),true,valid);
        }
    }
}
