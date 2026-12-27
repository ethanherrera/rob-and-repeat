using UnityEngine;
using UnityEngine.InputSystem;
using static RobAndRepeat.Robbery;

namespace RobAndRepeat
{
    // The stash and jewelry inspector share a scrolling window into the same inventory.
    internal sealed class StashViewport
    {
        internal readonly int Rows;
        internal StashViewport(int rows) => Rows=rows;
        internal int First {get;private set;}
        bool sliding;
        float grab,edgeTime;
        internal void Reset() { First=0;sliding=false;edgeTime=0; }
        internal void Reveal(RectInt area)
        {
            First=Mathf.Clamp(First,Mathf.Max(0,area.yMax-Rows),area.y);
        }
        static Rect Track(Rect view)=>new(view.xMax+7,view.y,14,view.height);
        Rect Thumb(Rect view,int rows)
        {
            var track=Track(view);
            return new Rect(track.x,track.y+First*view.height/rows,track.width,Rows*view.height/rows);
        }
        internal void Draw(Rect view,int rows)
        {
            if(rows<=Rows)return;
            var thumb=Thumb(view,rows);
            Panel(thumb.x+4,view.y,6,view.height,Slate,3);
            Panel(thumb.x+2,thumb.y,10,thumb.height,sliding?Yellow:Mint,5);
        }
        internal bool Tick(Rect view,int rows,Mouse mouse,Vector2 point,bool dragging)
        {
            if(rows<=Rows)return false;
            var track=Track(view);
            if(!dragging && mouse.leftButton.wasPressedThisFrame && track.Contains(point))
            {
                var thumb=Thumb(view,rows);
                grab=thumb.Contains(point)?point.y-thumb.y:thumb.height/2;
                sliding=true;
            }
            if(sliding)
            {
                First=Mathf.Clamp(Mathf.RoundToInt((point.y-track.y-grab)*rows/track.height),0,rows-Rows);
                sliding=mouse.leftButton.isPressed;
                return true;
            }
            int delta=0;
            if(view.Contains(point)||track.Contains(point))
            {
                float wheel=mouse.scroll.ReadValue().y;
                if(wheel!=0)delta=wheel<0?1:-1;
                else if(dragging && Time.unscaledTime>=edgeTime)
                    delta=point.y<view.y+22?-1:point.y>view.yMax-22?1:0;
            }
            if(delta!=0)
            {
                First=Mathf.Clamp(First+delta,0,rows-Rows);
                edgeTime=Time.unscaledTime+.18f;
            }
            return false;
        }
    }

    internal sealed partial class StashScreen
    {
        readonly Font body = Resources.Load<Font>("JobUI/Barlow-SemiBold");
        readonly Font heavy = Resources.Load<Font>("JobUI/Barlow-ExtraBold");
        readonly Font headline = Resources.Load<Font>("JobUI/BarlowCondensed-ExtraBoldItalic");
        readonly Texture2D stripes = Resources.Load<Texture2D>("JobUI/Stripes");
        static readonly Rect CombineButton=new(-600,194,416,40);
        readonly MedicineHold medicine;
        bool ShowMedicine => medicine!=null && !source.IsPocket && SelectedControls is ItemInstance { IsMedicine:true };
        bool ShowCombine => ShowMedicine || SelectedControls?.ShowCombineShortcut==true;
        string TradeHint=>!ShowCombine && SelectedControls is ItemInstance piece ? Barter.Use(piece.definitionId) : null;
        bool ShowWithdrawAll => SelectedControls is ItemInstance { CanWithdrawAll:true };
        bool ExtraRow=>ShowWithdrawAll || ShowCombine || TradeHint!=null;
        Rect PrimaryButton => new(-600,144,202,46);
        Rect SplitButton => new(-391,144,207,46);
        IInventoryItemControls SelectedControls => selected>=0 && selected<source.Count ? source.ItemAt(selected) : null;
        bool DualAction => SelectedControls is { CanSeparate:true, Primary:not InventoryPrimary.Separate };
        Rect CashButton => new(-600,144,416,46);
        Rect DropButton => ExtraRow ? new(-600,238,201,40) : new(-600,202,201,52);
        Rect DiscardButton => ExtraRow ? new(-385,238,201,40) : new(-385,202,201,52);
        Rect MoveButton => ExtraRow ? new(-600,282,201,40) : new(-600,264,201,58);
        Rect AllButton => ExtraRow ? new(-385,282,201,40) : new(-385,264,201,58);
        static readonly Rect CloseButton = new(440,344,180,49);
        static readonly Rect RotateButton = new(254,344,171,49);
        static readonly Rect CancelButton = new(-236,59,200,60);
        static readonly Rect ConfirmButton = new(36,59,200,60);
        readonly System.Func<ItemInstance,bool> drop;
        readonly InventoryActions actions;
        internal readonly Withdrawal withdrawal=new();
        readonly SortTap sortTap=new();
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
        string Selection => source.IsProtected?"Selected in pockets":source.IsPocket ? "Selected in "+containerTitle.ToLowerInvariant() : "Selected in stash";

