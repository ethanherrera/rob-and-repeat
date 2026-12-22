using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        FenceMarket fence;
        string fenceReceipt;
        static readonly Rect ShopTab=new(-626,-395,148,54);
        static readonly Rect FenceTab=new(-470,-395,124,54);
        static readonly Rect SellAll=new(98,119,511,72);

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
            Text(10,-395,483,54,url,18,Muted,Left);
        }

        void DrawFence()
        {
            Color cream=new Color32(255,237,201,255), green=new Color32(21,79,70,255);
            Color sand=new Color32(229,209,170,255);
            Panel(-720,-330,1440,735,cream);
            Panel(-720,-330,1440,98,green);
            Text(-654,-330,415,98,"Definitely Legit™",48,Paper,Left,headline);
            Text(-295,-330,350,98,"J E W E L R Y   B U Y E R S",16,Mint,Left,heavy);
            Text(220,-330,240,98,"STASH CASH",18,Paper,Right,heavy);
            Text(460,-330,191,98,Money(career.inventory.stash.Value),36,Mint,Right,headline);
            Text(-651,-192,660,68,"STASH JEWELRY",56,Dark,Left,headline);
            Text(-650,-118,660,38,"All loose jewelry and pieces inside stashed jewelry bags.",22,Dark,Left);
            Panel(-650,-46,640,246,Slate,12);
            if(fence.Samples.Count==0)
                Text(-650,-46,640,246,"NO JEWELRY IN STASH",36,Muted,TextAnchor.MiddleCenter,headline);
            for(int i=0;i<fence.Samples.Count;i++)
            {
                float center=-330+(i-(fence.Samples.Count-1)*.5f)*202;
                var rect=new Rect(center-101,-24,202,202);
                GUI.DrawTexture(rect,Jewelry.Icon(fence.Samples[i]),ScaleMode.ScaleToFit);
            }
            Text(-650,216,390,55,fence.Pieces+(fence.Pieces==1?" PIECE":" PIECES"),32,Dark,Left,headline);
            Text(-318,216,308,55,Money(fence.Value)+" estimated",23,Dark,Right,heavy);
            Panel(56,-180,595,465,Dark,12);
            Text(98,-152,300,49,"CURRENT OFFER",24,Paper,Left,heavy);
            Color accent=fence.Rate>100 ? Mint : fence.Rate<100 ? Coral : Yellow;
            Text(410,-162,199,68,fence.Rate+"%",50,accent,Right,headline);
            Panel(98,-79,511,2,Slate);
            Text(98,-68,511,99,Money(fence.Payout),74,Mint,Left,headline);
            int delta=fence.Payout-fence.Value;
            string comparison=delta==0 ? "At estimated value" : Money(Mathf.Abs(delta))+(delta>0 ? " above" : " below")+" estimated value";
            Text(98,30,511,48,fence.Pieces==0 ? "Waiting for merchandise" : comparison,22,Paper,Left);
            controls.Button(SellAll,fence.Available ? "ENTER" : null,"Sell all jewelry",
                fence.Available ? Yellow : Slate,SellAll.Contains(menuPointer),light:true,center:true,enabled:fence.Available);
            string hint=fenceReceipt ?? (fence.Pieces==0 ? "Move jewelry into your stash to sell it." :
                fence.Fits ? "Cash goes straight into your stash." : "Make room for cash in your stash.");
            Text(98,205,511,47,hint,20,fenceReceipt!=null ? Mint : fence.Pieces>0 && !fence.Fits ? Coral : Paper,Left);
            Panel(-720,331,1440,74,sand);
            Text(-650,331,678,74,"One rate for the entire stash. Refreshes after every robbery.",19,Dark,Left,heavy);
            Text(30,331,620,74,"70% to 130%    /    Most offers land near 100%",19,Dark,Right);
        }
    }
}
