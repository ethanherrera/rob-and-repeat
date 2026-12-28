using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        FenceMarket fence;
        string fenceReceipt;
        static readonly Rect ShopTab=new(-626,-395,148,54);
        static readonly Rect FenceTab=new(-470,-395,124,54);

        // Inset only the drawn copy. The first mouse click still uses the full desktop tab.
        Rect DrawTabPrompt(Rect tab,string key,bool left)
        {
            if(!Pad.Active)return tab;
            float width=ControllerPrompts.Width(key);
            controls.Key(left ? tab.xMin : tab.xMax-width,tab.center.y,key);
            if(left)tab.xMin+=width+8;
            else tab.xMax-=width+8;
            return tab;
        }

        void DrawBrowser()
        {
            Panel(-630,-405,1350,75,new Color32(3,17,16,255));
            controls.Button(LeaveComputer,"ESC","Leave computer",Dark,LeaveComputer.Contains(menuPointer),center:true);
            void Tab(Rect area,string title,bool active) =>
                controls.Button(area,null,title,active ? Slate : Dark,area.Contains(menuPointer),center:true);
            Tab(DrawTabPrompt(ShopTab,"LT",left:true),"Shopping",fence==null && !browsingPeptides && !browsingGuide);
            Tab(DrawTabPrompt(GuideTab,"RT",left:false),"Thief’s Guide",browsingGuide);
            Tab(PeptideTab,"Peptides",browsingPeptides);
            Tab(FenceTab,"Fence",fence!=null);
            if(Pad.Active)return;
            string url=browsingGuide ? "thiefsguide.onion / "+Pages[guideIndex].Name.ToLowerInvariant() : browsingPeptides ? "peptides.onion / catalog / "+Peptides[peptide].name.ToLowerInvariant() : fence!=null ? "www.definitelylegit.shop / sell" :
                "www.robme.shop / gear / "+ProductNames[product].ToLowerInvariant();
            Text(11,-395,475,54,url,16,Muted,Left);
        }

        static readonly Rect Review=new(49,204,548,57),AcceptSale=new(7,53,256,56),CancelSale=new(-262,53,243,56);
        static Rect TradeCell(int index,bool right)=>new((right?48:-632)+index%5*114,-154+index/5*85,110,81);
        int dragLot=-1,fenceCell;
        bool fromSale;
        void UpdateFence(Keyboard key,System.Func<Rect,bool> click)
        {
            if(fence.Confirming)
            {
                if(click(CancelSale)){fence.Confirming=false;return;}
                if(!Enter(key)&&!click(AcceptSale))return;
                bool done=Progress.Done(Objective.Business);
                if(fence.Commit(career))
                {
                    fenceReceipt="Sold "+fence.Units+" for "+Money(fence.Total);
                    career.progress.AppraiseCareer(career);
                    PlayItem(Cue.RegisterOpen);
                    if(!done && Progress.Done(Objective.Business))pickupSound.PlayOneShot(Cue.MissionComplete.Clip(),Cue.MissionComplete.Gain());
                }
                else { fenceReceipt="Stash changed. Review the offer again.";PlayItem(Cue.TradeDenied); }
                fence=new FenceMarket(career);
                return;
            }
            if(Pad.Triangle || !Pad.Active && Enter(key)||click(Review))
            {
                if(fence.Fits)fence.Confirming=true;
                else PlayItem(Cue.TradeDenied);
                return;
            }
            if(Pad.Active)
            {
                int x=Mathf.Clamp(fenceCell%10+Pad.X,0,9),y=Mathf.Clamp(fenceCell/10+Pad.Y,0,3);
                if(Pad.Tab!=0)x=x%5+(Pad.Right?5:0);
                fenceCell=x+10*y;
                int lot=y*5+x%5;
                menuPointer=TradeCell(lot,x>=5).center;
                if((Pad.Confirm || Pad.Square) && lot<fence.Lots.Count)
                {
                    int before=fence.Staged(lot);
                    fence.Stage(lot,(x>=5?-1:1)*(Pad.Square?fence.Lots[lot].Count:1));
                    if(fence.Staged(lot)!=before){fenceReceipt=null;PlayItem(ItemSounds.Resolve(fence.Lots[lot].Kind,ItemAction.Move));}
                }
                return;
            }
            var mouse=Mouse.current;
            if(mouse==null)return;
            if(mouse.leftButton.wasPressedThisFrame)
            {
                dragLot=-1;
                for(int i=0;i<fence.Lots.Count;i++)
                {
                    bool right=menuPointer.x>0;
                    if(!TradeCell(i,right).Contains(menuPointer))continue;
                    if(right?fence.Staged(i)==0:fence.Staged(i)==fence.Lots[i].Count)continue;
                    dragLot=i;fromSale=right;
                }
            }
            if(!mouse.leftButton.wasReleasedThisFrame||dragLot<0)return;
            int id=dragLot;dragLot=-1;
            if(id>=fence.Lots.Count)return;
            if(!TradeCell(id,fromSale).Contains(menuPointer)&&
                !new Rect(fromSale?-632:48,-154,570,340).Contains(menuPointer))return;
            fence.Stage(id,(fromSale?-1:1)*(key.shiftKey.isPressed?fence.Lots[id].Count:1));
            fenceReceipt=null;
            PlayItem(ItemSounds.Resolve(fence.Lots[id].Kind,ItemAction.Move));
        }
        void DrawFence()
        {
            Panel(-720,-330,1440,735,Dark);
            Text(-643,-316,364,60,"FENCE",48,Paper,Left,headline);
            string hoverName=null;
            Rect hoverSlot=default;
            for(int k=0;k<2;k++)
            {
                bool right=k==1;
                float x=right?48:-632;
                Text(x,-236,560,62,right?"SELL":"STASH",41,Paper,Left,headline);
                for(int i=0;i<20;i++)
                {
                    var r=TradeCell(i,right);

                    Panel(r.x,r.y,r.width,r.height,Slate,5);
                    if(i>=fence.Lots.Count)continue;
                    var lot=fence.Lots[i];
                    int count=right?fence.Staged(i):lot.Count-fence.Staged(i);
                    if(count<1)continue;
                    var icon=Merchandise.Find(lot.Kind)?.Icon??Jewelry.Get(lot.Kind).Icon;
                    GUI.DrawTexture(new Rect(r.x+14,r.y+4,76,65),icon,ScaleMode.ScaleToFit);
                    controls.StackBadge(r,count);
                    if(r.Contains(menuPointer))
                    {
                        hoverSlot=r;
                        hoverName=Merchandise.Find(lot.Kind)?.name??Jewelry.Name(lot.Kind);
                        Text(-632,199,564,58,hoverName+"   "+Money(lot.FirstValue)+" base",22,Mint,Left);
                    }
                    if(dragLot==i && fromSale==right && Mouse.current?.leftButton.isPressed==true)
                        GUI.DrawTexture(new Rect(menuPointer.x-32,menuPointer.y-32,64,64),icon,ScaleMode.ScaleToFit);
                }
            }
            if(Pad.Active)ControllerGrid.Outline(TradeCell(fenceCell/10*5+fenceCell%5,fenceCell%10>=5));
            JournalButton(Review,"Review sale     "+fence.Units+(fence.Units==1?" item     ":" items     ")+Money(fence.Total),fence.Fits);
            if(Pad.Active && fenceReceipt==null && (fence.Units==0 || fence.Fits))
            {
                Hint(-630,302,"OK","Move one");Hint(-405,302,"WEST","Move stack");Hint(-140,302,"NORTH","Review sale");
            }
            else Text(-632,277,1240,42,fenceReceipt??(fence.Units>0&&!fence.Fits?"Make room for payment in the stash":"Click or drag one   /   Shift moves the stack   /   Esc cancels"),22,Paper,Left);
            if(!fence.Confirming)
            {
                if(dragLot<0 && hoverName!=null) controls.ItemName(hoverSlot,hoverName);
                return;
            }
            Card(-303,-152,606,306);
            Text(-260,-134,528,73,"SELL FOR "+Money(fence.Total)+"?",46,Paper,Left,headline);
            Wrapped(-260,-55,523,90,fence.LastRing?"This uses your last diamond ring for reserve cutters.":"Payment goes to your stash. This sale is final.",22,fence.LastRing?Yellow:Paper);
            JournalButton(CancelSale,"Cancel");JournalButton(AcceptSale,"Confirm sale",true);
        }
    }
}