        ISearchContainer container;
        System.Action onTheft;
        int originalUnits;

        static int Units(Backpack grid)
        {
            int units=0;
            for(int i=0;i<grid.Count;i++)
            {
                var item=grid.ItemAt(i);
                // Count dollars, not stacks. Splitting or merging cash in the
                // drawer is legal, removing either half is still a transfer.
                units+=item.IsCash ? item.Cash : item.Quantity;
            }
            return units;
        }

        internal void ShowPockets(Backpack pack,ISearchContainer pockets,System.Action noticeTheft=null)
        {
            // Show selects the source immediately when the pack is empty.
            containerTitle=pockets.Title;
            Show(new GarageInventory {pack=pack,stash=pockets.Grid});
            container=pockets;
            // The world is paused. Resolve theft once when play resumes, even for
            // partial stack transfers, without reacting to browsing or failed drops.
            onTheft=pockets.IllegalTake && !pockets.IllegalSearch ? noticeTheft : null;
            originalUnits=Units(pockets.Grid);
            owner=pockets.Owner;
            source=pockets.Grid;
            selected=source.Count-1;
            message=source.Delivery!=null?"Move the sealed parcel here":selected<0 ? "Empty" : "Selected in "+containerTitle.ToLowerInvariant();
        }
        internal System.Action<Backpack,int> Inspect;
        internal void Reselect(Backpack grid,int index)
        {
            source=grid;
            selected=index;
            RevealSelection();
            CancelDrag();
        }
        bool Inspectable => Inspect!=null && SelectedControls is ItemInstance { IsJewelBag:true };
        internal Backpack PlayerPockets;
        internal bool ShowPocketRetention { get; set; }=true;
        Backpack ProtectedGrid=>PlayerPockets??inventory.Pockets;
        Backpack source;
        Backpack Other => source == inventory.pack ? inventory.stash : inventory.pack;
        int selected;
        Vector2 pointer, press, grab;
        bool held, dragging, rotated, quickPending;
        string message;
        float padMessageUntil;

        public bool Open => inventory != null;

        public void Show(GarageInventory data)
        {
            inventory = data;
            scroll.Reset();
            inventory.stash.DuffleFilled += fullSound;
            confirming = false;
            source = inventory.pack.Count > 0 ? inventory.pack : inventory.stash;
            selected = source.Count - 1;
            RevealSelection();
            message = selected < 0 ? "Both inventories empty" : source == inventory.pack ? "Selected in backpack" : Selection;
        }

        public void CancelDrag()
        {
            medicine?.Cancel();
            withdrawal.Cancel();
            sortTap.Cancel();
            held = dragging = rotated = quickPending = false;
            pressed = null;
        }

