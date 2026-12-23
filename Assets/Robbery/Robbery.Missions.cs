using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        enum Journal { Missions, Career, Milestones, Collection, Rewards }
        static readonly string[] Sections={"Missions","Career","Milestones","Collection","Rewards"};
        internal static readonly Objective[] Trophies={Objective.Ledger,Objective.Crown,Objective.Clean,Objective.Safes};
        internal static readonly string[] TrophyModels={"red_ledger","royale_crown","black_envelope","golden_safe"};
        static readonly Rect JournalBack=new(467,-327,175,53), JournalAction=new(-144,210,323,57),
            JournalExtra=new(200,210,350,57), FenceJobs=new(-255,-306,175,52), FenceRewards=new(-67,-306,212,52);
        static Rect SectionArea(int i)=>new(-636+i*257,-235,247,55);
        static Rect JobRow(int i)=>new(-636,-150+i*70,430,61);
        static Rect GrantArea(int i)=>new(342,-138+i*105,230,58);
        static Rect ArchiveRow(int i)=>new(-636,-144+i*68,392,58);
        Journal section;
        bool journal,journalGuide,returnToRewards,fromCabinet;
        int jobIndex,archive,historyPage,journalWorth;
        string journalNote;
        MissionCareer Progress=>career.progress;

        int GarageWorth()
        {
            DroppedItem.CaptureGarage(career);
            try { return MissionCareer.Worth(career); }
            finally { career.garageDrops.Clear(); }
        }

        void OpenJournal(Journal page)
        {
            journal=true;
            if(garage) journalWorth=GarageWorth();
            else journalWorth=MissionCareer.Worth(career);
            journalGuide=false;
            section=page;
            jobIndex=archive=historyPage=0;
            journalNote=null;
            pressedButton=null;
            facts?.Inspect(bag);
            if(page==Journal.Missions)
                while(jobIndex<5 && Progress.Done((Objective)jobIndex)) jobIndex++;
        }

        void UpdateJournal(Keyboard key,Mouse mouse)
        {
            bool Click(Rect area)=>MenuClick(area,mouse);
            if(journalGuide)
            {
                if(key.escapeKey.wasPressedThisFrame||Click(ManualBack)) { journalGuide=false; pressedButton=null; }
                else UpdateGuide(key,mouse);
                return;
            }
            if(key.escapeKey.wasPressedThisFrame||Click(JournalBack))
            {
                journal=false;
                pressedButton=null;
                if(fromCabinet) ResumeGarage();
                else if(menuClick) menuClick.Play();
                return;
            }
            int next=(int)section;
            if(key.rightArrowKey.wasPressedThisFrame||key.tabKey.wasPressedThisFrame) next++;
            if(key.leftArrowKey.wasPressedThisFrame) next--;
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
                if(Click(JournalExtra))
                {
                    journal=false;
                    returnToRewards=true;
                    stash.Show(career.inventory);
                    SetMode(ScreenMode.Stash);
                    return;
                }
                bool all=Enter(key)||Click(JournalAction),any=false,attempt=false;
                for(int i=0;i<Progress.grants.Count;i++)
                {
                    var g=Progress.grants[i];
                    if(g.claimed||(!all&&!Click(GrantArea(i)))) continue;
                    attempt=true;
                    any|=Progress.Claim(career.inventory,g);
                }
                if(attempt)
                {
                    if(any) { PlayItem(Cue.ItemPickup); Progress.peak=Mathf.Max(Progress.peak,GarageWorth()); }
                    if(fence!=null) fence=new FenceMarket(career);
                    journalNote=any?(Progress.Waiting>0?"Collected what fits. Remaining rewards stay here.":"Collected into your stash."):"Make space in your stash. Your reward will wait.";
                }
                return;
            }
            if(section==Journal.Career)
            {
                archive=StepMenu(key,archive,3);
                for(int i=0;i<3;i++) if(Click(ArchiveRow(i))) archive=i;
                if(archive==2)
                {
                    if(Click(JournalAction)&&historyPage>0) historyPage--;
                    if(Click(JournalExtra)&&(historyPage+1)*6<Progress.recent.Count) historyPage++;
                }
                return;
            }
            int count=section==Journal.Missions?6:section==Journal.Milestones?3:4;
            jobIndex=StepMenu(key,jobIndex,count);
            for(int i=0;i<count;i++) if(Click(JobRow(i))) jobIndex=i;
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
                guideIndex=jobIndex switch {0=>7,1=>6,2=>1,3=>4,4=>2,_=>0};
                journalGuide=true;
            }
        }

        void JournalButton(Rect area,string name,bool selected=false)
        {
            controls.Button(area,null,name,selected?Yellow:Slate,area.Contains(menuPointer),light:selected,center:true);
        }

        void DrawJournal()
        {
            if(journalGuide) { DrawGuide();return; }
            Card(-687,-363,1374,726);
            Text(-637,-339,700,75,section==Journal.Missions?"SMALL TIME":Sections[(int)section].ToUpperInvariant(),54,Paper,Left,headline);
            controls.Button(JournalBack,"ESC","Back",Slate,JournalBack.Contains(menuPointer),center:true);
            for(int i=0;i<Sections.Length;i++)
                JournalButton(SectionArea(i),Sections[i]+(i==4&&Progress.Waiting>0?" ("+Progress.Waiting+")":""),i==(int)section);
            if(section==Journal.Career) DrawCareer();
            else if(section==Journal.Rewards) DrawGrants();
            else DrawContracts();
            Text(-635,290,1270,42,journalNote??(section==Journal.Rewards?
                "Unclaimed gear stays at the Fence. Save at the garage typewriter.":
                section==Journal.Missions?"Available missions track automatically. Escape to finish a job.":"Career progress is saved at the garage typewriter."),19,Muted,Left);
        }

        void DrawContracts()
        {
            bool wall=section==Journal.Collection, milestones=section==Journal.Milestones;
            Objective Id(int i)=>wall?Trophies[i]:(Objective)(i+(milestones?6:0));
            int count=wall?4:milestones?3:6;
            for(int i=0;i<count;i++)
            {
                var entry=Contract.Get(Id(i));
                string status=Progress.Done(entry.id)?"    DONE":Progress.Open(entry.id)?"":"    LOCKED";
                JournalButton(JobRow(i),(wall?entry.reward.Replace(" trophy",""):entry.name)+status,i==jobIndex);
            }
            var job=Contract.Get(Id(jobIndex));
            bool done=Progress.Done(job.id),available=Progress.Open(job.id);
            Panel(-166,-150,793,430,Slate,10);
            var art=Resources.Load<Texture2D>("JobUI/"+job.art);
            if(art) GUI.DrawTexture(new Rect(372,-135,235,164),art,ScaleMode.ScaleToFit);
            Text(-139,-133,495,50,done?"COMPLETED":available?"AVAILABLE":"LOCKED",18,done?Mint:Yellow,Left,heavy);
            Text(-141,-91,502,72,job.name.ToUpperInvariant(),45,Paper,Left,headline);
            Wrapped(-138,-10,484,90,job.goal,23,Paper);
            int amount=facts?.Progress(job.id)??(job.id switch {
                Objective.Safes=>Progress.safes,Objective.Headshots=>Progress.heads,Objective.ThreeStores=>Progress.bestStores,_=>0});
            string statusText=done?"Complete":!available?"Complete "+Contract.Get(job.prerequisite.Value).name+" first":
                job.id==Objective.Clean&&facts?.kills>0?"Try again next raid":
                amount>=job.threshold&&!milestones?"Ready to escape":job.id==Objective.Clean?Money(amount)+" / $1,000":amount+" / "+job.threshold;
            Text(-138,78,713,44,statusText,24,Mint,Left,heavy);
            Text(-138,128,715,57,job.reward,23,Paper,Left);
            if(wall&&done&&garage) JournalButton(JournalAction,Progress.displayed.Contains(job.id)?"Take off display":"Put on display",true);
            if(!wall&&!milestones) JournalButton(JournalAction,"Thief’s Guide",true);
        }

        void DrawGrants()
        {
            if(Progress.grants.Count==0) Text(-628,-115,1200,60,"No rewards yet. Start with First Score.",29,Paper,Left);
            for(int i=0;i<Progress.grants.Count;i++)
            {
                var g=Progress.grants[i];
                int y=-151+i*105;
                bool picks=g.item==ItemDefinition.Lockpick;
                Panel(-635,y,1258,90,Slate,8);
                GUI.DrawTexture(new Rect(-606,y+6,96,76),Resources.Load<Texture2D>(picks?"JobUI/Lockpicks":"JobUI/StandardDuffle"),ScaleMode.ScaleToFit);
                Text(-479,y,394,90,picks?g.count+" lockpicks":"Standard duffle",25,Paper,Left,heavy);
                Text(-80,y,385,90,Contract.Get(g.from).name,21,Muted,Left);
                if(!g.claimed&&garage) JournalButton(GrantArea(i),"Collect",true);
                else Text(342,y,230,90,g.claimed?"Collected":"In the garage",22,Mint);
            }
            if(!garage) return;
            var grid=career.inventory.stash;
            Text(-621,209,430,57,"Stash   "+grid.Used+" / "+(grid.Width*grid.Height)+" cells",23,Mint,Left,heavy);
            if(Progress.Waiting>0) JournalButton(JournalAction,"Collect what fits",true);
            JournalButton(JournalExtra,"Open stash");
        }

        void DrawCareer()
        {
            var c=Progress;
            for(int i=0;i<3;i++) JournalButton(ArchiveRow(i),i==0?"Overview":i==1?"Wealth":"Kill history",archive==i);
            void Row(int i,string name,string value)
            {
                int y=-150+i*43;
                Text(-190,y,465,42,name,22,Paper,Left);
                Text(246,y,375,42,value,23,Mint,Right,heavy);
            }
            if(archive==0)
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
