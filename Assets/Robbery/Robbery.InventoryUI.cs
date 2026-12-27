using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Whole-pixel steps keep each gutter the same width at fractional UI scales.
        // Hit testing and drawing both use this pitch, including after a resize.
        internal static float GridPitch(float size)
        {
            float scale=UiScale;
            return scale*size>=1 ? Mathf.Floor(size*scale)/scale : size;
        }
        static float Cell=>GridPitch(350f/Backpack.Rows);
        static readonly Rect SeparateArea=new(118,73,318,53);
        static Vector2 GridOrigin=>new(-460,-188);
        static Vector2 PocketOrigin=>new(-87,-188);
        bool pocketFocus;
        Backpack SelectedGrid=>pocketFocus?pockets:bag;
        Backpack OppositeGrid=>pocketFocus?bag:pockets;
        static Vector2 GridStart(Backpack grid)=>grid.IsProtected?PocketOrigin:GridOrigin;
        internal static Rect PackSlot(Backpack grid,RectInt area)=>new(GridStart(grid)+(Vector2)area.position*Cell,(Vector2)area.size*Cell);
        Backpack GridUnder(Vector2 point)
        {
            if (PackSlot(pockets,new RectInt(0,0,2,2)).Contains(point))return pockets;
            return ScreenSlot(new RectInt(0,0,bag.Width,bag.Height)).Contains(point)?bag:null;
        }

        void FocusInventory(Backpack grid)
        {
            if (grid==null || SelectedGrid==grid)return;
            pocketFocus=grid==pockets;
            selectedItem=0;
            medicine.Cancel();
            withdrawal.Cancel();
            sortTap.Cancel();
        }

        void QuickPocket(int index)
        {
            if(index<0 || index>=SelectedGrid.Count)return;
            if(!OppositeGrid.Accepts(SelectedGrid.ItemAt(index)))InventoryNotice("Can’t keep that in pockets");
            else if(!inventoryActions.Quick(SelectedGrid,index,OppositeGrid))InventoryNotice("No space in inventory");
        }
        int dragging=-1, pendingDiscard=-1, selectedItem;
        bool rotated;
        int weaponDrag; // Weapon keys start at 1. Zero means no weapon drag.
        static Rect WeaponRect(int key) => new(-629,-207+(key-1)*264,240,247);

        int WeaponAtPointer()
        {
            var items=weapons.Loadout.Items;
            for (int i=0;i<items.Count;i++)
                if (items[i].Type!=WeaponType.Fists && WeaponRect(items[i].Key).Contains(menuPointer)) return items[i].Key;
            return 0;
        }

        const int MagazineDrag=-1;
        int PistolKey => weapons.Loadout.Find(WeaponType.Pistol)?.Key ?? 0;
        static Rect MagazineRect(int key)
        {
            var slot=WeaponRect(key);
            return new Rect(slot.xMax-76,slot.yMax-74,72,72);
        }
        bool OverPistol => PistolKey!=0 && WeaponAtPointer()==PistolKey;
        bool Inserting => dragging>=0 && dragging<SelectedGrid.Count && SelectedGrid.ItemAt(dragging).IsMagazine && OverPistol;


        bool ChangeMagazine(int index,Vector2Int? destination=null,Backpack grid=null)
        {
            if (PistolKey==0 || !(index>=0 ? ammo.Insert(index,grid??SelectedGrid) : ammo.Eject(destination,grid)))
            {
                InventoryNotice("No room for magazine");
                return false;
            }
            PlayItem(Cue.ItemPickup);
            return true;
        }

        void FinishWeaponSwap(int destination)
        {
            int source=weaponDrag;
            weaponDrag=0;
            if (district ? weapons.Loadout.SwapBindings(source,destination) :
                weapons.Loadout.Swap(career,source,destination)) PlayItem(Cue.ItemPickup);
        }

        bool HandleWeaponDrag(Mouse mouse,InventoryCommand command)
        {
            int over=WeaponAtPointer();
            if (weaponDrag==0)
            {
                if (over==0) return false;
                withdrawal.Cancel();
                if (command is InventoryCommand.Close or InventoryCommand.Cancel) return false;
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    pressedButton=null;
                    weaponDrag=OverPistol && ammo.Equipped!=null && MagazineRect(over).Contains(menuPointer) ? MagazineDrag : over;
                }
                else return true; // Never act on a previously selected grid item over a weapon.
            }
            if (command is InventoryCommand.Close or InventoryCommand.Cancel)
            {
                weaponDrag=0;
                return command==InventoryCommand.Cancel;
            }
            if (!mouse.leftButton.isPressed)
            {
                if (weaponDrag==MagazineDrag)
                {
                    if (mouse.leftButton.wasReleasedThisFrame && GridUnder(BagPointer) is Backpack destination)
                        ChangeMagazine(-1,Vector2Int.FloorToInt((BagPointer-GridStart(destination))/Cell),destination);
                }
                else if (mouse.leftButton.wasReleasedThisFrame)
                {
                    FinishWeaponSwap(over);
                    return true;
                }
                weaponDrag=0;
            }
            return true;
        }
        Vector2 grab;

        internal static Rect ScreenSlot(RectInt area) => new(GridOrigin+(Vector2)area.position*Cell,(Vector2)area.size*Cell);

        int HoveredStack() => hasFocus ? StackAt(BagPointer) : -1;

        AudioSource duffleFullSound;

        void PlayDuffleFull()
        {
            var spec=garage && stash!=null && stash.Open && career.inventory.stash.LastFilled!=null ?
                career.inventory.stash.LastFilled : bag.LastFilled;
            string capacity=spec?.jewelry==true ? spec.capacity.ToString() : Money(spec?.capacity ?? Backpack.DuffleCapacity);
            ShowToast(spec?.Art ?? duffleIcon, spec?.jewelry==true ? "JEWELRY BAG FULL" : "DUFFLE BAG FULL", capacity + " / " + capacity);
            if (!duffleFullSound) duffleFullSound=SpatialSound.Attach(gameObject, Cue.DuffleFull);
            duffleFullSound.Play();
        }

        void TransferItem(int index,bool combine=false)
        {
            string message;
            bool moved=combine ? inventoryActions.Combine(SelectedGrid,index,out message) :
                inventoryActions.Primary(SelectedGrid,index,out message,OppositeGrid);
            if (!moved && message!=null) InventoryNotice(message);
        }

        int ActiveItem()
        {
            int hover=GridUnder(BagPointer)==SelectedGrid?HoveredStack():-1;
            return hover>=0 ? hover : selectedItem<SelectedGrid.Count ? selectedItem : -1;
        }

        int StackAt(Vector2 point)
        {
            var grid=GridUnder(point);
            if(grid!=null)
                for(int i=0;i<grid.Count;i++)
                    if(PackSlot(grid,grid[i]).Contains(point))return i;
            return -1;
        }

        void DrawCarryGrid(Backpack grid,int selected)
        {
            var origin=GridStart(grid);
            for(int i=0;i<grid.Width*grid.Height;i++)
                controls.Cell(origin.x+i%grid.Width*Cell+3,origin.y+i/grid.Width*Cell+3,Cell-6);
            for(int i=0;i<grid.Count;i++)
            {
                if(SelectedGrid==grid && dragging==i)continue;
                bool active=SelectedGrid==grid && selected==i;
                var rect=PackSlot(grid,grid[i]);
                controls.InventoryTile(rect,grid.ItemAt(i),active);
                if(active)withdrawal.Draw(grid.ItemAt(i),rect);
            }
        }

        internal const float BackpackOffset = 155;
        Vector2 BagPointer => menuPointer - Vector2.right * BackpackOffset;
        Texture2D heldFill, spareFill;

        void DrawInventory()
        {
            if (Event.current.type==EventType.Repaint)
            {
                Card(-652,-333,286,666);
                Text(-626,-301,150,24,"E Q U I P P E D",14,Muted,Left,heavy);
                GUI.DrawTexture(new Rect(-467,-294,74,9),stripes,ScaleMode.StretchToFill,true,0,Tint(Yellow),0,0);
                Text(-626,-278,240,51,"WEAPONS",43,Paper,Left,headline);
                int over=dragging<0 && pendingDiscard<0 ? WeaponAtPointer() : 0;
                var items=weapons.Loadout.Items;
                for (int i=0;i<items.Count;i++)
                {
                    var item=items[i];
                    if (item.Type==WeaponType.Fists) continue;
                    DrawWeaponSlot(item,over);
                }
            }

            // Keep the grid, details, and confirmation overlay in backpack-local coordinates.
            var previous=GUI.matrix;
            GUI.matrix=previous*Matrix4x4.Translate(Vector3.right*BackpackOffset);
            DrawBag();
            if (pendingDiscard < 0) DrawToast(-ToastWidth/2, -274);
            GUI.matrix=previous;
            if (weaponDrag==MagazineDrag && ammo.Equipped!=null)
            {
                var rect=new Rect(menuPointer-Vector2.one*(Cell/2),Vector2.one*Cell);
                controls.InventoryTile(InteractionUI.VisibleDrag(rect),ammo.Equipped,true);
            }
            else if (!Pad.Active && weaponDrag>0 && Event.current.type==EventType.Repaint)
            {
                var item=weapons.Loadout.Items[0].Key==weaponDrag ? weapons.Loadout.Items[0] : weapons.Loadout.Items[1];
                int over=WeaponAtPointer();
                var ghost=InteractionUI.VisibleDrag(new Rect(menuPointer.x-77,menuPointer.y-47,154,94));
                Panel(ghost.x,ghost.y,154,94,over==0 ? Coral : Yellow,8);
                Panel(ghost.x+2,ghost.y+2,150,90,Chip,7);
                GUI.DrawTexture(new Rect(ghost.x+10,ghost.y+7,134,80),item.Icon,ScaleMode.ScaleToFit);
            }
        }

        static Texture2D SlotFill(bool held)
        {
            var center=held ? new Color32(96,101,78,255) : new Color32(57,76,78,255);
            var edge=held ? new Color32(46,57,48,255) : new Color32(26,42,45,255);
            return SlotGradient(center,edge,new Vector2(34,38));
        }

        static Texture2D SlotGradient(Color center,Color edge,Vector2 origin)
        {
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false)
                { wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave };
            for (int y=0;y<64;y++)
                for (int x=0;x<64;x++)
                {
                    var distance=(new Vector2(x,y)-origin).magnitude/41f;
                    texture.SetPixel(x,y,Tint(Color.Lerp(center,edge,distance)));
                }
            texture.Apply(false,true);
            return texture;
        }

        void DrawWeaponSlot(WeaponLoadout.Item item,int over)
        {
            var slot=WeaponRect(item.Key);
            float x=slot.x,y=slot.y;
            bool hover=over==item.Key;
            bool source=weaponDrag==item.Key;
            bool swap=hover && weaponDrag>0 && !source;
            bool held=weapons.SelectedSlot==item.Type;
            if (!heldFill) heldFill=SlotFill(true);
            if (!spareFill) spareFill=SlotFill(false);
            Panel(x,y,240,247,swap ? Mint : held || hover || source ? Yellow : new Color32(57,76,77,255),8);
            GUI.DrawTexture(new Rect(x+2,y+2,236,243),held ? heldFill : spareFill,
                ScaleMode.StretchToFill,true,0,Color.white,0,6);
            if (hover || source) Panel(x+2,y+2,236,243,swap ? new Color(.25f,1,.72f,.18f) : new Color(1,.82f,.14f,.16f),6);
            if (swap) Text(x+17,y+18,165,25,"SWAP",17,Mint,Left,heavy);
            else if (Pad.Active && source) Text(x+17,y+18,165,25,"SELECTED",17,Yellow,Left,heavy);
            else if (held)
            {
                Panel(x+17,y+27,8,8,Yellow,4);
                Text(x+33,y+18,180,25,"I N  H A N D",14,Yellow,Left,heavy);
            }
            else if (hover || source) Text(x+17,y+18,165,25,Pad.Active?"SELECT TO SWAP":"DRAG TO SWAP",15,Yellow,Left,heavy);
            if (Pad.Active && hover && !swap) ControllerGrid.Outline(slot);
            controls.Key(x+192,y+32,item.Binding);
            var icon=item.Icon;
            var rect=item.Type==WeaponType.Pistol ? new Rect(x+22,y+42,199,143) : new Rect(x+12,y+41,216,145);
            for (int i=-1;i<=1;i++)
            {
                var shadow=rect;
                shadow.y+=9+i*3;
                GUI.DrawTexture(shadow,icon,ScaleMode.ScaleToFit,true,0,new Color(0,0,0,.14f),0,0);
            }
            GUI.DrawTexture(rect,icon,ScaleMode.ScaleToFit,true,0,Tint(new Color(.90f,.90f,.90f)),0,0);
            Panel(x+2,y+194,236,51,new Color32(7,21,22,133),5);
            Text(x+16,y+194,211,51,item.FullLabel,26,
                held ? Yellow : Paper,Left,headline);
            if (item.Type==WeaponType.Pistol)
            {
                var mag=MagazineRect(item.Key);
                bool highlight=Inserting || (hover && (Pad.Active || mag.Contains(menuPointer)));
                if (ammo.Equipped!=null && weaponDrag!=MagazineDrag)
                    controls.InventoryTile(mag,ammo.Equipped,highlight);
                else
                {
                    InteractionUI.Tile(mag,highlight?Yellow:Muted,Chip);
                    Text(mag.x,mag.y,mag.width,mag.height,"MAG",17,Muted,TextAnchor.MiddleCenter,heavy);
                }
            }
        }

        void DrawBag()
        {
            Card(-497,-333,994,666);
            Panel(-459,-288,6,17,Yellow);
            Panel(-449,-288,6,17,Yellow);
            Text(-432,-296,320,32,garage ? "G A R A G E" : "J O B   P A U S E D",15,Yellow,Left,heavy);
            Text(-460,-267,480,74,"BACKPACK",64,Paper,Left,headline);
            Text(176,-285,284,28,"C A R R I E D   V A L U E",15,Muted,Right,heavy);
            Text(124,-261,336,66,Money(CarriedValue),52,Mint,Right,headline);
            Text(-87,-263,177,70,"POCKETS",44,Paper,Left,headline);
            if (stash==null || stash.ShowPocketRetention) Text(-84,-36,164,52,"Kept after death\nor arrest",18,Mint,Left);
            var grid=SelectedGrid;
            int hover=dragging<0 && weaponDrag==0 && GridUnder(BagPointer)==grid ? HoveredStack() : -1;
            if (hover>=0 && pendingDiscard<0) selectedItem=hover;
            selectedItem=Mathf.Clamp(selectedItem,0,Mathf.Max(0,grid.Count-1));
            int selected=pendingDiscard>=0 ? pendingDiscard : Pad.Active && dragging<0 ? padGrid.At : selectedItem;
            DrawCarryGrid(bag,selected);
            DrawCarryGrid(pockets,selected);
            Panel(-460,250,920,1,Slate);
            if (Time.unscaledTime<noticeUntil) Text(-460,264,330,40,inventoryNotice,18,Yellow,Left);
            bool weapon=weaponDrag!=0 || (pendingDiscard<0 && dragging<0 && WeaponAtPointer()!=0);
            if(Pad.Active)
            {
                if (weaponDrag==0)
                {
                    Hint(-143,284,"LB/RB","Panels",false,17);
                    Hint(42,284,"F1","Help",false,17);
                }
                if(!weapon && dragging<0)ControllerGrid.Outline(PackSlot(grid,padGrid.Selection));
            }
            else
            {
            Hint(-143,284,"LMB",weaponDrag==MagazineDrag || (OverPistol && MagazineRect(PistolKey).Contains(menuPointer)) ? "Drag magazine" : weapon ? "Drag to swap" : "Select / drag",false,18);
            if (!weapon && selected>=0 && selected<grid.Count && grid.ItemAt(selected).CanRotate) Hint(55,284,"R","Rotate",false,18);
            }
            if(!weapon && dragging<0 && pendingDiscard<0 && !Pad.InActions && Time.unscaledTime>=noticeUntil)
                Hint(-425,284,Pad.Active?"NORTH":"F","Sort",false,17);
            Hint(229,284,"TAB / ESC",Pad.Active?(weaponDrag>0?"Cancel":"Back"):"Close",false,18);

            bool modal=pendingDiscard>=0;
            bool previous=GUI.enabled;
            GUI.enabled=!modal && dragging<0 && (Pad.Active || weaponDrag==0);
            if(Pad.Active)
            {
                int i=dragging>=0?dragging:weapon?-1:padGrid.At;
                Panel(94,-159,366,384,Chip,7);
                if(i>=0 && i<grid.Count)
                {
                    var item=grid.ItemAt(i);
                    Text(114,-139,328,68,item.IsBag?item.Bag.title.ToUpperInvariant():DiscardName(grid,i),26,Paper,Left,headline);
                    string detail=item.IsJewelBag?item.Occupied+" / "+item.Capacity+" pieces":
                        item.IsBag?Money(item.Worth)+" / "+Money(item.Capacity):
                        item.IsMedicine?(item.IsShot?"Faster sprint at a health cost":"Restores half your health"):
                        item.IsMagazine?item.AmmoLabel:Barter.Use(item.definitionId)??"";
                    Text(114,-76,328,44,detail,17,Mint,Left);
                    PadItemPanel(controls,new Rect(102,-18,350,232),item,medicine,false,!item.IsMagazine && OppositeGrid.Accepts(item),false,dragging>=0,PistolKey!=0);
                }
                else if(weapon && padGrid.Weapon>0)
                {
                    int slot=padGrid.Weapon;
                    var focused=weapons.Loadout.Items[slot-1];
                    Text(114,-139,328,68,focused.FullLabel,26,Paper,Left,headline);
                    bool selectedSlot=weaponDrag==slot;
                    string action=weaponDrag==0?"Select weapon":selectedSlot?"Deselect weapon":"Swap slots";
                    if (selectedSlot) Text(114,-76,328,44,"Move to the other weapon",17,Mint,Left);
                    controls.Button(new Rect(110,-14,334,37),"OK",action,Slate,false);
                    if (weaponDrag==0 && OverPistol && ammo.Equipped!=null)
                        controls.Button(new Rect(110,26,334,37),"WEST","Remove magazine",Slate,false);
                }
                else Text(118,-116,318,58,grid.Count==0?"BAG EMPTY":"EMPTY CELL",32,Paper,Left,headline);
            }
            else DrawItemDetails(selected);
            GUI.enabled=previous;
            if (modal) { DrawDiscard(); return; }
            if (!Pad.Active && hover>=0 && weaponDrag==0 && hover<grid.Count) controls.ItemName(PackSlot(grid,grid[hover]),grid.ItemAt(hover));
            if (dragging>=0 && !Inserting)
            {
                var dest=GridUnder(BagPointer);
                var area=DraggedArea(BagPointer,dest??grid);
                var item=grid.ItemAt(dragging);
                int over=StackAt(BagPointer);
                bool valid=dest!=null && dest.Accepts(item) && (dest.Fits(area,dest==grid?dragging:-1) ||
                    dest.CanMergeAt(item,area.position) || dest.IsBag(over) && grid.CanDeposit(dragging,dest,over));
                controls.InventoryTile(InteractionUI.VisibleDrag(PackSlot(dest??grid,area),BackpackOffset),item,true,valid);
            }
        }

        RectInt DraggedArea(Vector2 point,Backpack destination)
        {
            var area=SelectedGrid[dragging];
            if (rotated) area.size=new Vector2Int(area.height,area.width);
            area.position=Vector2Int.RoundToInt((point-grab-GridStart(destination))/Cell);
            int over=StackAt(point);
            if (over>=0 && over<destination.Count && destination.CanMergeAt(SelectedGrid.ItemAt(dragging),destination[over].position))
                area.position=destination[over].position;
            return area;
        }

        bool HandleDrag(Mouse mouse,InventoryCommand command)
        {
            if (UiScale<=0) return false;
            var point=BagPointer;
            var destination=GridUnder(point);
            int target=StackAt(point);
            if (dragging<0 && mouse.leftButton.wasPressedThisFrame && target>=0)
            {
                FocusInventory(destination);
                selectedItem=dragging=target;
                rotated=false;
                grab=point-PackSlot(destination,destination[target]).position;
            }
            if (dragging<0) return false;
            var source=SelectedGrid;
            if (command is InventoryCommand.Close or InventoryCommand.Cancel)
            {
                dragging=-1;
                return command==InventoryCommand.Cancel;
            }
            if (command==InventoryCommand.Rotate && source.ItemAt(dragging).CanRotate)
            {
                rotated=!rotated;
                grab=new Vector2(grab.y,grab.x);
            }
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (Inserting) ChangeMagazine(dragging);
                else if(destination!=null)
                {
                    if (!destination.Accepts(source.ItemAt(dragging))) InventoryNotice("Can’t keep that in pockets");
                    else if (source.IsLoot(dragging) && destination.IsBag(target))
                    {
                        if (!inventoryActions.DepositAt(source,dragging,destination,target)) InventoryNotice("Wrong bag or not enough room");
                        else if(source==destination)selectedItem=target-(dragging<target?1:0);
                    }
                    else if (!inventoryActions.Place(source,dragging,destination,DraggedArea(point,destination).position,rotated))
                        InventoryNotice("That space is blocked");
                }
                dragging=-1;
            }
            return true;
        }

        void RotateStack(int index)
        {
            if (index<0 || index>=SelectedGrid.Count || !SelectedGrid.ItemAt(index).CanRotate) return;
            if (!inventoryActions.Place(SelectedGrid,index,SelectedGrid,SelectedGrid[index].position,true)) InventoryNotice("No room to rotate");
        }

        void DrawItemDetails(int index)
        {
            Panel(94,-159,366,384,new Color32(14,27,28,255),7);
            if (SelectedGrid.Count==0)
            {
                Text(118,-116,318,52,pocketFocus?"POCKETS EMPTY":"BAG EMPTY",36,Paper,Left,headline);
                Text(118,-58,318,65,pocketFocus?"Move items here to keep them safe.":garage ? "Press E at the chest to take items." : "Press E near cash to collect it.",19,Muted,Left);
                return;
            }
            bool duffle=SelectedGrid.IsBag(index);
            int value=SelectedGrid.ItemAt(index).Worth;
            var slot=SelectedGrid[index];
            Text(118,-141,210,35,"S E L E C T E D",15,Yellow,Left,heavy);
            Text(318,-141,118,35,slot.width+" × "+slot.height,18,Muted,Right);
            var item=SelectedGrid.ItemAt(index);
            if (item.IsMedicine)
            {
                Text(118,-108,318,42,item.ToolName.ToUpperInvariant(),32,Paper,Left,headline);
                Text(118,-68,318,40,item.IsShot ? "Faster sprint at a health cost" : "Restores half your health",19,Mint,Left,heavy);
                medicine.Draw(controls,MedicineArea,item,MedicineArea.Contains(BagPointer));
                if (ActionButton(new Rect(118,26,318,42),"E",item.PrimaryLabel,Slate)) { TransferItem(index); return; }
                if (item.CanSeparate) controls.HoldButton(SeparateArea,item,SeparateArea.Contains(BagPointer));
                ItemActions(index);
                return;
            }
            if (item.IsWeapon)
            {
                Text(118,-109,318,56,item.WeaponInfo.FullLabel,32,Paper,Left,headline);
                Text(118,-60,318,44,"Spare weapon",21,Mint,Left,heavy);
                ItemActions(index);
                return;
            }
            if (item.Goods!=null && !item.IsStackable)
            {
                Text(118,-109,318,56,item.ToolName.ToUpperInvariant(),30,Paper,Left,headline);
                ItemActions(index);
                return;
            }
            if (item.IsCutters)
            {
                Text(118,-109,318,56,"RESERVE CUTTERS",32,Paper,Left,headline);
                Text(118,-60,318,44,"Bank security relay",21,Mint,Left,heavy);
                Text(118,-12,318,44,"Used on your first cut",19,Muted,Left);
                ItemActions(index);
                return;
            }
            if (item.IsAccess)
            {
                Text(118,-109,318,56,item.AccessName.ToUpperInvariant(),32,Paper,Left,headline);
#if UNITY_EDITOR || RR_ALPHA_LEVELS
                if(item.AlphaLabel!=null)
                    Text(118,-60,318,44,item.definitionId==ItemDefinition.StaffKey ? "Key" : "Keycard",21,Mint,Left,heavy);
                else
#endif
                Text(118,-60,318,44,item.MissionItem?"Escape with this item":item.definitionId==ItemDefinition.StaffKey ? "Unlocks staff doors" : "Opens keycard safes",21,Mint,Left,heavy);
                Text(118,-12,318,44,"This job only",19,Muted,Left);
                ItemActions(index);
                return;
            }
            if (item.IsStackable || item.IsMagazine)
            {
                string name=item.IsCash ? "CASH STACK" : item.IsJewelry ? item.UnitName.ToUpperInvariant() : item.IsMagazine ? "PISTOL MAGAZINE" : item.IsBullet ? "PISTOL BULLETS" : item.ToolName.ToUpperInvariant();
                bool extra=item.ShowCombineShortcut;
                Text(118,extra ? -112 : -91,318,56,name,item.IsJewelry?30:36,Paper,Left,headline);
                Text(118,extra ? -65 : -34,318,40,item.IsCash ? Money(item.Cash)+" / "+Money(ItemInstance.CashLimit) : item.IsJewelry ? item.Quantity+" in stack   ·   "+Money(item.JewelryValue) : item.IsMagazine ? item.Rounds+" / 15 rounds" : item.Quantity+" / "+item.MaxQuantity+" in stack",21,Mint,Left,heavy);
                if (item.IsCash && item.CanRotate && ActionButton(new Rect(318,-107,118,39),"R","Rotate",Slate))
                    RotateStack(index);
                if (item.IsMagazine)
                {
                    Panel(118,34,318,10,Slate,2);
                    Panel(118,34,318f*item.Rounds/ItemInstance.MagazineSize,10,Mint,2);
                }
                else if (item.IsStackable)
                {
                    if (ActionButton(extra ? new Rect(118,-22,318,42) : new Rect(118,14,318,49),"E",item.PrimaryLabel,Slate))
                    { TransferItem(index); return; }
                    if (extra && ActionButton(new Rect(118,26,318,42),"SHIFT + E","Combine stacks",Slate))
                    { TransferItem(index,true); return; }
                }
                if (item.CanSeparate) controls.HoldButton(SeparateArea,item,SeparateArea.Contains(BagPointer));
                ItemActions(index);
                return;
            }
            Text(118,-109,318,56,duffle?item.Bag.title.ToUpperInvariant():item.IsJewelry?item.UnitName.ToUpperInvariant():"CASH STACK",32,Paper,Left,headline);
            Text(118,-60,200,44,item.IsJewelBag ? item.Occupied+" / "+item.Capacity+" pieces" : Money(value)+(duffle?" / "+Money(item.Capacity):""),21,Mint,Left,heavy);
            if (item.IsJewelry)
            {
                var definition=Jewelry.Get(item.definitionId);
                if (Barter.Use(item.definitionId) is string use) Text(118,-15,318,28,use,17,Mint,Left);
                Text(277,-60,159,44,definition.rarity,18,definition.Color,Right,heavy);
            }
            if (duffle)
            {
                Text(313,-60,123,44,item.IsJewelBag?"JEWELRY ONLY":"CASH ONLY",15,Muted,Right);
                Panel(118,-11,318,10,Slate,2);
                Panel(118,-11,318f*item.Occupied/item.Capacity,10,Mint,2);
                if (item.CanRotate && ActionButton(new Rect(118,14,318,49),"R","Rotate",Slate)) RotateStack(index);
                if (item.IsJewelBag)
                {
                    if (ActionButton(SeparateArea,"E","Open bag",Slate)) InspectJewelry(SelectedGrid,index);
                }
                else if (value==0) Text(118,100,318,40,"Empty",18,Muted,Left);
                else controls.HoldButton(SeparateArea,item,SeparateArea.Contains(BagPointer));
            }
            else
            {
                if (item.CanRotate && ActionButton(new Rect(118,14,318,49),"R","Rotate",Slate)) RotateStack(index);
                if ((SelectedGrid.HasBagFor(item) || OppositeGrid.HasBagFor(item)) && ActionButton(new Rect(118,73,318,53),"E",item.PrimaryLabel,Slate))
                {
                    TransferItem(index);
                    return;
                }
            }
            ItemActions(index);
        }

        void ItemActions(int index)
        {
            bool bulk=SelectedGrid.ItemAt(index).CanWithdrawAll;
            if (bulk && ActionButton(new Rect(118,131,318,39),"W","Withdraw all",Slate))
            {
                withdrawal.Cancel();
                inventoryActions.WithdrawAll(SelectedGrid,index,InventoryNotice);
                return;
            }
            int y=bulk?175:148, h=bulk?40:53;
            if (ActionButton(new Rect(118,y,151,h),"G","Drop",Slate)) DropItem(index);
            if (ActionButton(new Rect(285,y,151,h),"Q","Discard",Slate,false,true)) pendingDiscard=index;
        }

        void DrawDiscard()
        {
            Panel(-497,-333,994,666,new Color(.01f,.06f,.07f,.79f),9);
            Card(-273,-152,546,304);
            Text(-236,-122,472,32,"P E R M A N E N T   A C T I O N",15,Coral,Left,heavy);
            string item=DiscardName(SelectedGrid,pendingDiscard);
            Text(-236,-81,472,54,"DISCARD "+item+"?",item.Length>19 ? 30 : 38,Paper,Left,headline);
            Text(-236,-18,472,55,"You can’t recover this. Drop it instead to\npick it up later.",19,Muted,Left);
            if (ActionButton(new Rect(-236,59,200,60),"ESC","Cancel",Slate)) pendingDiscard=-1;
            if (ActionButton(new Rect(36,59,200,60),Pad.Active?"OK":"Q","Discard",Coral,true))
            {
                inventoryActions.Discard(SelectedGrid,pendingDiscard);
                pendingDiscard=-1;
            }
        }
    }
}
