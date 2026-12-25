using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Inspect the same live grid from either inventory. Never copy or serialize its contents.
        Backpack jewelGrid;
        ItemInstance jewelBag;
        int jewelPage, jewelSelection=-1;
        bool insideBag, jewelDrag, quickJewel;
        Vector2 jewelStart;
        Rect? jewelPress;
        string jewelNotice;
        const int PageSize=24;
        static readonly Rect TakeButton=new(-328,188,187,54), PreviousPage=new(410,200,48,44),
            NextPage=new(557,200,48,44), CloseBag=new(435,301,196,53);
        readonly StashViewport ownerScroll=new(6);
        int OwnerSize => Mathf.Min(488/jewelGrid.Width,366/ownerScroll.Rows);
        Rect OwnerView=>new(-610,-206,jewelGrid.Width*OwnerSize,Mathf.Min(ownerScroll.Rows,jewelGrid.Height)*OwnerSize);
        int PageCount => (jewelBag.Capacity+PageSize-1)/PageSize;
        int PageEnd => Mathf.Min(jewelBag.Capacity,(jewelPage+1)*PageSize);
        Rect OwnerSlot(RectInt area) => new(OwnerView.position+((Vector2)area.position-Vector2.up*ownerScroll.First)*OwnerSize,(Vector2)area.size*OwnerSize);
        Rect EntrySlot(int index)
        {
            int i=index%PageSize;
            return EntryColumns==3 ? new Rect(114+i%EntryColumns*120,-205+i/EntryColumns*120,120,120) :
                new Rect(-15+i%EntryColumns*104,-217+i/EntryColumns*101,101,101);
        }
        int OwnerAt(Vector2 point)
        {
            for (int i=0;i<jewelGrid.Count;i++)
                if (OwnerView.Contains(point) && OwnerSlot(jewelGrid[i]).Contains(point)) return i;
            return -1;
        }
        int EntryAtPointer()
        {
            for (int i=jewelPage*PageSize;i<PageEnd;i++)
                if (EntrySlot(i).Contains(menuPointer)) return i;
            return -1;
        }
        void InspectJewelry(Backpack source,int index)
        {
            jewelCell=default;
            jewelRight=true;
            jewelGrid=source;
            ownerScroll.Reset();
            ownerScroll.Reveal(source[index]);
            jewelBag=source.ItemAt(index);
            pressedButton=null;
            withdrawal.Cancel();
            stash.CancelDrag();
            ChangePage(0);
        }
        void ChangePage(int page)
        {
            jewelPage=Mathf.Clamp(page,0,PageCount-1);
            insideBag=true;
            jewelSelection=jewelPage*PageSize<jewelBag.Occupied ? jewelPage*PageSize : -1;
            jewelNotice=null;
            CancelJewelPress();
        }
        void CancelJewelPress()
        {
            jewelPress=null;
            jewelDrag=quickJewel=false;
        }
        void CloseJewelry()
        {
            if (jewelGrid==null) return;
            int index=OwnerIndex();
            if(Pad.Active && index>=0)padGrid.Focus(jewelGrid,index);
            if (mode==ScreenMode.Backpack) selectedItem=Mathf.Max(0,index);
            else stash?.Reselect(jewelGrid,index);
            jewelGrid=null;
            jewelBag=null;
            CancelJewelPress();
        }
        int OwnerIndex()
        {
            for (int i=0;i<jewelGrid.Count;i++) if (jewelGrid.ItemAt(i)==jewelBag) return i;
            return -1;
        }
        void MoveJewel(bool drag)
        {
            if (jewelSelection<0) return;
            int target=OwnerIndex();
            if (target<0) { CloseJewelry(); return; }
            var grid=OwnerSlot(new RectInt(0,0,jewelGrid.Width,jewelGrid.Height));
            int over=drag ? OwnerAt(menuPointer) : -1;
            bool moved;
            if (insideBag)
            {
                if (drag && !OwnerView.Contains(menuPointer)) return;
                Vector2Int? cell=drag && over<0 ? Vector2Int.FloorToInt((menuPointer-grid.position)/OwnerSize) : null;
                moved=inventoryActions.TakePiece(jewelGrid,target,jewelSelection,jewelGrid,over,cell);
                if (!moved) jewelNotice=over>=0 ? "Choose another bag with space" : "No free space";
                else
                {
                    jewelNotice=null;
                    if (jewelSelection>=jewelBag.Occupied) jewelSelection--;
                    if (jewelSelection<jewelPage*PageSize) ChangePage(jewelPage-1);
                }
            }
            else
            {
                if (drag && over<0 && EntryAtPointer()<0) return;
                if (over>=0) target=over;
                moved=inventoryActions.DepositAt(jewelGrid,jewelSelection,jewelGrid,target);
                if (moved) ChangePage((jewelBag.Occupied-1)/PageSize);
                else jewelNotice="Choose a jewelry bag with space";
            }
        }
        bool jewelRight;
        Vector2Int jewelCell;
        int EntryColumns=>jewelBag.Capacity<=9?3:6;
        Rect JewelFocus
        {
            get
            {
                if(!jewelRight)return OwnerSlot(ControllerGrid.AreaAt(jewelGrid,jewelCell,jewelDrag));
                int index=jewelPage*PageSize+jewelCell.y*EntryColumns+jewelCell.x;
                return EntrySlot(Mathf.Min(index,PageEnd-1));
            }
        }
        void ControlJewelry()
        {
            if(Pad.Back){if(jewelDrag)CancelJewelPress();else CloseJewelry();return;}
            if(!jewelDrag && (Pad.L3 || Pad.R3))
            {
                int current=OwnerIndex();
                for(int step=1;step<jewelGrid.Count;step++)
                {
                    int next=(current+(Pad.R3?step:-step)+jewelGrid.Count)%jewelGrid.Count;
                    if(!jewelGrid.ItemAt(next).IsJewelBag)continue;
                    InspectJewelry(jewelGrid,next);
                    break;
                }
                return;
            }
            if(Pad.Tab!=0){jewelRight=Pad.Right;jewelCell=default;}
            if(!jewelDrag && (Pad.Fire || Pad.Stab)){ChangePage(jewelPage+(Pad.Fire?1:-1));jewelCell=default;jewelRight=true;}
            if(jewelRight)
            {
                int last=PageEnd-jewelPage*PageSize-1;
                jewelCell.y=Mathf.Clamp(jewelCell.y+Pad.Y,0,last/EntryColumns);
                int lastColumn=Mathf.Min(EntryColumns-1,last-jewelCell.y*EntryColumns);
                jewelCell.x=Mathf.Clamp(jewelCell.x+Pad.X,0,lastColumn);
            }
            else
            {
                jewelCell=ControllerGrid.Step(jewelGrid,jewelCell,Pad.X,Pad.Y,jewelDrag);
                ownerScroll.Reveal(ControllerGrid.AreaAt(jewelGrid,jewelCell,jewelDrag));
            }
            menuPointer=JewelFocus.center;
            if(jewelDrag)
            {
                if(Pad.Confirm){MoveJewel(true);CancelJewelPress();jewelSelection=-1;}
                return;
            }
            insideBag=jewelRight;
            int owner=OwnerAt(menuPointer);
            if(!jewelRight && owner>=0 && jewelGrid.ItemAt(owner).IsJewelBag && Pad.Confirm)
            {InspectJewelry(jewelGrid,owner);return;}
            jewelSelection=jewelRight?EntryAtPointer():owner;
            if(jewelRight?jewelSelection>=jewelBag.Occupied:owner<0 || jewelGrid.ItemAt(owner) is not {IsJewelry:true,Quantity:1})
                jewelSelection=-1;
            if(jewelSelection<0)return;
            if(Pad.Square){MoveJewel(false);jewelSelection=-1;}
            else if(Pad.Confirm)jewelDrag=true;
        }
        void UpdateJewelry(Keyboard key,Mouse mouse)
        {
            if(Pad.Active){ControlJewelry();return;}
            if (key.escapeKey.wasPressedThisFrame || key.tabKey.wasPressedThisFrame)
            {
                if (jewelPress.HasValue) CancelJewelPress(); else CloseJewelry();
                return;
            }
            if((!jewelPress.HasValue || jewelDrag && insideBag) &&
               ownerScroll.Tick(OwnerView,jewelGrid.Height,mouse,menuPointer,jewelDrag))return;
            if (!jewelPress.HasValue)
            {
                int shortcut=key.digit1Key.wasPressedThisFrame?1:key.digit2Key.wasPressedThisFrame?2:key.digit3Key.wasPressedThisFrame?3:0;
                if (shortcut!=0)
                {
                    for (int i=0;i<jewelGrid.Count;i++)
                        if (jewelGrid.ItemAt(i).IsJewelBag && --shortcut==0) { InspectJewelry(jewelGrid,i); return; }
                }
                if (!OwnerView.Contains(menuPointer) && mouse.scroll.ReadValue().y!=0 && PageCount>1)
                { ChangePage(jewelPage+(mouse.scroll.ReadValue().y<0 ? 1 : -1)); return; }
                int owner=OwnerAt(menuPointer), entry=EntryAtPointer();
                bool loose=owner>=0 && jewelGrid.ItemAt(owner) is { IsJewelry:true,Quantity:1 };
                bool contained=entry>=0 && entry<jewelBag.Occupied;
                if (loose || contained)
                {
                    int hover=loose ? owner : entry;
                    if (insideBag!=contained || jewelSelection!=hover) jewelNotice=null;
                    insideBag=contained; jewelSelection=hover;
                }
                if (key.eKey.wasPressedThisFrame) { MoveJewel(false); return; }
                if (!mouse.leftButton.wasPressedThisFrame) return;
                jewelStart=menuPointer;
                if (loose || contained)
                {
                    jewelPress=loose ? OwnerSlot(jewelGrid[owner]) : EntrySlot(entry);
                    quickJewel=key.shiftKey.isPressed;
                }
                else if (owner>=0 && jewelGrid.ItemAt(owner).IsJewelBag) jewelPress=OwnerSlot(jewelGrid[owner]);
                else if (CloseBag.Contains(menuPointer)) jewelPress=CloseBag;
                else if (TakeButton.Contains(menuPointer)) jewelPress=TakeButton;
                else if (PageCount>1 && PreviousPage.Contains(menuPointer)) jewelPress=PreviousPage;
                else if (PageCount>1 && NextPage.Contains(menuPointer)) jewelPress=NextPage;
                return;
            }
            var rect=jewelPress.Value;
            int start=OwnerAt(jewelStart);
            bool switchBag=start>=0 && jewelGrid.ItemAt(start).IsJewelBag;
            bool control=rect==CloseBag || rect==TakeButton || rect==PreviousPage || rect==NextPage;
            if (!control && !switchBag && (menuPointer-jewelStart).sqrMagnitude>36) jewelDrag=true;
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            if (jewelDrag) MoveJewel(true);
            else if (rect.Contains(menuPointer))
            {
                if (switchBag) InspectJewelry(jewelGrid,start);
                else if (rect==CloseBag) CloseJewelry();
                else if (rect==PreviousPage) ChangePage(jewelPage-1);
                else if (rect==NextPage) ChangePage(jewelPage+1);
                else if (rect==TakeButton || quickJewel) MoveJewel(false);
            }
            CancelJewelPress();
        }

        void DrawJewelry()
        {
            if (Event.current.type!=EventType.Repaint) return;
            bool pack=jewelGrid.IsPlayerPack;
            Card(-646,-350,560,635);
            Card(-60,-350,706,635);
            Text(-610,-323,255,25,garage?"G A R A G E":"J O B   P A U S E D",16,Yellow,Left,heavy);
            Text(-610,-295,300,64,pack?"BACKPACK":"STASH",55,Paper,Left,headline);
            Text(-339,-319,207,26,pack?"PACK VALUE":"STASH VALUE",16,Muted,Right,heavy);
            Text(-350,-296,218,57,Money(jewelGrid.LootValue),42,Mint,Right,headline);
            GUI.DrawTexture(new Rect(-16,-323,78,86),jewelBag.Bag.Art,ScaleMode.ScaleToFit);
            Text(78,-322,265,24,"C O N T E N T S",16,Yellow,Left,heavy);
            Text(78,-298,359,65,jewelBag.Bag.title.ToUpperInvariant(),49,Paper,Left,headline);
            Text(427,-320,178,26,"BAG VALUE",16,Muted,Right,heavy);
            Text(420,-297,185,57,Money(jewelBag.Worth),42,Mint,Right,headline);
            ownerScroll.Draw(OwnerView,jewelGrid.Height);
            for(int row=ownerScroll.First;row<Mathf.Min(jewelGrid.Height,ownerScroll.First+ownerScroll.Rows);row++)
            for(int col=0;col<jewelGrid.Width;col++)
            {
                var cell=OwnerSlot(new RectInt(col,row,1,1));
                controls.Cell(cell.x+3,cell.y+3,OwnerSize-6);
            }
            int number=0;
            for(int i=0;i<jewelGrid.Count;i++)
            {
                var r=OwnerSlot(jewelGrid[i]);
                var item=jewelGrid.ItemAt(i);
                if (item.IsJewelBag) number++;
                if (!r.Overlaps(OwnerView) || !insideBag && i==jewelSelection && jewelDrag) continue;
                bool edge=r.yMin<OwnerView.yMin || r.yMax>OwnerView.yMax;
                if(edge) { GUI.BeginGroup(OwnerView); r.position-=OwnerView.position; }
                controls.InventoryTile(r,item,item==jewelBag || !insideBag && i==jewelSelection,clipGroup:edge?OwnerView:default);
                if (item.IsJewelBag && number<=3 && !Pad.Active)
                    controls.Keycap(new Rect(r.x+7,r.y+7,23,22),number.ToString(),item==jewelBag?Yellow:Chip,item==jewelBag?Dark:Paper,14);
                if(edge) GUI.EndGroup();
            }
            for (int i=jewelPage*PageSize;i<PageEnd;i++)
            {
                var r=EntrySlot(i);
                if (i>=jewelBag.Occupied || insideBag && i==jewelSelection && jewelDrag)
                    controls.Cell(r.x+3,r.y+3,r.width-6);
                else
                {
                    var entry=jewelBag.EntryAt(i);
                    controls.Jewel(r,entry.kind,entry.value,insideBag && i==jewelSelection);
                }
            }
            Text(-14,196,330,50,jewelBag.Occupied+" / "+jewelBag.Capacity+" pieces",21,Muted,Left,heavy);
            if (PageCount>1)
            {
                controls.Button(PreviousPage,Pad.Active?"LT":null,Pad.Active?"":"<",Slate,PreviousPage.Contains(menuPointer),center:true,enabled:jewelPage>0);
                controls.Button(NextPage,Pad.Active?"RT":null,Pad.Active?"":">",Slate,NextPage.Contains(menuPointer),center:true,enabled:jewelPage+1<PageCount);
                Text(458,199,99,46,(jewelPage+1)+" / "+PageCount,19,Paper);
            }
            Panel(-610,169,488,92,Chip,8);
            string tradeHint=null;
            if (jewelSelection>=0)
            {
                var loose=insideBag ? null : jewelGrid.ItemAt(jewelSelection);
                string id=insideBag ? jewelBag.EntryAt(jewelSelection).kind : loose.definitionId;
                tradeHint=Barter.Use(id);
                var d=Jewelry.Get(id);
                Text(-593,177,225,28,d.rarity,18,d.Color,Left,heavy);
                Text(-593,201,247,47,d.title.ToUpperInvariant(),29,Paper,Left,headline);
                controls.Button(TakeButton,Pad.Active?"WEST":"E",insideBag?"Take out":"Put in",Yellow,TakeButton.Contains(menuPointer),true,center:true);
                if (jewelDrag) controls.Jewel(InteractionUI.VisibleDrag(new Rect(menuPointer.x-46,menuPointer.y-46,92,92)),id,
                    insideBag ? jewelBag.EntryAt(jewelSelection).value : loose.Worth,true);
            }
            else Text(-592,181,449,62,"Select a piece",22,Muted,Left);
            Card(-646,297,1292,64);
            Text(-626,305,384,47,jewelNotice??tradeHint??"",18,Yellow,Left,heavy);
            if(Pad.Active)ControllerGrid.Outline(JewelFocus);
            Hint(-235,328,"LMB",Pad.Active?(jewelDrag?"Place":"Pick up"):"Select / drag",false,18);
            Hint(10,328,"SHIFT + LMB","Quick transfer",false,18);
            if(Pad.Active)Hint(222,328,"LB/RB","Panels",false,17);
            controls.Button(CloseBag,"ESC","Back",Slate,CloseBag.Contains(menuPointer),center:true);
            if(!jewelDrag)
            {
                int owner=OwnerAt(menuPointer),entryIndex=EntryAtPointer();
                if(owner>=0) controls.ItemName(OwnerSlot(jewelGrid[owner]),jewelGrid.ItemAt(owner));
                else if(entryIndex>=0 && entryIndex<jewelBag.Occupied)
                    controls.ItemName(EntrySlot(entryIndex),Jewelry.Name(jewelBag.EntryAt(entryIndex).kind));
            }
        }
    }
}