        public void Close()
        {
            if (!Open) return;
            CancelDrag();
            if(onTheft!=null && Units(inventory.stash)<originalUnits)onTheft();
            onTheft=null;
            container=null;
            inventory.stash.DuffleFilled -= fullSound;
            inventory = null;
            owner=containerTitle=null;
        }

        const int VisibleRows=8;
        readonly StashViewport scroll=new(VisibleRows);
        static Rect View(Backpack bag)=>Slot(bag,new RectInt(0,0,bag.Width,Mathf.Min(VisibleRows,bag.Height)));
        int First(Backpack bag)=>bag.Height>VisibleRows?scroll.First:0;
        Rect VisibleSlot(Backpack bag,RectInt area)
        {
            area.y-=First(bag);
            return Slot(bag,area);
        }
        static float Cell(Backpack bag) => GridPitch(bag.IsPocket ? 132 : bag.IsPlayerPack || bag.IsProtected ? 57f : 64f);
        static Vector2 Origin(Backpack bag) => bag.IsPlayerPack ? new(-605,-246) : bag.IsProtected ? new(-294,-246) : bag.IsPocket ? new(-40,-204) : new(24,-246);

        internal static Rect Slot(Backpack bag, RectInt area)
        {
            float c = Cell(bag);
            return new Rect(Origin(bag) + (Vector2)area.position*c,(Vector2)area.size*c);
        }

        Backpack UnderPointer()
        {
            if(View(ProtectedGrid).Contains(pointer))return ProtectedGrid;
            var bag = pointer.x < -110 ? inventory.pack : inventory.stash;
            return View(bag).Contains(pointer) ? bag : null;
        }

        int IndexAt(Backpack bag)
        {
            if (bag != null)
                for (int i = 0; i < bag.Count; i++)
                    if (VisibleSlot(bag,bag[i]).Contains(pointer)) return i;
            return -1;
        }

        void WithdrawAll()
        {
            withdrawal.Cancel();
            actions.WithdrawAll(source,selected,Changed);
        }

        void Changed(string text)
        {
            message = text;
            padMessageUntil=Time.unscaledTime+1.8f;
        }

        void RevealSelection()
        {
            if (selected>=0 && source.Height>VisibleRows) scroll.Reveal(source[selected]);
        }

        void Quick()
        {
            if (selected < 0) return;
            var target = Other;
            string id=source.ItemAt(selected).uuid;
            if (!CanTransfer) return;
            if (!actions.Quick(source,selected,target)) { message = "No space in inventory"; return; }
            selected=-1;
            if(target.Delivery!=null){Changed("Parcel delivered");return;}
            // Reveal the receiving stack without moving the selection out of the source.
            if(target.Height>VisibleRows)
                for(int i=0;i<target.Count;i++)
                {
                    var stack=target.ItemAt(i);
                    if(stack.uuid!=id && stack.extraIds?.Contains(id)!=true)continue;
                    scroll.Reveal(target[i]);
                    break;
                }
            Changed(target == inventory.pack ? "Moved to backpack" : "Moved to stash");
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
            area.position = Vector2Int.RoundToInt((pointer-Origin(target))/Cell(target)-grab)+Vector2Int.up*First(target);
            int over=IndexAt(target);
            if (over>=0 && target.CanMergeAt(source.ItemAt(selected),target[over].position))
                area.position=target[over].position;
            return area;
        }

        bool CanRotate => SelectedControls?.CanRotate==true;
        bool CanUsePrimary => SelectedControls!=null && SelectedControls.Primary!=InventoryPrimary.None &&
            (SelectedControls.Primary!=InventoryPrimary.DepositCash || source.HasBagFor(source.ItemAt(selected)) ||
             !Other.IsPocket && Other.HasBagFor(source.ItemAt(selected)));

