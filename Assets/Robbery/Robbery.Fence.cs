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
        static readonly Rect SellSelection=new(98,173,511,68);
        static readonly Rect Fewer=new(98,-12,85,64), More=new(365,-12,85,64), Maximum=new(466,-12,143,64);
        static Rect FenceTile(int i)=>new(-650+i%3*224,-94+i/3*202,210,188);

        void UpdateFence(Keyboard key,System.Func<Rect,bool> click)
        {
            if(click(FenceJobs)) { OpenJournal(Journal.Missions);return; }
            if(click(FenceRewards)) { OpenJournal(Journal.Rewards);return; }
            if(fence.Pieces==0) return;
            int index=fence.Index, count=fence.Quantity;
            for(int i=0;i<fence.Lots.Count;i++)
                if(click(FenceTile(i))) index=i;
            if(key.upArrowKey.wasPressedThisFrame) index=(index+fence.Lots.Count-1)%fence.Lots.Count;
            if(key.downArrowKey.wasPressedThisFrame) index=(index+1)%fence.Lots.Count;
            if(index!=fence.Index) count=1;
            else if(key.leftArrowKey.wasPressedThisFrame || click(Fewer)) count--;
            else if(key.rightArrowKey.wasPressedThisFrame || click(More)) count++;
            else if(click(Maximum)) count=fence.Selected.Count;
            else if(fence.Available && (click(SellSelection) || key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame))
            {
                pressedButton=null;
                var kind=fence.Selected.Kind;
                if(fence.Sell(career))
                {
                    career.progress.sales+=fence.Payout;
                    career.progress.AppraiseCareer(career);
                    fenceReceipt=$"Sold {count} × {Jewelry.Name(kind)} for {Money(fence.Payout)}";
                    PlayItem(Cue.RegisterOpen);
                }
                else fenceReceipt="Stash changed. Check the new offer.";
                fence=new FenceMarket(career,kind);
                return;
            }
            count=Mathf.Clamp(count,1,fence.Lots[index].Count);
            if(index==fence.Index && count==fence.Quantity) return;
            fence.Select(index,count);
            fenceReceipt=null;
            pressedButton=null;
            if(menuClick) menuClick.Play();
        }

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
            string url=browsingGuide ? "thiefsguide.onion / "+Pages[guideIndex].Name.ToLowerInvariant() : browsingPeptides ? "peptides.onion / catalog / "+Peptides[peptide].name.ToLowerInvariant() : fence!=null ? "www.definitelylegit.shop / sell / jewelry" :
                "www.robme.shop / gear / "+ProductNames[product].ToLowerInvariant();
            Tab(CareerTab,"Career",false);
            Text(138,-395,355,54,url,16,Muted,Left);
        }

        void DrawFence()
        {
            Color cream=new Color32(255,237,201,255), green=new Color32(21,79,70,255);
            Color sand=new Color32(229,209,170,255);
            Panel(-720,-330,1440,735,cream);
            Panel(-720,-330,1440,98,green);
            Text(-654,-330,415,98,"Definitely Legit™",48,Paper,Left,headline);
            JournalButton(FenceJobs,"Missions");
            JournalButton(FenceRewards,"Rewards ("+Progress.Waiting+")",Progress.Waiting>0);
            Text(220,-330,240,98,"STASH CASH",18,Paper,Right,heavy);
            Text(460,-330,191,98,Money(career.inventory.stash.Value),36,Mint,Right,headline);
            Text(-650,-209,490,67,"STASH JEWELRY",52,Dark,Left,headline);
            Text(-145,-205,157,62,fence.Pieces+(fence.Pieces==1?" piece":" pieces"),23,Dark,Right,heavy);
            Text(-650,-148,660,38,"Loose pieces and jewelry in stashed bags",22,Dark,Left);
            if(fence.Pieces==0)
                Text(-650,-94,658,390,"NO JEWELRY IN STASH",36,Dark,TextAnchor.MiddleCenter,headline);
            for(int i=0;i<fence.Lots.Count;i++)
            {
                var lot=fence.Lots[i];
                var r=FenceTile(i);
                bool selected=i==fence.Index;
                if(selected) Panel(r.x,r.y,r.width,r.height,Yellow,10);
                float inset=selected?5:0;
                Panel(r.x+inset,r.y+inset,r.width-2*inset,r.height-2*inset,
                    r.Contains(menuPointer)?Color.Lerp(Slate,Paper,.12f):selected?green:Slate,8);
                GUI.DrawTexture(new Rect(r.center.x-65,r.y+10,130,130),Jewelry.Icon(lot.Kind),ScaleMode.ScaleToFit);
                Panel(r.xMax-65,r.y+12,53,32,Dark,5);
                Text(r.xMax-65,r.y+12,53,32,"×"+lot.Count,19,Paper,TextAnchor.MiddleCenter,heavy);
                Text(r.x+4,r.y+140,r.width-8,37,Jewelry.Name(lot.Kind),21,selected?Yellow:Paper,TextAnchor.MiddleCenter,heavy);
            }
            Panel(56,-198,595,495,Dark,12);
            Text(98,-183,300,60,"CURRENT OFFER",24,Paper,Left,heavy);
            Color accent=fence.Rate>100 ? Mint : fence.Rate<100 ? Coral : Yellow;
            Text(410,-186,199,63,fence.Rate+"%",48,accent,Right,headline);
            Panel(98,-118,511,2,Slate);
            var selectedLot=fence.Selected;
            int available=selectedLot?.Count??0;
            Text(98,-112,511,51,selectedLot==null?"NO JEWELRY":Jewelry.Name(selectedLot.Kind).ToUpperInvariant(),40,Paper,Left,headline);
            if(selectedLot!=null)
            {
                bool uniform=fence.Value==selectedLot.FirstValue*fence.Quantity;
                Text(98,-65,344,37,uniform?Money(selectedLot.FirstValue)+" base value each":Money(fence.Value)+" base value",21,Paper,Left);
                Text(440,-65,169,37,available+" in stash",21,Paper,Right);
            }
            void Step(Rect r,string title,bool enabled) =>
                controls.Button(r,null,title,Slate,r.Contains(menuPointer),center:true,enabled:enabled);
            Step(Fewer,"−",fence.Quantity>1);
            Step(More,"+",fence.Quantity<available);
            Step(Maximum,"Max",fence.Quantity<available);
            Text(183,-12,182,64,fence.Quantity.ToString(),40,Paper,TextAnchor.MiddleCenter,headline);
            Text(98,64,190,95,"YOU GET",23,Paper,Left,heavy);
            Text(275,64,334,95,Money(fence.Payout),64,Mint,Right,headline);
            string action=available==0?"Nothing to sell":"Sell "+fence.Quantity+(fence.Quantity==1?" piece":" pieces");
            controls.Button(SellSelection,fence.Available?"ENTER":null,action,fence.Available?Yellow:Slate,
                SellSelection.Contains(menuPointer),light:true,center:true,enabled:fence.Available);
            bool full=available>0 && !fence.Available;
            string hint=full?"Make room for cash in your stash":fenceReceipt ??
                (available==0?"Move jewelry into your stash":"Choose how many to sell");
            Text(98,247,511,40,hint,20,full?Coral:fenceReceipt!=null?Mint:Paper,Left);
            Panel(-720,331,1440,74,sand);
            Text(-650,331,678,74,"Offer refreshes after every robbery",20,Dark,Left,heavy);
            Text(30,331,620,74,"Payment goes to your stash",20,Dark,Right);
        }
    }
}
