using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        enum Journal { Missions, Career, Milestones, Collection, Rewards, Requests }
        static readonly string[] Sections={"Contracts","Career","Challenges","Collection","Rewards","Requests"};
        // Journal order is independent of the serialized objective IDs.
        static Objective[] Jobs=>MissionCareer.Chapter;
        static readonly Objective[] Milestones={Objective.TwoStores,Objective.Clean,Objective.Safes,Objective.Headshots,Objective.ThreeStores,Objective.Odds,Objective.Professional};
        Objective[] JournalEntries=>section==Journal.Collection?Trophies:section==Journal.Milestones?Milestones:Jobs;
        internal static readonly Objective[] Trophies={Objective.Ledger,Objective.Crown,Objective.Clean,Objective.Safes,Objective.Reserve};
        internal static readonly string[] TrophyModels={"red_ledger","royale_crown","black_envelope","golden_safe","JewelGoldBar"};
        static readonly Rect JournalBack=new(467,-327,175,53), JournalAction=new(-144,210,323,57),
            JournalExtra=new(200,210,350,57);
        static Rect SectionArea(int i)=>new(-636+i*213,-235,204,55);
        static Rect JobRow(int i)=>new(-636,-150+i%7*61,430,55);
        static Rect GrantArea(int i)=>new(342,-138+i*105,230,58);
        static Rect ArchiveRow(int i)=>new(-636,-144+i*68,392,58);
        Journal section;
        bool journal,journalGuide,returnToRewards,fromCabinet;
        int jobIndex,archive,historyPage,journalWorth;
        readonly System.Collections.Generic.Dictionary<string,int> ownedStock=new();
        int Stashed(string id)
        {
            if(!ownedStock.TryGetValue(id,out int count))
                ownedStock[id]=count=FenceMarket.Collect(career.inventory.stash,id).Count;
            return count;
        }
        string journalNote;
        MissionCareer Progress=>career.progress;
        int WaitingGear=>Progress.Waiting+career.recoveredGear.Count;

        int GarageWorth()
        {
            DroppedItem.CaptureGarage(career);
            try { return MissionCareer.Worth(career); }
            finally { career.garageDrops.Clear(); }
        }

        void OpenJournal(Journal page)
        {
            journal=true;
            ownedStock.Clear();
            if(garage) journalWorth=GarageWorth();
            else journalWorth=MissionCareer.Worth(career);
            journalGuide=false;
            section=page;
            jobIndex=archive=historyPage=0;
            journalNote=null;
            pressedButton=null;
            facts?.Inspect(bag);
            if(page==Journal.Missions)
                while(jobIndex<Jobs.Length-1 && Progress.Done(Jobs[jobIndex])) jobIndex++;
        }

        void UpdateJournal(Keyboard key,Mouse mouse)
        {
            bool Click(Rect area)=>MenuClick(area,mouse);
            if(journalGuide)
            {
                if((key.escapeKey.wasPressedThisFrame || Pad.Back)||Click(ManualBack)) { journalGuide=false; pressedButton=null; }
                else UpdateGuide(key,mouse);
                return;
            }
            if((key.escapeKey.wasPressedThisFrame || Pad.Back)||Click(JournalBack))
            {
                journal=false;
                pressedButton=null;
                if(fromCabinet) ResumeGarage();
                else if(menuClick) menuClick.Play();
                return;
            }
            int next=(int)section;
            if((key.rightArrowKey.wasPressedThisFrame || Pad.X>0)||key.tabKey.wasPressedThisFrame || Pad.Right) next++;
            if((key.leftArrowKey.wasPressedThisFrame || Pad.X<0) || Pad.Left) next--;
            for(int i=0;i<Sections.Length;i++) if(Click(SectionArea(i))) next=i;
            if(next!=(int)section)
            {
                OpenJournal((Journal)((next+Sections.Length)%Sections.Length));
                if(menuClick) menuClick.Play();
                return;
            }
            if(section==Journal.Rewards)
            {
                if(!garage) return;
                if(Progress.grants.Count>0)jobIndex=StepMenu(key,jobIndex,Progress.grants.Count);
                if(Pad.Square || Click(JournalExtra))
                {
                    journal=false;
                    returnToRewards=true;
                    stash.Show(career.inventory);
                    SetMode(ScreenMode.Stash);
                    return;
                }
                bool all=Enter(key)||Click(JournalAction);
                bool attempt=all && career.recoveredGear.Count>0;
                bool any=attempt && career.RecoverGear();
                for(int i=0;i<Progress.grants.Count;i++)
                {
                    var g=Progress.grants[i];
                    if(g.claimed||(!all && !(Pad.Triangle && i==jobIndex) && !Click(GrantArea(i)))) continue;
                    attempt=true;
                    any|=Progress.Claim(career.inventory,g);
                }
                if(attempt)
                {
                    if(any) { ownedStock.Clear(); PlayItem(Cue.ItemPickup); Progress.peak=Mathf.Max(Progress.peak,GarageWorth()); }
                    if(fence!=null)fence=new FenceMarket(career);
                    journalNote=any?(WaitingGear>0?"Collected what fits. Remaining rewards stay here.":"Collected into your stash."):"Make space in your stash. Your reward will wait.";
                }
                return;
            }
            if(section==Journal.Career)
            {
                archive=StepMenu(key,archive,4);
                for(int i=0;i<4;i++) if(Click(ArchiveRow(i))) archive=i;
                if(archive==2)
                {
                    if((Pad.Confirm || Click(JournalAction))&&historyPage>0) historyPage--;
                    if((Pad.Square || Click(JournalExtra))&&(historyPage+1)*6<Progress.recent.Count) historyPage++;
                }
                return;
            }
            if(section==Journal.Requests)
            {
                jobIndex=StepMenu(key,jobIndex,SupplyRequest.Repeatable.Length);
                for(int i=0;i<SupplyRequest.Repeatable.Length;i++)if(Click(JobRow(i)))jobIndex=i;
                if(garage && (Enter(key)||Click(JournalAction)))Exchange(SupplyRequest.Repeatable[jobIndex]);
                return;
            }
            int count=JournalEntries.Length;
            if(count>7 && (Pad.Triangle || Click(NextJobs))) { jobIndex=jobIndex/7*7+7>=count?0:jobIndex/7*7+7;return; }
            jobIndex=StepMenu(key,jobIndex,count);
            for(int i=jobIndex/7*7;i<Mathf.Min(count,jobIndex/7*7+7);i++) if(Click(JobRow(i))) {jobIndex=i;break;}
            if(section==Journal.Missions && SupplyRequest.HandIn(Jobs[jobIndex]) is SupplyRequest request)
            {
                if(garage && Progress.Open(Jobs[jobIndex]))
                {
                    if(Pad.Confirm || Click(JournalAction)||Jobs[jobIndex]!=Objective.Diamond && Enter(key))Exchange(request);
                    else if(Jobs[jobIndex]==Objective.Diamond && (Pad.Square || Click(JournalExtra))) Exchange(SupplyRequest.HandIn(Objective.Diamond,true));
                }
                return;
            }
            if(!Enter(key)&&!Click(JournalAction)) return;
            if(section==Journal.Collection && garage)
            {
                var id=Trophies[jobIndex];
                if(!Progress.Done(id)) return;
                if(!Progress.displayed.Remove(id)) Progress.displayed.Add(id);
                garage.SyncCollection(Progress);
                PlayItem(Cue.ItemPickup);
            }
            else if(section==Journal.Missions)
            {
                OpenGuide(false);
                guideIndex=Jobs[jobIndex] switch
                {
                    Objective.Till=>7,Objective.TwoStores=>6,Objective.Ledger=>1,
                    Objective.Clean=>4,Objective.Office=>2,Objective.Reserve=>GuidePages.Articles.Length-1,_=>0
                };
                journalGuide=true;
            }
        }

        void JournalButton(Rect area,string name,bool selected=false)
        {
            string token=null;
            if(Pad.Active)
            {
                if(area==Review || area==NextJobs)token="NORTH";
                else if(area==JournalExtra)token="WEST";
                else if(area==AcceptSale || area==JournalAction)token="OK";
                else if(area==CancelSale)token="ESC";
            }
            controls.Button(area,token,name,selected?Yellow:Slate,area.Contains(menuPointer),light:selected,center:true);
        }

        static readonly Rect NextJobs=new(151,-325,277,50);
        void Exchange(SupplyRequest request)
        {
            bool before=Progress.ChapterComplete;
            string error=request.Exchange(career);
            ownedStock.Clear();
            journalNote=error??("Received "+request.reward+" in your stash");
            PlayItem(error!=null?Cue.TradeDenied:request.contract.HasValue?Cue.MissionComplete:Cue.TradeComplete);
            if(error!=null)return;
            if(!before && Progress.ChapterComplete)shopMusic.PlayOneShot(Cue.ExitWithCash.Clip(),Cue.ExitWithCash.Gain());
            if(fence!=null)fence=new FenceMarket(career);
            journalWorth=GarageWorth();
        }
        void DrawRequests()
        {
            var all=SupplyRequest.Repeatable;
            for(int i=0;i<all.Length;i++)JournalButton(JobRow(i),all[i].title,i==jobIndex);
            var row=all[jobIndex];
            Panel(-166,-150,793,430,Slate,10);
            Text(-138,-125,720,58,row.reward,34,Paper,Left,heavy);
            int y=-49;
            bool ready=true;
            foreach(var cost in row.costs)
            {
                int have=Stashed(cost.id);
                ready&=have>=cost.count;
                GUI.DrawTexture(new Rect(-138,y,46,46),Merchandise.Find(cost.id)?.Icon??Jewelry.Get(cost.id).Icon,ScaleMode.ScaleToFit);
                Text(-78,y,630,48,(Merchandise.Find(cost.id)?.name??Jewelry.Name(cost.id))+"     "+have+" / "+cost.count,23,have>=cost.count?Mint:Paper,Left);
                y+=55;
            }
            if(garage && row.Locked(career)) JournalButton(JournalAction,"Complete Inside Job",false);
            else if(garage)JournalButton(JournalAction,ready?"Trade from stash":"Missing items",ready);
            else Text(-138,170,680,62,"Trade in the garage",23,Muted,Left);
        }

        void DrawJournal()
        {
            if(journalGuide) { DrawGuide();return; }
            Card(-687,-363,1374,726);
            Text(-637,-339,700,75,section==Journal.Missions?(Progress.ChapterComplete?"CHAPTER COMPLETE":"SMALL TIME"):Sections[(int)section].ToUpperInvariant(),54,Paper,Left,headline);
            if(Pad.Active)Hint(223,-300,"LB/RB","Tabs",false,17);
            controls.Button(JournalBack,"ESC","Back",Slate,JournalBack.Contains(menuPointer),center:true);
            for(int i=0;i<Sections.Length;i++)
                JournalButton(SectionArea(i),Sections[i]+(i==4&&WaitingGear>0?" ("+WaitingGear+")":""),i==(int)section);
            if(section==Journal.Career) DrawCareer();
            else if(section==Journal.Rewards) DrawGrants();
            else if(section==Journal.Requests)DrawRequests();
            else DrawContracts();
            Text(-635,290,1270,42,journalNote??(section==Journal.Rewards?
                "Unclaimed gear stays in Rewards. Save at the garage typewriter.":
                section==Journal.Missions?"Contracts track automatically. Escape to keep your loot. Hand in items from your stash.":section==Journal.Requests?"Repeatable trades use items in your stash.":"Career progress is saved at the garage typewriter."),19,Muted,Left);
        }

        void DrawContracts()
        {
            bool wall=section==Journal.Collection, milestones=section==Journal.Milestones;
            int count=JournalEntries.Length;
            if(count>7)JournalButton(NextJobs,"Next page   "+(1+jobIndex/7)+" / "+((count+6)/7));
            for(int i=jobIndex/7*7;i<Mathf.Min(count,jobIndex/7*7+7);i++)
            {
                var entry=Contract.Get(JournalEntries[i]);
                string status=Progress.Done(entry.id)?"    DONE":Progress.Open(entry.id)?"":"    LOCKED";
                JournalButton(JobRow(i),(wall?entry.reward.Replace(" trophy",""):entry.name)+status,i==jobIndex);
            }
            var job=Contract.Get(JournalEntries[jobIndex]);
            bool done=Progress.Done(job.id),available=Progress.Open(job.id);
            Panel(-166,-150,793,430,Slate,10);
            var art=Resources.Load<Texture2D>("JobUI/"+job.art);
            if(art) GUI.DrawTexture(new Rect(372,-135,235,164),art,ScaleMode.ScaleToFit);
            Text(-139,-133,495,50,done?"COMPLETED":available?"AVAILABLE":"LOCKED",18,done?Mint:Yellow,Left,heavy);
            Text(-141,-91,502,72,job.name.ToUpperInvariant(),45,Paper,Left,headline);
            if(available && SupplyRequest.HandIn(job.id) is SupplyRequest hand)
            {
                int y=-16;
                bool ready=true;
                foreach(var cost in hand.costs)
                {
                    var goods=Merchandise.Find(cost.id);
                    var icon=goods?.Icon??Jewelry.Get(cost.id).Icon;
                    GUI.DrawTexture(new Rect(-140,y,44,44),icon,ScaleMode.ScaleToFit);
                    Text(-86,y,296,44,goods?.name??Jewelry.Name(cost.id),22,Paper,Left);
                    int owned=Stashed(cost.id);
                    ready&=owned>=cost.count;
                    Text(202,y,130,44,owned+" / "+cost.count,22,owned>=cost.count?Mint:Yellow,Right,heavy);
                    y+=46;
                }
                Text(-138,135,718,53,hand.contract==Objective.Diamond?"Choose one reward. This choice is final.":hand.reward,22,Mint,Left);
                if(garage)
                {
                    JournalButton(JournalAction,!ready?"Missing items":job.id==Objective.Diamond?"Trade for cutters":"Confirm hand-in",ready);
                    if(job.id==Objective.Diamond && ready)JournalButton(JournalExtra,"Trade for $135");
                }
                else Text(-138,210,720,55,"Hand in from the garage stash",22,Muted,Left);
                return;
            }
            Wrapped(-138,-10,484,90,job.goal,23,Paper);
            int amount=job.id==Objective.Business?(int)System.Math.Min(Progress.jewelrySales,int.MaxValue):facts?.Progress(job.id)??(job.id switch {
                Objective.Odds=>Progress.escapes,Objective.Safes=>Progress.safes,Objective.Headshots=>Progress.heads,Objective.ThreeStores=>Progress.bestStores,_=>0});
            string statusText=done?"Complete":!available?"Complete "+Contract.Get(job.prerequisite.Value).name+" first":
                SupplyRequest.HandIn(job.id)!=null?"Hand in from the garage stash":job.id==Objective.Clean&&facts?.kills>0?"Try again next raid":
                amount>=job.threshold&&!milestones?"Ready to escape":job.id==Objective.Clean?Money(amount)+" / "+Money(job.threshold):amount+" / "+job.threshold;
            Text(-138,78,713,44,statusText,24,Mint,Left,heavy);
            Text(-138,128,715,57,job.reward,23,Paper,Left);
            if(wall&&done&&garage) JournalButton(JournalAction,Progress.displayed.Contains(job.id)?"Take off display":"Put on display",true);
            if(!wall&&!milestones && SupplyRequest.HandIn(job.id)==null) JournalButton(JournalAction,"Thief’s Guide",true);
        }

        void DrawGrants()
        {
            if(Progress.grants.Count==0 && WaitingGear==0) Text(-628,-115,1200,60,"No rewards yet. Start with First Score.",29,Paper,Left);
            for(int i=0;i<Progress.grants.Count;i++)
            {
                var g=Progress.grants[i];
                int y=-151+i*105;
                bool picks=g.item==ItemDefinition.Lockpick;
                Panel(-635,y,1258,90,Slate,8);
                GUI.DrawTexture(new Rect(-606,y+6,96,76),Resources.Load<Texture2D>(picks?"JobUI/Lockpicks":"JobUI/StandardDuffle"),ScaleMode.ScaleToFit);
                Text(-479,y,394,90,picks?g.count+" lockpicks":"Standard duffle",25,Paper,Left,heavy);
                Text(-80,y,385,90,Contract.Get(g.from).name,21,Muted,Left);
                if(Pad.Active && jobIndex==i)ControllerGrid.Outline(new Rect(-635,y,1258,90));
                if(!g.claimed&&garage)controls.Button(GrantArea(i),Pad.Active && jobIndex==i?"NORTH":null,"Collect",Yellow,
                    GrantArea(i).Contains(menuPointer),light:true,center:true);
                else Text(342,y,230,90,g.claimed?"Collected":"In the garage",22,Mint);
            }
            if(!garage) return;
            if(career.recoveredGear.Count>0)
                Text(-621,163,1200,40,"Make room in your stash to collect waiting gear.",22,Mint,Left,heavy);
            var grid=career.inventory.stash;
            Text(-621,209,430,57,"Stash   "+grid.Used+" / "+(grid.Width*grid.Height)+" cells",23,Mint,Left,heavy);
            if(WaitingGear>0) JournalButton(JournalAction,"Collect what fits",true);
            JournalButton(JournalExtra,"Open stash");
        }

        void DrawCareer()
        {
            var c=Progress;
            for(int i=0;i<4;i++) JournalButton(ArchiveRow(i),i==0?"Overview":i==1?"Wealth":i==2?"Kill history":"Playtime",archive==i);
            void Row(int i,string name,string value)
            {
                int y=-150+i*43;
                Text(-190,y,465,42,name,22,Paper,Left);
                Text(246,y,375,42,value,23,Mint,Right,heavy);
            }
            if(archive==3)
            {
                var s=Tracking;
                string Clock(double t)=>$"{(int)(t/3600)}:{(int)(t/60)%60:00}:{(int)t%60:00}";
                Row(0,s.partialHistory?"Active since tracking began":"Active playtime",Clock(s.Total));
                Row(1,"Garage",Clock(s.garageSeconds));
                Row(2,"Robberies",Clock(s.raidSeconds));
                Row(3,"Inventory and stash",Clock(s.inventorySeconds));
                Row(4,"Shopping and guide",Clock(s.shoppingSeconds));
                Row(5,"Map and planning",Clock(s.planningSeconds));
                Row(6,"Last robbery",s.robberies.Count==0?"—":Clock(s.robberies[^1].seconds));
                Row(7,"Chapter completed in",s.chapterSeconds<0?"—":Clock(s.chapterSeconds));
                Wrapped(-190,206,801,72,"Garage and robbery times include inventory, shopping and planning.",19,Muted);
            }
            else if(archive==0)
            {
                Row(0,"Raids",c.raids.ToString());Row(1,"Escapes",c.escapes+" / "+(c.raids==0?"—":(100f*c.escapes/c.raids).ToString("0")+"%"));
                Row(2,"Deaths",c.deaths.ToString());Row(3,"Arrests",c.arrests.ToString());Row(4,"Abandoned",c.abandons.ToString());
                Row(5,"Kills",c.kills.ToString());Row(6,"Headshot kills",c.heads.ToString());
                Row(7,"Kill / death ratio",c.deaths==0?"—":((float)c.kills/c.deaths).ToString("0.00"));
                Row(8,"Most stores escaped with loot from",c.bestStores.ToString());Row(9,"Locks picked",c.locks.ToString());
            }
            else if(archive==1)
            {
                string Dollars(long v)=>"$"+v.ToString("N0");
                Row(0,"Net worth",Money(journalWorth));Row(1,"Peak worth",Money(c.peak));
                Row(2,"Cash picked up",Dollars(c.pickedUp));Row(3,"Cash extracted",Dollars(c.extracted));
                Row(4,"Jewelry extracted",Dollars(c.jewels));Row(5,"Fence proceeds",Dollars(c.sales));
                Row(6,"Spent",Dollars(c.spent));Row(7,"Best haul",Money(c.bestHaul));
                Wrapped(-190,206,801,72,"Cash, jewelry at base value and priced gear. Pending rewards and trophies are excluded.",19,Muted);
            }
            else
            {
                Text(-190,-154,820,47,"LAST 64 KILLS",30,Paper,Left,headline);
                for(int i=0;i<6;i++)
                {
                    int n=c.recent.Count-1-historyPage*6-i;
                    if(n<0) break;
                    var k=c.recent[n];
                    Row(i+1,"#"+k.raid+"   "+k.location+"   "+k.seconds+"s",k.actor+"   "+k.weapon+(k.head?"   Head":""));
                }
                if(historyPage>0) JournalButton(JournalAction,"Newer");
                if((historyPage+1)*6<c.recent.Count) JournalButton(JournalExtra,"Older");
            }
        }
    }
}