        void UseItem(bool combine=false)
        {
            if (selected<0) return;
            if (Inspectable && !combine) { Inspect(source,selected); return; }
            string result;
            bool moved=combine ? actions.Combine(source,selected,out result) : actions.Primary(source,selected,out result,Other);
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
            if ((ShowWithdrawAll || !ShowMedicine && ShowCombine) && CombineButton.Contains(pointer)) return CombineButton;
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
            else if (button == CombineButton && ShowWithdrawAll) WithdrawAll();
            else if (button == CombineButton) UseItem(true);
            else if (button == CashButton || button == PrimaryButton) UseItem();
            else if (button == CloseButton) Close();
            else if (button == MoveButton) Quick();
            else if (button == RotateButton) Rotate();
            else if (button == AllButton)
            {
                int moved = actions.StashAll(inventory.pack,inventory.stash);
                if(source==inventory.pack)selected=-1;
                Changed(moved+" stashed");
            }
        }

        public void Tick(Keyboard key, Mouse mouse, Vector2 menuPointer)
        {
            pointer = menuPointer;
            var command=InventoryInput.Read(key,confirming);
            if(!confirming && !Searching && command!=InventoryCommand.Close && command!=InventoryCommand.Cancel)
            {
                var grid=inventory.stash;
                bool sliding=scroll.Tick(View(grid),grid.Height,mouse,pointer,dragging);
                if(!held && source==grid && selected>=0 &&
                    !View(grid).Overlaps(VisibleSlot(grid,grid[selected])))
                {
                    selected=-1;
                    withdrawal.Cancel();
                    medicine?.Cancel();
                }
                if(sliding)return;
            }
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
                if (key.wKey.wasPressedThisFrame && ShowWithdrawAll) { WithdrawAll(); return; }
                if(command==InventoryCommand.None && sortTap.Read(grid??source,key))
                {
                    medicine?.Cancel();
                    withdrawal.Cancel();
                    if(grid!=null && grid!=source){source=grid;selected=-1;}
                    actions.Sort(source);
                    if(grid!=null)
                    {
                        if(source.Height>VisibleRows)scroll.Reset();
                        selected=IndexAt(source);
                    }
                    else RevealSelection();
                    return;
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
                    var r = VisibleSlot(target,target[i]);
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
            if (quickPending && Vector2.Distance(pointer,press)>5) quickPending=false;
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

        void Button(Rect r, string key, string text, bool enabled, bool primary = false,bool danger=false)
        {
            controls.Button(r,key,text,primary && enabled ? Yellow : Slate,!held && r.Contains(pointer),
                light:primary && enabled,center:true,enabled:enabled,danger:danger);
        }

        void Grid(Backpack bag, string title, string caption)
        {
            var origin = Origin(bag);
            float x = origin.x;
            float c = Cell(bag), width = bag.IsPocket ? 610 : c*bag.Width;
            bool pack = bag == inventory.pack;
            if (bag.IsProtected)
            {
                Text(new Rect(x,-330,135,68),"POCKETS",34,Paper,headline);
                if (ShowPocketRetention) Text(new Rect(x,-126,130,82),"Kept after\ndeath or arrest",17,Mint,body);
            }
            else
            {
                Card(pack ? -631 : -71,-370,pack ? 478 : bag.IsPocket ? width+62 : 702,704);
                Text(new Rect(x,-361,270,28),caption,16,Yellow,heavy);
                Text(new Rect(x,-338,width-100,72),title,pack?39:54,Paper,headline);
                Text(new Rect(x+width-170,-322,166,40),bag.Used+" / "+(bag.DisplaySlots>0 ? bag.DisplaySlots : bag.Width*bag.Height)+" cells",pack?17:20,Muted,body,TextAnchor.MiddleRight);
            }
            Rect view=View(bag);
            bool clipped=bag.Height>VisibleRows;
            if(clipped)scroll.Draw(view,bag.Height);
            for (int row = 0; row < Mathf.Min(bag.Height,VisibleRows); row++)
                for (int col = 0; col < bag.Width; col++)
                {
                    if(bag.DisplaySlots>0 && row*bag.Width+col>=bag.DisplaySlots)continue;
                    var r = new Rect(x+col*c,origin.y+row*c,c,c);
                    controls.Cell(r.x+3,r.y+3,c-6);
                }
            for (int i = 0; i < bag.Count; i++)
            {
                var r = VisibleSlot(bag,bag[i]);
                if(clipped && !view.Overlaps(r))continue;
                // Only edge tiles need clipping. Keep complete icons and rotated
                // cash in the same GUI coordinate space as the backpack.
                bool edge=clipped && (r.yMin<view.yMin || r.yMax>view.yMax);
                bool hover=!Pad.Active && !dragging && r.Contains(pointer);
                if(edge){GUI.BeginGroup(view);r.position-=view.position;}
                bool active = source == bag && selected == i;
                if (!active || !dragging) controls.InventoryTile(r,bag.ItemAt(i),active,hover:hover,clipGroup:edge?view:default);
                if (active) withdrawal.Draw(bag.ItemAt(i),r);
                if(edge)GUI.EndGroup();
            }
        }

        public void Draw(Vector2 menuPointer)
        {
            pointer = menuPointer;
            if (Event.current.type != EventType.Repaint) return;
            Grid(inventory.pack,"BACKPACK","O N   Y O U");
            Grid(ProtectedGrid,"POCKETS",null);
            Grid(inventory.stash,Searching?containerTitle:"STASH",owner ?? "G A R A G E    /    R O B M E");
            if (Searching && source.IsPocket && selected>=0)
                Text(new Rect(-40,Origin(source).y+source.Height*Cell(source)+6,396,48),DiscardName(source,selected),30,Paper,headline);
            if (!Searching) GUI.DrawTexture(new Rect(526,-356,70,12),stripes,ScaleMode.ScaleToFit);
            bool hasItem = selected >= 0;
            bool illegalTake=Searching && source.IsPocket && container.IllegalTake;
            var binding=SelectedControls;
            bool illegalPrimary=illegalTake && binding!=null && InventoryActions.TransfersContents(binding.Primary);
            string action = source.IsProtected?"To backpack":inventory.stash.Delivery!=null?"Deliver":Searching ? "Take item" : source == inventory.pack ? "Stash item" : "Take item";
            if(Pad.Active)
            {
                PadItemPanel(controls,new Rect(-600,141,416,187),binding as ItemInstance,medicine,source.IsPocket,CanTransfer,!Searching,held,illegalTake:illegalTake);
            }
            else
            {
            if (Inspectable) Button(CashButton,"E","Open bag",true);
            else if (DualAction)
            {
                controls.HoldButton(SplitButton,source.ItemAt(selected),SplitButton.Contains(pointer));
                Button(PrimaryButton,"E",binding.PrimaryLabel,true,danger:illegalPrimary);
            }
            else if (hasItem && source.ItemAt(selected).CanSeparate)
                controls.HoldButton(CashButton,source.ItemAt(selected),CashButton.Contains(pointer));
            else if (CanUsePrimary) Button(CashButton,"E",binding.PrimaryLabel,true,danger:illegalPrimary);
            else if (hasItem && source.ItemAt(selected).IsCutters) Text(CashButton,"Reserve cutters",20,Paper,heavy,TextAnchor.MiddleCenter);
            else if (hasItem && source.ItemAt(selected).IsMagazine) Text(CashButton,"Empty magazine",19,Muted,heavy,TextAnchor.MiddleCenter);
            else if (hasItem && source.ItemAt(selected).IsWeapon) Text(CashButton,source.ItemAt(selected).WeaponInfo.FullLabel,19,Paper,heavy,TextAnchor.MiddleCenter);
            else if (hasItem && source.ItemAt(selected).IsAccess) Text(CashButton,source.ItemAt(selected).AccessName,22,Paper,heavy,TextAnchor.MiddleCenter);
            else if (hasItem) Text(CashButton,source.IsBag(selected) ? "Empty bag" : "No matching bag in this grid",18,Muted,heavy,TextAnchor.MiddleCenter);
            if (TradeHint is string use)
                Text(CombineButton,use,16,Mint,heavy,TextAnchor.MiddleCenter);
            else if (ShowWithdrawAll) Button(CombineButton,"W","Withdraw all",true);
            else if (ShowMedicine) medicine.Draw(controls,CombineButton,source.ItemAt(selected),CombineButton.Contains(pointer));
            else if (ShowCombine) Button(CombineButton,"SHIFT + E","Combine stacks",true);
            Button(DropButton,"G","Drop",hasItem,danger:illegalTake);
            controls.Button(DiscardButton,"Q","Discard",Slate,!held && DiscardButton.Contains(pointer),
                danger:true,center:true,enabled:hasItem);
            if (Searching)
            {
                controls.Button(MoveButton,null,action,Slate,CanTransfer && MoveButton.Contains(pointer),danger:illegalTake,center:true);
                if (!CanTransfer) controls.Disabled(MoveButton.x,MoveButton.y,MoveButton.width,MoveButton.height);
            }
            else Button(MoveButton,null,action,hasItem);
            if (!Searching) Button(AllButton,null,"Stash all",inventory.pack.Count > 0,true);
            }
            Panel(-631,338,1262,60,Dark,8);
            Text(new Rect(-606,344,325,50),Pad.Active && selected>=0 && selected<source.Count && padMessageUntil<Time.unscaledTime?DiscardName(source,selected):message,18,Mint,heavy);
            if(Pad.Active)
            {
                controls.Hint(-255,369,"LB/RB","Panels",false,17);
                controls.Hint(-54,369,"F1","Help",false,17);
                controls.Hint(151,369,"ESC",held?"Cancel":"Back",false,17);
                if(!confirming && !held)
                    ControllerGrid.Outline(hasItem && selected<source.Count ? VisibleSlot(source,source[selected]) :
                        new Rect(pointer-Vector2.one*Cell(source)/2,Vector2.one*Cell(source)));
            }
            else
            {
            controls.Hint(-271,369,"LMB","Select / drag",false,17);
            var from=held ? source : UnderPointer() ?? source;
            controls.Hint(-103,369,"SHIFT + LMB","Transfer",Searching && container.IllegalTake && from==inventory.stash,17);
            if (CanRotate) Button(RotateButton,"R","Rotate",true);
            Button(CloseButton,"TAB / ESC","Close",true);
            }
            if (!Pad.Active && !held && !confirming)
            {
                var grid=UnderPointer();
                int hover=IndexAt(grid);
                if(hover>=0)
                {
                    var slot=VisibleSlot(grid,grid[hover]);
                    slot.yMin=Mathf.Max(slot.yMin,View(grid).yMin);
                    controls.ItemName(slot,grid.ItemAt(hover));
                }
            }
            if(!held && !confirming && (!Pad.Active || !Pad.InActions) && !(Pad.Active?source:UnderPointer()??source).IsPocket)
                controls.Hint(Pad.Active?355:151,369,Pad.Active?"NORTH":"F","Sort",false,17);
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
                controls.Button(ConfirmButton,Pad.Active?"OK":"Q","Discard",Coral,ConfirmButton.Contains(pointer),light:true,center:true);
            }
        }

        void DrawDrag()
        {
            var target = UnderPointer();
            var grid = target ?? source;
            var area = Placement(grid);
            var rect = VisibleSlot(grid,area);
            if (target == null) rect.position = pointer-grab*Cell(grid);
            int over = IndexAt(target);
            bool deposit = target!=null && source.IsLoot(selected) && target.IsBag(over);
            bool valid = deposit ? source.CanDeposit(selected,target,over) :
                target != null && (source==target || target.Accepts(source.ItemAt(selected))) && (target.Fits(area,target == source ? selected : -1) || target.CanMergeAt(source.ItemAt(selected),area.position));
            controls.InventoryTile(InteractionUI.VisibleDrag(rect),source.ItemAt(selected),true,valid);
        }
    }
}
