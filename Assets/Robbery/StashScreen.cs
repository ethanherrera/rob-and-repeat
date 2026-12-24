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
        readonly Texture2D bill = Resources.Load<Texture2D>("JobUI/Bill");
        readonly Texture2D stripes = Resources.Load<Texture2D>("JobUI/Stripes");
        static readonly Rect CombineButton=new(-600,136,416,42);
        readonly MedicineHold medicine;
        bool ShowMedicine => medicine!=null && !source.IsPocket && SelectedControls is ItemInstance { IsMedicine:true };
        bool ShowCombine => ShowMedicine || SelectedControls?.ShowCombineShortcut==true;
        string TradeHint=>!ShowCombine && SelectedControls is ItemInstance piece ? Barter.Use(piece.definitionId) : null;
        bool ExtraRow=>ShowCombine || TradeHint!=null;
        Rect PrimaryButton => new(-600,86,202,ExtraRow ? 45 : 55);
        Rect SplitButton => new(-391,86,207,ExtraRow ? 45 : 55);
        IInventoryItemControls SelectedControls => selected>=0 && selected<source.Count ? source.ItemAt(selected) : null;
        bool DualAction => SelectedControls is { CanSeparate:true, Primary:not InventoryPrimary.Separate };
        Rect CashButton => new(-600,86,416,ExtraRow ? 45 : 55);
        Rect DropButton => ExtraRow ? new(-600,183,201,42) : new(-600,151,201,53);
        Rect DiscardButton => ExtraRow ? new(-385,183,201,42) : new(-385,151,201,53);
        Rect MoveButton => ExtraRow ? new(-600,230,201,45) : new(-600,217,201,58);
        Rect AllButton => ExtraRow ? new(-385,230,201,45) : new(-385,217,201,58);
        static readonly Rect CloseButton = new(440,311,180,54);
        static readonly Rect RotateButton = new(254,311,171,54);
        static readonly Rect CancelButton = new(-236,59,200,60);
        static readonly Rect ConfirmButton = new(36,59,200,60);
        readonly System.Func<ItemInstance,bool> drop;
        readonly InventoryActions actions;
        readonly Withdrawal withdrawal=new();
        readonly System.Action fullSound;
        bool confirming;
        readonly InteractionUI controls;
        Rect? pressed;
        GUIStyle label;
        internal StashScreen(InteractionUI controls, System.Func<ItemInstance,bool> drop,
            InventoryActions actions, System.Action fullSound, MedicineHold medicine=null)
        {
            this.medicine=medicine;
            this.controls = controls;
            this.drop = drop;
            this.actions = actions;
            this.fullSound = fullSound;
        }
        GarageInventory inventory;
        string owner,containerTitle;
        bool Searching => owner!=null;
        bool CanTransfer => selected>=0 && selected<source.Count && source.Delivery==null && (!Searching || source.IsPocket || Other.Accepts(source.ItemAt(selected)));
        string Selection => source.IsPocket ? "Selected in "+containerTitle.ToLowerInvariant() : "Selected in stash";

        internal void ShowPockets(Backpack pack,Pockets pockets)
        {
            Show(new GarageInventory {pack=pack,stash=pockets.Grid});
            owner=pockets.Owner;
            containerTitle=pockets.Title;
            source=pockets.Grid;
            selected=source.Count-1;
            message=source.Delivery!=null?"Move the sealed parcel here":selected<0 ? "Empty" : "Selected in "+containerTitle.ToLowerInvariant();
        }
        internal System.Action<Backpack,int> Inspect;
        internal void Reselect(Backpack grid,int index)
        {
            source=grid;
            selected=index;
            CancelDrag();
        }
        bool Inspectable => Inspect!=null && SelectedControls is ItemInstance { IsJewelBag:true };
        Backpack source;
        Backpack Other => source == inventory.pack ? inventory.stash : inventory.pack;
        int selected;
        Vector2 pointer, press, grab;
        bool held, dragging, rotated, quickPending;
        string message;

        public bool Open => inventory != null;

        public void Show(GarageInventory data)
        {
            inventory = data;
            inventory.stash.DuffleFilled += fullSound;
            confirming = false;
            source = inventory.pack.Count > 0 ? inventory.pack : inventory.stash;
            selected = source.Count - 1;
            message = selected < 0 ? "Both inventories empty" : source == inventory.pack ? "Selected in backpack" : Selection;
        }

        public void CancelDrag()
        {
            medicine?.Cancel();
            withdrawal.Cancel();
            held = dragging = rotated = quickPending = false;
            pressed = null;
        }

        public void Close()
        {
            if (!Open) return;
            CancelDrag();
            inventory.stash.DuffleFilled -= fullSound;
            inventory = null;
            owner=null;
        }

        static int Cell(Backpack bag) => bag.IsPocket ? 132 : bag.Width == Backpack.Columns ? 92 : 80;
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
            if (!CanTransfer) return;
            if (!actions.Quick(source,selected,target)) { message = "No space in inventory"; return; }
            if(target.Delivery!=null){ selected=-1;Changed("Parcel delivered");return; }
            source = target;
            selected = source.Count - 1;
            for (int i=0;i<source.Count;i++)
            {
                var stack=source.ItemAt(i);
                if (stack.uuid==id || stack.extraIds?.Contains(id)==true) { selected=i; break; }
            }
            Changed(target.Delivery!=null?"Parcel delivered":target == inventory.pack ? "Moved to backpack" : "Moved to stash");
        }

        void Rotate()
        {
            if (!CanRotate || quickPending) return;
            if (held)
            {
                grab = new Vector2(grab.y,grab.x);
                rotated = !rotated;
                dragging = true;
            }
            else if (actions.Place(source,selected,source,source[selected].position,true)) Changed("Stack rotated");
            else message = "No room to rotate";
        }

        RectInt Placement(Backpack target)
        {
            var area = source[selected];
            if (rotated) area.size = new Vector2Int(area.height,area.width);
            area.position = Vector2Int.RoundToInt((pointer-Origin(target))/Cell(target)-grab);
            int over=IndexAt(target);
            if (over>=0 && target.CanMergeAt(source.ItemAt(selected),target[over].position))
                area.position=target[over].position;
            return area;
        }

        bool CanRotate => SelectedControls?.CanRotate==true;
        bool CanUsePrimary => SelectedControls!=null && SelectedControls.Primary!=InventoryPrimary.None &&
            (SelectedControls.Primary!=InventoryPrimary.DepositCash || source.HasBagFor(source.ItemAt(selected)));

        void UseItem(bool combine=false)
        {
            if (selected<0) return;
            if (Inspectable && !combine) { Inspect(source,selected); return; }
            string result;
            bool moved=combine ? actions.Combine(source,selected,out result) : actions.Primary(source,selected,out result);
            if (moved) selected=Mathf.Min(selected,source.Count-1);
            if (result!=null) Changed(result);
        }

        void Remove(bool physical)
        {
            if (selected < 0) return;
            if (physical && !drop(source.ItemAt(selected)))
            {
                message = "No room to drop here";
                return;
            }
            if (physical) source.Discard(selected);
            else actions.Discard(source,selected);
            selected = Mathf.Min(selected,source.Count-1);
            confirming = false;
            Changed(physical ? "Item dropped" : "Item discarded");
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
            if (!ShowMedicine && ShowCombine && CombineButton.Contains(pointer)) return CombineButton;
            if (DualAction && PrimaryButton.Contains(pointer)) return PrimaryButton;
            if (!DualAction && (Inspectable || CanUsePrimary) && CashButton.Contains(pointer)) return CashButton;
            if (CloseButton.Contains(pointer)) return CloseButton;
            if (MoveButton.Contains(pointer) && CanTransfer) return MoveButton;
            if (!Searching && AllButton.Contains(pointer) && inventory.pack.Count > 0) return AllButton;
            if (RotateButton.Contains(pointer) && CanRotate) return RotateButton;
            return null;
        }

        void Activate(Rect button)
        {
            if (button == CancelButton) confirming = false;
            else if (button == ConfirmButton) Remove(false);
            else if (button == DiscardButton) confirming = true;
            else if (button == DropButton) Remove(true);
            else if (button == CombineButton) UseItem(true);
            else if (button == CashButton || button == PrimaryButton) UseItem();
            else if (button == CloseButton) Close();
            else if (button == MoveButton) Quick();
            else if (button == RotateButton) Rotate();
            else if (button == AllButton)
            {
                int moved = actions.StashAll(inventory.pack,inventory.stash);
                source = inventory.pack.Count > 0 ? inventory.pack : inventory.stash;
                selected = source.Count - 1;
                Changed(moved+" stashed · "+(inventory.pack.Count == 0 ? "Backpack empty" : inventory.pack.Count+" left in backpack"));
            }
        }

        public void Tick(Keyboard key, Mouse mouse, Vector2 menuPointer)
        {
            pointer = menuPointer;
            var command=InventoryInput.Read(key,confirming);
            if (!confirming && !held && !pressed.HasValue)
            {
                var grid=UnderPointer();
                int hover=IndexAt(grid);
                if (hover>=0 && grid.Delivery==null && (source!=grid || selected!=hover))
                {
                    source=grid;
                    selected=hover;
                    message=source==inventory.pack ? "Selected in backpack" : Selection;
                }
                if (medicine!=null && medicine.Tick(source,selected,command,key,mouse,CombineButton.Contains(pointer)))
                {
                    selected=Mathf.Min(selected,source.Count-1);
                    return;
                }
                if (!Inspectable && withdrawal.Tick(source,selected,ref command,key,mouse,(DualAction ? SplitButton : CashButton).Contains(pointer),actions,Changed)) return;
            }
            if (command==InventoryCommand.Close) { Close(); return; }
            if (command==InventoryCommand.Cancel)
            {
                if (confirming) { confirming = false; pressed = null; }
                else if (held) CancelDrag();
                else Close();
                return;
            }
            if (command==InventoryCommand.Confirm) { Remove(false); pressed = null; return; }
            if (command==InventoryCommand.Rotate)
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
            if (!held && (command is InventoryCommand.Transfer or InventoryCommand.Combine or InventoryCommand.Drop or InventoryCommand.Discard))
            {
                int hover = IndexAt(target);
                if (hover >= 0) { source = target; selected = hover; }
                if(source.Delivery!=null)return;
                if (selected < 0) return;
                if (command==InventoryCommand.Discard) confirming = true;
                else if (command==InventoryCommand.Drop) Remove(true);
                else UseItem(command==InventoryCommand.Combine);
                return;
            }
            if (click)
            {
                if (target == null || target.Delivery!=null) return;
                for (int i = 0; i < target.Count; i++)
                {
                    var r = Slot(target,target[i]);
                    if (!r.Contains(pointer)) continue;
                    source = target;
                    selected = i;
                    message = source == inventory.pack ? "Selected in backpack" : Selection;
                    quickPending=key.shiftKey.isPressed;
                    press = pointer;
                    grab = (pointer-r.position)/Cell(source);
                    held = true;
                    break;
                }
            }
            if (!held) return;
            if (quickPending)
            {
                if (mouse.leftButton.isPressed) return;
                if (mouse.leftButton.wasReleasedThisFrame && source==target && IndexAt(target)==selected) Quick();
                CancelDrag();
                return;
            }
            if (Vector2.Distance(pointer,press) > 5) dragging = true;
            if (mouse.leftButton.isPressed) return;
            if (dragging)
            {
                int over = IndexAt(target);
                if (target!=null && source.IsLoot(selected) && target.IsBag(over))
                {
                    if (actions.DepositAt(source,selected,target,over))
                    {
                        selected = over - (source==target && selected < over ? 1 : 0);
                        source=target;
                        Changed("Moved to bag");
                    }
                    else message = "Wrong bag or not enough room";
                }
                else if (target != null && actions.Place(source,selected,target,Placement(target).position,rotated))
                {
                    selected=target.Delivery!=null?-1:IndexAt(target);
                    source = target;
                    Changed(target.Delivery!=null?"Parcel delivered":"Item moved");
                }
                else message = "Doesn’t fit";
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

        internal void Item(Backpack bag, int i, Rect r, bool active, bool valid = true,bool inspecting=false)
        {
            if (bag.ItemAt(i) is { IsJewelry:true } jewel)
            {
                controls.Jewel(r,jewel.definitionId,jewel.Worth,active,jewel.Quantity,valid);
                return;
            }
            var border = !valid ? Coral : active ? Yellow : new Color32(83,125,115,255);
            var fill = !valid ? new Color32(102,48,43,255) : active ? new Color32(66,76,55,255) : new Color32(44,75,69,255);
            Panel(r.x+3,r.y+3,r.width-6,r.height-6,border,7);
            Panel(r.x+5,r.y+5,r.width-10,r.height-10,fill,5);
            if (!inspecting && !active && !dragging && r.Contains(pointer)) Panel(r.x+5,r.y+5,r.width-10,r.height-10,new Color(1,1,1,.12f),5);
            if (bag.ItemAt(i).IsWeapon || bag.ItemAt(i).IsAccess) { controls.EquipmentIcon(r,bag.ItemAt(i)); return; }
            if (bag.ItemAt(i).IsAmmo) { controls.AmmoIcon(r,bag.ItemAt(i)); return; }
            bool large = bag.IsBag(i);
            if (bag.IsTool(i))
            {
                int count=bag.ItemAt(i).Quantity;
                Panel(r.x+6,r.y+6,r.width-12,r.height-12,new Color32(210,214,187,255),4);
                GUI.DrawTexture(new Rect(r.x+8,r.y+8,r.width-16,r.height-16),bag.ItemAt(i).Goods!=null ? bag.ItemAt(i).Goods.Icon : bag.ItemAt(i).IsCutters ? Barter.Art : bag.ItemAt(i).IsMedicine ? medicine.Art(bag.ItemAt(i).IsShot) : bag.ItemAt(i).IsLockpick ? (count==1?pick:picks) : count==1?tie:bundle,ScaleMode.ScaleToFit);
                var badge=new Rect(r.xMax-45,r.yMax-29,38,22);
                Panel(badge.x,badge.y,badge.width,badge.height,Chip,4);
                Text(badge,"×"+count,13,Paper,heavy,TextAnchor.MiddleCenter);
                return;
            }
            if (large) GUI.DrawTexture(new Rect(r.x+12,r.y+8,r.width-24,r.height-28),bag.ItemAt(i).Bag.Art,ScaleMode.ScaleToFit);
            else InteractionUI.CashIcon(r,bill);
            if (large && r.width<75) return;
            float width = Mathf.Min(large ? 84 : 60,r.width-12);
            var price = new Rect(r.xMax-width-9,r.yMax-36,width,27);
            Panel(price.x,price.y,width,27,Chip,4);
            Text(price,Money(bag.ItemAt(i).Worth),17,Mint,heavy,TextAnchor.MiddleCenter);
        }

        void Grid(Backpack bag, string title, string caption)
        {
            var origin = Origin(bag);
            float x = origin.x;
            int c = Cell(bag), width = bag.IsPocket ? 610 : c*bag.Width;
            bool pack = bag == inventory.pack;
            Card(pack ? -631 : x-31,-341,pack ? 478 : width+62,641);
            Text(new Rect(x,-323,270,28),caption,16,Yellow,heavy);
            Text(new Rect(x,-299,width-128,72),title,54,Paper,headline);
            Text(new Rect(x+width-170,-283,166,40),bag.Used+" / "+(bag.DisplaySlots>0 ? bag.DisplaySlots : bag.Width*bag.Height)+" cells",20,Muted,body,TextAnchor.MiddleRight);
            for (int row = 0; row < bag.Height; row++)
                for (int col = 0; col < bag.Width; col++)
                {
                    if(bag.DisplaySlots>0 && row*bag.Width+col>=bag.DisplaySlots)continue;
                    var r = new Rect(x+col*c,origin.y+row*c,c,c);
                    controls.Cell(r.x+3,r.y+3,c-6);
                }
            for (int i = 0; i < bag.Count; i++)
            {
                var r = Slot(bag,bag[i]);
                bool active = source == bag && selected == i;
                if (!active || !dragging) Item(bag,i,r,active);
                if (active) withdrawal.Draw(bag.ItemAt(i),r);
            }
        }

        public void Draw(Vector2 menuPointer)
        {
            pointer = menuPointer;
            if (Event.current.type != EventType.Repaint) return;
            Grid(inventory.pack,"BACKPACK","O N   Y O U");
            Grid(inventory.stash,Searching?containerTitle:"STASH",owner ?? "G A R A G E    /    R O B M E");
            if (Searching && source.IsPocket && selected>=0)
                Text(new Rect(-40,86,396,48),DiscardName(source,selected),30,Paper,headline);
            if (!Searching) GUI.DrawTexture(new Rect(526,-318,70,12),stripes,ScaleMode.ScaleToFit);
            bool hasItem = selected >= 0;
            var binding=SelectedControls;
            string action = inventory.stash.Delivery!=null?"Deliver":Searching ? "Take item" : source == inventory.pack ? "Stash item" : "Take item";
            if (Inspectable) Button(CashButton,"E","Open bag",true);
            else if (DualAction)
            {
                controls.HoldButton(SplitButton,source.ItemAt(selected),SplitButton.Contains(pointer));
                Button(PrimaryButton,"E",binding.PrimaryLabel,true);
            }
            else if (hasItem && source.ItemAt(selected).CanSeparate)
                controls.HoldButton(CashButton,source.ItemAt(selected),CashButton.Contains(pointer));
            else if (CanUsePrimary) Button(CashButton,"E",binding.PrimaryLabel,true);
            else if (hasItem && source.ItemAt(selected).IsCutters) Text(CashButton,"Reserve cutters",20,Paper,heavy,TextAnchor.MiddleCenter);
            else if (hasItem && source.ItemAt(selected).IsMagazine) Text(CashButton,"Empty magazine",19,Muted,heavy,TextAnchor.MiddleCenter);
            else if (hasItem && source.ItemAt(selected).IsWeapon) Text(CashButton,source.ItemAt(selected).WeaponInfo.FullLabel,19,Paper,heavy,TextAnchor.MiddleCenter);
            else if (hasItem && source.ItemAt(selected).IsAccess) Text(CashButton,source.ItemAt(selected).AccessName,22,Paper,heavy,TextAnchor.MiddleCenter);
            else if (hasItem) Text(CashButton,source.IsBag(selected) ? "Empty bag" : "No matching bag in this grid",18,Muted,heavy,TextAnchor.MiddleCenter);
            if (TradeHint is string use)
                Text(CombineButton,use,16,Mint,heavy,TextAnchor.MiddleCenter);
            else if (ShowMedicine) medicine.Draw(controls,CombineButton,source.ItemAt(selected),CombineButton.Contains(pointer));
            else if (ShowCombine) Button(CombineButton,"SHIFT + E","Combine stacks",true);
            Button(DropButton,"G","Drop",hasItem);
            controls.Button(DiscardButton,"Q","Discard",Slate,!held && DiscardButton.Contains(pointer),
                danger:true,center:true,enabled:hasItem);
            if (Searching)
            {
                controls.Button(MoveButton,null,action,Slate,CanTransfer && MoveButton.Contains(pointer),danger:true,center:true);
                if (!CanTransfer) controls.Disabled(MoveButton.x,MoveButton.y,MoveButton.width,MoveButton.height);
            }
            else Button(MoveButton,null,action,hasItem);
            if (!Searching) Button(AllButton,null,"Stash all",inventory.pack.Count > 0,true);
            Panel(-631,306,1262,64,Dark,8);
            Text(new Rect(-606,313,325,50),message,18,Mint,heavy);
            controls.Hint(-264,338,"LMB","Select / drag",false,18);
            controls.Hint(-69,338,"SHIFT + LMB","Quick transfer",false,18);
            if (CanRotate) Button(RotateButton,"R","Rotate",true);
            Button(CloseButton,"TAB / ESC","Close",true);
            if (dragging) DrawDrag();
            if (confirming)
            {
                Panel(-640,-350,1280,728,new Color(.01f,.06f,.07f,.79f),9);
                Card(-273,-152,546,304);
                Text(new Rect(-236,-122,472,32),"P E R M A N E N T   A C T I O N",15,Coral,heavy);
                string item=DiscardName(source,selected);
                Text(new Rect(-236,-81,472,54),"DISCARD "+item+"?",item.Length>19 ? 30 : 38,Paper,headline);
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
            bool deposit = target!=null && source.IsLoot(selected) && target.IsBag(over);
            bool valid = deposit ? source.CanDeposit(selected,target,over) :
                target != null && (source==target || target.Accepts(source.ItemAt(selected))) && (target.Fits(area,target == source ? selected : -1) || target.CanMergeAt(source.ItemAt(selected),area.position));
            Item(source,selected,InteractionUI.VisibleDrag(rect),true,valid);
        }
    }
}
