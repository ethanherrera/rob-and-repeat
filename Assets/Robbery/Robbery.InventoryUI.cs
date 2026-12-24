using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        const int Cell=130;
        static readonly Rect SeparateArea=new(118,73,318,53);
        static readonly Vector2 GridOrigin=new(-460,-162);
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
                    weaponDrag=over;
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
                if (mouse.leftButton.wasReleasedThisFrame && (district ? weapons.Loadout.SwapBindings(weaponDrag,over) :
                    weapons.Loadout.Swap(career,weaponDrag,over)))
                    PlayItem(Cue.ItemPickup);
                weaponDrag=0;
            }
            return true;
        }
        Vector2 grab;

        static Rect ScreenSlot(RectInt area) => new(GridOrigin+new Vector2(area.x,area.y)*Cell,
            new Vector2(area.width,area.height)*Cell);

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
            bool moved=combine ? inventoryActions.Combine(bag,index,out message) :
                inventoryActions.Primary(bag,index,out message);
            if (!moved && message!=null) InventoryNotice(message);
        }

        int ActiveItem()
        {
            int hover=HoveredStack();
            return hover>=0 ? hover : selectedItem<bag.Count ? selectedItem : -1;
        }

        int StackAt(Vector2 point)
        {
            for (int i=0;i<bag.Count;i++)
                if (ScreenSlot(bag[i]).Contains(point)) return i;
            return -1;
        }

        void Stack(int index,Rect r,bool selected,bool valid=true)
        {
            float x=r.x+4,y=r.y+4,w=r.width-8,h=r.height-8;
            Color border=valid ? selected ? Yellow : new Color32(83,125,115,255) : Coral;
            Panel(x,y,w,h,border,8);
            Panel(x+2,y+2,w-4,h-4,!valid ? new Color32(102,48,43,255) :
                selected ? new Color32(66,76,55,255) : new Color32(44,75,69,255),6);
            bool duffle=bag.IsBag(index);
            if (bag.ItemAt(index).IsWeapon || bag.ItemAt(index).IsAccess) { controls.EquipmentIcon(r,bag.ItemAt(index)); return; }
            if (bag.ItemAt(index).IsAmmo) { controls.AmmoIcon(r,bag.ItemAt(index)); return; }
            if (bag.ItemAt(index) is { IsJewelry:true } jewel)
            {
                controls.Jewel(r,jewel.definitionId,jewel.Worth,selected,jewel.Quantity,valid);
                return;
            }
            if (bag.IsTool(index))
            {
                int count=bag.ItemAt(index).Quantity;
                Panel(x+7,y+7,w-14,h-14,new Color32(210,214,187,255),5);
                GUI.DrawTexture(new Rect(x+11,y+10,w-22,h-20),bag.ItemAt(index).Goods!=null ? bag.ItemAt(index).Goods.Icon : bag.ItemAt(index).IsCutters ? Barter.Art : bag.ItemAt(index).IsMedicine ? MedicineArt(bag.ItemAt(index).IsShot) : bag.ItemAt(index).IsLockpick ? (count==1?pickIcon:picksIcon) : count==1?tieIcon:bundleIcon,ScaleMode.ScaleToFit);
                Panel(x+w-59,y+h-38,50,29,Chip,4);
                Text(x+w-59,y+h-38,50,29,"×"+count,16,Paper,TextAnchor.MiddleCenter,heavy);
                return;
            }
            if (duffle) GUI.DrawTexture(new Rect(x+12,y+7,w-24,h-24),bag.ItemAt(index).Bag.Art,ScaleMode.ScaleToFit);
            else InteractionUI.CashIcon(r,billIcon);
            float priceWidth=duffle?84:68;
            Panel(x+w-priceWidth-9,y+h-39,priceWidth,30,Chip,4);
            Text(x+w-priceWidth-9,y+h-39,priceWidth,30,
                Money(bag.ItemAt(index).Worth),18,Mint,TextAnchor.MiddleCenter,heavy);
        }

        const float BackpackOffset = 155;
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
            if (weaponDrag!=0 && Event.current.type==EventType.Repaint)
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
            bool swap=hover && weaponDrag!=0 && !source;
            bool held=weapons.SelectedSlot==item.Type;
            if (!heldFill) heldFill=SlotFill(true);
            if (!spareFill) spareFill=SlotFill(false);
            Panel(x,y,240,247,swap ? Mint : held || hover || source ? Yellow : new Color32(57,76,77,255),8);
            GUI.DrawTexture(new Rect(x+2,y+2,236,243),held ? heldFill : spareFill,
                ScaleMode.StretchToFill,true,0,Color.white,0,6);
            if (hover || source) Panel(x+2,y+2,236,243,swap ? new Color(.25f,1,.72f,.18f) : new Color(1,.82f,.14f,.16f),6);
            if (swap) Text(x+17,y+18,165,25,"SWAP",17,Mint,Left,heavy);
            else if (held)
            {
                Panel(x+17,y+27,8,8,Yellow,4);
                Text(x+33,y+18,180,25,"I N  H A N D",14,Yellow,Left,heavy);
            }
            else if (hover || source) Text(x+17,y+18,165,25,"DRAG TO SWAP",15,Yellow,Left,heavy);
            controls.Key(x+192,y+32,item.Binding);
            if (item.Type==WeaponType.Pistol) Text(x+151,y+194,72,51,ammo.Equipped==null ? "NO MAG" : ammo.Loaded+" / 15",20,Paper,Right,headline);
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
        }

        void DrawBag()
        {
            Card(-497,-333,994,666);
            Panel(-459,-288,6,17,Yellow);
            Panel(-449,-288,6,17,Yellow);
            Text(-432,-296,320,32,garage ? "G A R A G E" : "J O B   P A U S E D",15,Yellow,Left,heavy);
            Text(-460,-267,480,74,"BACKPACK",64,Paper,Left,headline);
            Text(176,-285,284,28,"P A C K   V A L U E",15,Muted,Right,heavy);
            Text(124,-261,336,66,Money(bag.LootValue),52,Mint,Right,headline);
            for (int i=0;i<Backpack.Columns*Backpack.Rows;i++)
            {
                float x=GridOrigin.x+i%Backpack.Columns*Cell+3,y=GridOrigin.y+i/Backpack.Columns*Cell+3;
                controls.Cell(x,y,Cell-6);
            }
            int hover=dragging<0 && weaponDrag==0 ? HoveredStack() : -1;
            int target=dragging>=0 && bag.IsLoot(dragging) ? HoveredStack() : -1;
            bool overDuffle=bag.IsBag(target);
            bool hasRoom=bag.CanDeposit(dragging,target);
            if (hover>=0 && pendingDiscard<0) selectedItem=hover;
            selectedItem=Mathf.Clamp(selectedItem,0,Mathf.Max(0,bag.Count-1));
            int selected=pendingDiscard>=0 ? pendingDiscard : overDuffle ? target : selectedItem;
            for (int i=0;i<bag.Count;i++)
                if (dragging!=i) Stack(i,ScreenSlot(bag[i]),i==selected,!overDuffle || i!=target || hasRoom);

            if (selected>=0 && selected<bag.Count) withdrawal.Draw(bag.ItemAt(selected),ScreenSlot(bag[selected]));
            Panel(-460,250,920,1,Slate);
            if (Time.unscaledTime<noticeUntil) Text(-460,264,330,40,inventoryNotice,18,Yellow,Left);
            bool weapon=weaponDrag!=0 || (pendingDiscard<0 && dragging<0 && WeaponAtPointer()!=0);
            Hint(-143,284,"LMB",weapon ? "Drag to swap" : "Select / drag",false,18);
            if (!weapon && selected>=0 && selected<bag.Count && bag.ItemAt(selected).CanRotate) Hint(55,284,"R","Rotate",false,18);
            Hint(229,284,"TAB / ESC","Close",false,18);

            bool modal=pendingDiscard>=0;
            bool previous=GUI.enabled;
            GUI.enabled=!modal && dragging<0 && weaponDrag==0;
            DrawItemDetails(selected);
            GUI.enabled=previous;
            if (modal) { DrawDiscard(); return; }
            if (dragging>=0 && Mouse.current!=null)
            {
                var area=DraggedArea(BagPointer);
                Stack(dragging,InteractionUI.VisibleDrag(ScreenSlot(area),BackpackOffset),true,overDuffle?hasRoom:bag.Fits(area,dragging) || bag.CanMergeAt(bag.ItemAt(dragging),area.position));
            }
        }

        RectInt DraggedArea(Vector2 point)
        {
            var area=bag[dragging];
            if (rotated) area.size=new Vector2Int(area.height,area.width);
            area.position=Vector2Int.RoundToInt((point-grab-GridOrigin)/Cell);
            int over=StackAt(point);
            if (over>=0 && bag.CanMergeAt(bag.ItemAt(dragging),bag[over].position))
                area.position=bag[over].position;
            return area;
        }

        // Use the same device coordinates for picking, previewing and committing a drop.
        bool HandleDrag(Mouse mouse,InventoryCommand command)
        {
            if (UiScale<=0) return false;
            var point=BagPointer;
            int target=StackAt(point);
            if (dragging<0 && mouse.leftButton.wasPressedThisFrame && target>=0)
            {
                selectedItem=dragging=target;
                rotated=false;
                grab=point-ScreenSlot(bag[target]).position;
            }
            if (dragging<0) return false;
            if (command is InventoryCommand.Close or InventoryCommand.Cancel)
            {
                dragging=-1;
                return command==InventoryCommand.Cancel;
            }
            if (command==InventoryCommand.Rotate && bag.ItemAt(dragging).CanRotate)
            {
                rotated=!rotated;
                grab=new Vector2(grab.y,grab.x);
            }
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (bag.IsLoot(dragging) && bag.IsBag(target))
                {
                    if (inventoryActions.DepositAt(bag,dragging,bag,target)) selectedItem=target-(dragging<target?1:0);
                    else InventoryNotice("Wrong bag or not enough room");
                }
                else if (!inventoryActions.Place(bag,dragging,bag,DraggedArea(point).position,rotated))
                    InventoryNotice("That space is blocked");
                dragging=-1;
            }
            return true;
        }

        void RotateStack(int index)
        {
            if (index<0 || index>=bag.Count || !bag.ItemAt(index).CanRotate) return;
            if (!inventoryActions.Place(bag,index,bag,bag[index].position,true)) InventoryNotice("No room to rotate");
        }

        void DrawItemDetails(int index)
        {
            Panel(94,-159,366,384,new Color32(14,27,28,255),7);
            if (bag.Count==0)
            {
                Text(118,-116,318,52,"BAG EMPTY",40,Paper,Left,headline);
                Text(118,-58,318,65,garage ? "Press E at the chest to take items." : "Press E near cash to collect it.",19,Muted,Left);
                return;
            }
            bool duffle=bag.IsBag(index);
            int value=bag.ItemAt(index).Worth;
            var slot=bag[index];
            Text(118,-141,210,35,"S E L E C T E D",15,Yellow,Left,heavy);
            Text(318,-141,118,35,slot.width+" × "+slot.height,18,Muted,Right);
            var item=bag.ItemAt(index);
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
                    if (ActionButton(SeparateArea,"E","Open bag",Slate)) InspectJewelry(bag,index);
                }
                else if (value==0) Text(118,100,318,40,"Empty",18,Muted,Left);
                else controls.HoldButton(SeparateArea,item,SeparateArea.Contains(BagPointer));
            }
            else
            {
                if (item.CanRotate && ActionButton(new Rect(118,14,318,49),"R","Rotate",Slate)) RotateStack(index);
                if (bag.HasBagFor(item) && ActionButton(new Rect(118,73,318,53),"E",item.PrimaryLabel,Slate))
                {
                    TransferItem(index);
                    return;
                }
            }
            ItemActions(index);
        }

        void ItemActions(int index)
        {
            if (ActionButton(new Rect(118,148,151,53),"G","Drop",Slate)) DropItem(index);
            if (ActionButton(new Rect(285,148,151,53),"Q","Discard",Slate,false,true)) pendingDiscard=index;
        }

        void DrawDiscard()
        {
            Panel(-497,-333,994,666,new Color(.01f,.06f,.07f,.79f),9);
            Card(-273,-152,546,304);
            Text(-236,-122,472,32,"P E R M A N E N T   A C T I O N",15,Coral,Left,heavy);
            string item=DiscardName(bag,pendingDiscard);
            Text(-236,-81,472,54,"DISCARD "+item+"?",item.Length>19 ? 30 : 38,Paper,Left,headline);
            Text(-236,-18,472,55,"You can’t recover this. Drop it instead to\npick it up later.",19,Muted,Left);
            if (ActionButton(new Rect(-236,59,200,60),"ESC","Cancel",Slate)) pendingDiscard=-1;
            if (ActionButton(new Rect(36,59,200,60),"Q","Discard",Coral,true))
            {
                inventoryActions.Discard(bag,pendingDiscard);
                pendingDiscard=-1;
            }
        }
    }
}
