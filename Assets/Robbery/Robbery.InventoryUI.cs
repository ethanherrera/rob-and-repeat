using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        const int Cell=130;
        static readonly Vector2 GridOrigin=new(-460,-162);
        int dragging=-1, pendingDiscard=-1, selectedItem;
        bool rotated;
        Vector2 grab;

        static Rect ScreenSlot(RectInt area) => new(GridOrigin+new Vector2(area.x,area.y)*Cell,
            new Vector2(area.width,area.height)*Cell);

        int HoveredStack() => hasFocus ? StackAt(BagPointer) : -1;

        AudioSource duffleFullSound;

        void PlayDuffleFull()
        {
            string capacity = Money(Backpack.DuffleCapacity);
            ShowToast(duffleIcon, "DUFFLE BAG FULL", capacity + " / " + capacity);
            if (!duffleFullSound) duffleFullSound=SpatialSound.Attach(gameObject,"Audio/DuffleFull");
            duffleFullSound.Play();
        }

        bool DepositCash(int source, int? target=null)
        {
            if (!bag.MoveToDuffle(source,target))
            {
                InventoryNotice("Duffle full");
                return false;
            }
            PlayPickup(transform.position);
            return true;
        }

        void TransferCash(int index)
        {
            if (bag.IsDuffle(index))
            {
                if (!bag.Withdraw(index))
                    InventoryNotice(bag.StoredAt(index)==0 ? "Duffle empty" : "No space in inventory");
                else PlayPickup(transform.position);
            }
            else if (bag.HasDuffle) DepositCash(index);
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
            bool duffle=bag.IsDuffle(index);
            if (duffle) GUI.DrawTexture(new Rect(x+12,y+7,w-24,h-24),duffleIcon,ScaleMode.ScaleToFit);
            else
            {
                var prior=GUI.matrix;
                if (h>w)
                    GUI.matrix=prior*Matrix4x4.Translate(r.center)*Matrix4x4.Rotate(Quaternion.Euler(0,0,90))*
                        Matrix4x4.Translate(-r.center);
                GUI.DrawTexture(new Rect(r.center.x-102,r.center.y-57,204,114),billIcon);
                GUI.matrix=prior;
            }
            float priceWidth=duffle?84:68;
            Panel(x+w-priceWidth-9,y+h-39,priceWidth,30,Chip,4);
            Text(x+w-priceWidth-9,y+h-39,priceWidth,30,
                Money(duffle?bag.StoredAt(index):Backpack.StackValue),18,Mint,TextAnchor.MiddleCenter,heavy);
        }

        const float BackpackOffset = 155;
        Vector2 BagPointer => menuPointer - Vector2.right * BackpackOffset;
        Texture2D knifeIcon, pistolIcon, heldFill, spareFill;

        void DrawInventory()
        {
            if (Event.current.type==EventType.Repaint)
            {
                Card(-652,-333,286,666);
                Text(-626,-301,150,24,"E Q U I P P E D",14,Muted,Left,heavy);
                GUI.DrawTexture(new Rect(-467,-294,74,9),stripes,ScaleMode.StretchToFill,true,0,Tint(Yellow),0,0);
                Text(-626,-278,240,51,"WEAPONS",43,Paper,Left,headline);
                DrawWeaponSlot(-207,false);
                DrawWeaponSlot(57,true);
            }

            // Keep the grid, details, and confirmation overlay in backpack-local coordinates.
            var previous=GUI.matrix;
            GUI.matrix=previous*Matrix4x4.Translate(Vector3.right*BackpackOffset);
            DrawBag();
            if (pendingDiscard < 0) DrawToast(-ToastWidth/2, -274);
            GUI.matrix=previous;
        }

        static Texture2D SlotFill(bool held)
        {
            var center=held ? new Color32(96,101,78,255) : new Color32(57,76,78,255);
            var edge=held ? new Color32(46,57,48,255) : new Color32(26,42,45,255);
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false)
                { wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave };
            for (int y=0;y<64;y++)
                for (int x=0;x<64;x++)
                {
                    var distance=new Vector2(x-34,y-38).magnitude/41f;
                    texture.SetPixel(x,y,Tint(Color.Lerp(center,edge,distance)));
                }
            texture.Apply(false,true);
            return texture;
        }

        void DrawWeaponSlot(float y,bool pistol)
        {
            bool held=weapons.PistolInHand==pistol;
            if (!heldFill) heldFill=SlotFill(true);
            if (!spareFill) spareFill=SlotFill(false);
            const float x=-629;
            Panel(x,y,240,247,held ? Yellow : new Color32(57,76,77,255),8);
            GUI.DrawTexture(new Rect(x+2,y+2,236,243),held ? heldFill : spareFill,
                ScaleMode.StretchToFill,true,0,Color.white,0,6);
            if (held)
            {
                Panel(x+17,y+27,8,8,Yellow,4);
                Text(x+33,y+18,180,25,"I N  H A N D",14,Yellow,Left,heavy);
            }
            var icon=pistol ? pistolIcon : knifeIcon;
            var rect=pistol ? new Rect(x+22,y+42,199,143) : new Rect(x+12,y+41,216,145);
            for (int i=-1;i<=1;i++)
            {
                var shadow=rect;
                shadow.y+=9+i*3;
                GUI.DrawTexture(shadow,icon,ScaleMode.ScaleToFit,true,0,new Color(0,0,0,.14f),0,0);
            }
            GUI.DrawTexture(rect,icon,ScaleMode.ScaleToFit,true,0,Tint(new Color(.90f,.90f,.90f)),0,0);
            Panel(x+2,y+194,236,51,new Color32(7,21,22,133),5);
            Text(x+16,y+194,211,51,pistol ? "ROBME R19" : "KITCHEN KNIFE",26,
                held ? Yellow : Paper,Left,headline);
        }

        void DrawBag()
        {
            Card(-497,-333,994,666);
            Panel(-459,-288,6,17,Yellow);
            Panel(-449,-288,6,17,Yellow);
            Text(-432,-296,320,32,"J O B   P A U S E D",15,Yellow,Left,heavy);
            Text(-460,-267,480,74,"BACKPACK",64,Paper,Left,headline);
            Text(176,-285,284,28,"T O T A L   H A U L",15,Muted,Right,heavy);
            Text(124,-261,336,66,Money(bag.Value),52,Mint,Right,headline);
            for (int i=0;i<Backpack.Columns*Backpack.Rows;i++)
            {
                float x=GridOrigin.x+i%Backpack.Columns*Cell+3,y=GridOrigin.y+i/Backpack.Columns*Cell+3;
                Panel(x,y,124,124,Slate,7);
                Panel(x+1,y+1,122,122,new Color32(28,43,45,255),6);
                Text(x,y,124,124,"+",24,new Color(1,1,1,.18f));
            }
            int hover=dragging<0 ? HoveredStack() : -1;
            int target=dragging>=0 && !bag.IsDuffle(dragging) ? HoveredStack() : -1;
            bool overDuffle=bag.IsDuffle(target);
            bool hasRoom=overDuffle && bag.StoredAt(target)+Backpack.StackValue<=Backpack.DuffleCapacity;
            if (hover>=0 && pendingDiscard<0) selectedItem=hover;
            selectedItem=Mathf.Clamp(selectedItem,0,Mathf.Max(0,bag.Count-1));
            int selected=pendingDiscard>=0 ? pendingDiscard : overDuffle ? target : selectedItem;
            for (int i=0;i<bag.Count;i++)
                if (dragging!=i) Stack(i,ScreenSlot(bag[i]),i==selected,!overDuffle || i!=target || hasRoom);

            Panel(-460,250,920,1,Slate);
            bool notice=Time.unscaledTime<noticeUntil;
            Text(-460,264,330,40,notice?inventoryNotice:UsedCells()+" / "+Backpack.Columns*Backpack.Rows+" cells used",
                18,notice?Yellow:Muted,Left);
            Hint(-132,284,"LMB","Drag",false,18);
            Hint(55,284,"R","Rotate",false,18);
            Hint(286,284,"TAB","Resume",false,18);

            bool modal=pendingDiscard>=0;
            bool previous=GUI.enabled;
            GUI.enabled=!modal && dragging<0;
            DrawItemDetails(selected);
            GUI.enabled=previous;
            if (modal) { DrawDiscard(); return; }
            if (dragging>=0 && Mouse.current!=null)
            {
                var area=DraggedArea(BagPointer);
                Stack(dragging,ScreenSlot(area),true,overDuffle?hasRoom:bag.Fits(area,dragging));
            }
        }

        RectInt DraggedArea(Vector2 point)
        {
            var area=bag[dragging];
            if (rotated) area.size=new Vector2Int(area.height,area.width);
            area.position=Vector2Int.RoundToInt((point-grab-GridOrigin)/Cell);
            return area;
        }

        // Use the same device coordinates for picking, previewing and committing a drop.
        bool HandleDrag(Mouse mouse,Keyboard keyboard)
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
            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame)
            {
                dragging=-1;
                return false;
            }
            if (keyboard.rKey.wasPressedThisFrame)
            {
                rotated=!rotated;
                grab=new Vector2(grab.y,grab.x);
            }
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (!bag.IsDuffle(dragging) && bag.IsDuffle(target))
                {
                    if (DepositCash(dragging,target)) selectedItem=target-(dragging<target?1:0);
                }
                else if (!bag.Move(dragging,DraggedArea(point).position,rotated))
                    InventoryNotice("That space is blocked");
                dragging=-1;
            }
            return true;
        }

        void DrawItemDetails(int index)
        {
            Panel(94,-159,366,384,new Color32(14,27,28,255),7);
            if (bag.Count==0)
            {
                Text(118,-116,318,52,"BAG EMPTY",40,Paper,Left,headline);
                Text(118,-58,318,65,"Hold E near cash to collect it.",19,Muted,Left);
                return;
            }
            bool duffle=bag.IsDuffle(index);
            int value=duffle?bag.StoredAt(index):Backpack.StackValue;
            var slot=bag[index];
            Text(118,-141,210,35,"S E L E C T E D",15,Yellow,Left,heavy);
            Text(318,-141,118,35,slot.width+" × "+slot.height,18,Muted,Right);
            Text(118,-91,318,56,duffle?"CASH DUFFLE BAG":"CASH STACK",40,Paper,Left,headline);
            Text(118,-25,200,44,Money(value)+(duffle?" / "+Money(Backpack.DuffleCapacity):""),21,Mint,Left,heavy);
            if (duffle)
            {
                Text(313,-25,123,44,"CASH ONLY",16,Muted,Right);
                Panel(118,34,318,10,Slate,2);
                Panel(118,34,318f*value/Backpack.DuffleCapacity,10,Mint,2);
                if (value==0) Text(118,73,318,50,"Empty · Cash goes here first",18,Muted,Left);
                else if (ActionButton(new Rect(118,73,318,53),"E","Withdraw "+Money(Backpack.StackValue),Slate))
                {
                    TransferCash(index);
                    return;
                }
            }
            else
            {
                Text(118,17,318,43,"Press R while dragging to rotate.",18,Muted,Left);
                if (bag.HasDuffle && ActionButton(new Rect(118,73,318,53),"E","Move to duffle",Slate))
                {
                    TransferCash(index);
                    return;
                }
            }
            if (ActionButton(new Rect(118,148,151,53),"G","Drop",Slate)) DropItem(index);
            if (ActionButton(new Rect(285,148,151,53),"Q","Discard",Slate,false,true)) pendingDiscard=index;
        }

        void DrawDiscard()
        {
            Panel(-497,-333,994,666,new Color(.01f,.06f,.07f,.79f),9);
            Card(-273,-152,546,304);
            Text(-236,-122,472,32,"P E R M A N E N T   A C T I O N",15,Coral,Left,heavy);
            string item=bag.IsDuffle(pendingDiscard)?"DUFFLE AND "+Money(bag.StoredAt(pendingDiscard)):Money(Backpack.StackValue);
            Text(-236,-81,472,54,"DISCARD "+item+"?",38,Paper,Left,headline);
            Text(-236,-18,472,55,"You can’t recover this. Drop it instead to\npick it up later.",19,Muted,Left);
            if (ActionButton(new Rect(-236,59,200,60),"ESC","Cancel",Slate)) pendingDiscard=-1;
            if (ActionButton(new Rect(36,59,200,60),"Q","Discard",Coral,true))
            {
                bag.Discard(pendingDiscard);
                pendingDiscard=-1;
            }
        }
    }
}
