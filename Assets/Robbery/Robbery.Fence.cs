using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Rect CareerTab=new(0,-395,126,54);
        FenceMarket fence;
        string fenceReceipt;
        static readonly Rect ShopTab=new(-626,-395,148,54);
        static readonly Rect FenceTab=new(-470,-395,124,54);
        void DrawBrowser()
        {
            Panel(-630,-405,1350,75,new Color32(3,17,16,255));
            controls.Button(LeaveComputer,"ESC","Leave computer",Dark,LeaveComputer.Contains(menuPointer),center:true);
            void Tab(Rect area,string title,bool active) =>
                controls.Button(area,null,title,active ? Slate : Dark,area.Contains(menuPointer),center:true);
            Tab(ShopTab,"Shopping",fence==null && !browsingPeptides && !browsingGuide);
            Tab(GuideTab,"Thief’s Guide",browsingGuide);
            Tab(PeptideTab,"Peptides",browsingPeptides);
            Tab(FenceTab,"Fence",fence!=null);
            string url=browsingGuide ? "thiefsguide.onion / "+Pages[guideIndex].Name.ToLowerInvariant() : browsingPeptides ? "peptides.onion / catalog / "+Peptides[peptide].name.ToLowerInvariant() : fence!=null ? "www.definitelylegit.shop / sell" :
                "www.robme.shop / gear / "+ProductNames[product].ToLowerInvariant();
            Tab(CareerTab,"Career",false);
            Text(138,-395,355,54,url,16,Muted,Left);
        }

        static readonly Rect Review=new(49,204,548,57),AcceptSale=new(7,53,256,56),CancelSale=new(-262,53,243,56);
        static Rect TradeCell(int index,bool right)=>new((right?48:-632)+index%5*114,-154+index/5*85,110,81);
        int dragLot=-1;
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
            if(click(FenceJobs)) { OpenJournal(Journal.Missions);return; }
            if(click(FenceRewards)) { OpenJournal(Journal.Rewards);return; }
            if(Enter(key)||click(Review))
            {
                if(fence.Fits)fence.Confirming=true;
                else PlayItem(Cue.TradeDenied);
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
            JournalButton(FenceJobs,"Missions");
            JournalButton(FenceRewards,"Rewards ("+Progress.Waiting+")",Progress.Waiting>0);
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
                    Text(r.x+45,r.y+49,58,30,"×"+count,18,Paper,Right,heavy);
                    if(r.Contains(menuPointer))Text(-632,199,564,58,(Merchandise.Find(lot.Kind)?.name??Jewelry.Name(lot.Kind))+"   "+Money(lot.FirstValue)+" base",22,Mint,Left);
                    if(dragLot==i && fromSale==right && Mouse.current?.leftButton.isPressed==true)
                        GUI.DrawTexture(new Rect(menuPointer.x-32,menuPointer.y-32,64,64),icon,ScaleMode.ScaleToFit);
                }
            }
            JournalButton(Review,"Review sale     "+fence.Units+(fence.Units==1?" item     ":" items     ")+Money(fence.Total),fence.Fits);
            Text(-632,277,1240,42,fenceReceipt??(fence.Units>0&&!fence.Fits?"Make room for payment in the stash":"Click or drag one   /   Shift moves the stack   /   Esc cancels"),22,Paper,Left);
            if(!fence.Confirming)return;
            Card(-303,-152,606,306);
            Text(-260,-134,528,73,"SELL FOR "+Money(fence.Total)+"?",46,Paper,Left,headline);
            Wrapped(-260,-55,523,90,fence.LastRing?"This uses your last diamond ring for reserve cutters.":"Payment goes to your stash. This sale is final.",22,fence.LastRing?Yellow:Paper);
            JournalButton(CancelSale,"Cancel");JournalButton(AcceptSale,"Confirm sale",true);
        }
    }
}
