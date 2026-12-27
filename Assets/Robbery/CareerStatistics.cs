using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // Times are cumulative active seconds. Menu times are subsets of garage or raid time.
    [Serializable] internal sealed class CareerStatistics
    {
        [Serializable] internal sealed class Mission
        {
            public string key;
            public double unlocked,completed=-1;
            public int firstRaid,lastRaid;
        }
        [Serializable] internal sealed class Raid
        {
            public int number,kills,heads,locks,safes,cash,jewelry,goods,stores,damage,attacks,hits;
            public string outcome;
            // Absent in older histories. Their visited bits describe San Rosario sites.
            public string destination;
            public double seconds,heatSeconds,ended;
            public bool alerted;
            public int visited;
        }
        [Serializable] internal sealed class Metric
        {
            public string key;
            public long count,value;
            public double seconds;
        }
        [Serializable] internal struct Entry
        {
            public string key;
            public double seconds;
            public int value,raid;
        }
        [Serializable] internal sealed class Cell
        {
            public int x,z;
            public double seconds;
        }
        public int schema=1;
        public bool partialHistory;
        public double garageSeconds,raidSeconds,inventorySeconds,shoppingSeconds,planningSeconds,chapterSeconds=-1;
        public string[] chapter=Array.ConvertAll(MissionCareer.Chapter,id=>id.ToString());
        public List<Mission> missions=new();
        public List<Raid> robberies=new();
        public List<Metric> metrics=new();
        public List<Entry> events=new();
        public List<Cell> cells=new();
        internal double Total=>garageSeconds+raidSeconds;
        [NonSerialized] Dictionary<string,Metric> index;
        [NonSerialized] Dictionary<(int,int),Cell> grid;
        [NonSerialized] internal Raid current;
        [NonSerialized] int location=-2;
        [NonSerialized] bool pursued;

        internal Metric Counter(string key)
        {
            if(index==null)
            {
                index=new();
                foreach(var row in metrics) index[row.key]=row;
            }
            if(index.TryGetValue(key,out var result)) return result;
            result=new Metric{key=key};
            if(metrics.Count<512) { metrics.Add(result); index.Add(key,result); }
            return result;
        }
        internal void Record(string key,int value=0)
        {
            var row=Counter(key);
            row.count++;
            row.value+=value;
            if(events.Count==1000) events.RemoveAt(0);
            events.Add(new Entry{key=key,value=value,seconds=Total,raid=current?.number??0});
        }
        internal void Sync(MissionCareer career)
        {
            foreach(var job in Contract.All)
            {
                if(!career.Open(job.id) && !career.Done(job.id)) continue;
                string key=job.id.ToString();
                if(missions.Exists(m=>m.key==key)) continue;
                missions.Add(new Mission{key=key,unlocked=Total,firstRaid=career.raids});
            }
        }
        internal void Award(MissionCareer career,Objective id)
        {
            Sync(career);
            var row=missions.Find(m=>m.key==id.ToString());
            row.completed=Total;
            row.lastRaid=career.raids;
            Record("mission."+row.key);
            if(career.ChapterComplete && chapterSeconds<0 && !partialHistory) chapterSeconds=Total;
        }
        internal void Begin(int number)
        {
            current=new Raid{number=number};
            location=-2;
            pursued=false;
        }
        static readonly string[] Sites={"street","corner","market","royale","bank"};
        internal void Tick(double dt,bool home,int site,Vector3 point,bool heat)
        {
            if(home) { garageSeconds+=dt; return; }
            if(current==null) return;
            raidSeconds+=dt;
            current.seconds+=dt;
            if(heat!=pursued)
            {
                pursued=heat;
                Record(heat?"heat.start":"heat.clear");
            }
            if(heat)
            {
                current.heatSeconds+=dt;
                Counter("heat").seconds+=dt;
            }
            if (!string.IsNullOrEmpty(current.destination))
            {
                // The district coordinate grid is specific to San Rosario.
                var id=current.destination;
                if (site!=location) { location=site; Record("enter."+id); }
                Counter(id).seconds+=dt;
                return;
            }
            if(site!=location)
            {
                location=site;
                Record("enter."+Sites[site+1]);
                if(site>=0) current.visited|=1<<site;
            }
            Counter(Sites[site+1]).seconds+=dt;
            if(grid==null)
            {
                grid=new();
                foreach(var c in cells) grid[(c.x,c.z)]=c;
            }
            var pos=(Mathf.FloorToInt(point.x/5),Mathf.FloorToInt(point.z/5));
            if(!grid.TryGetValue(pos,out var cell))
            {
                if(cells.Count>=4096) return;
                cell=new Cell{x=pos.Item1,z=pos.Item2};
                grid.Add(pos,cell);
                cells.Add(cell);
            }
            cell.seconds+=dt;
        }
        internal void Finish(RaidFacts facts,JobOutcome result,int safes)
        {
            if(current==null) return;
            var r=current;
            r.outcome=result.ToString();
            r.ended=Total;
            r.kills=facts.kills; r.heads=facts.heads; r.locks=facts.locks; r.safes=safes;
            r.alerted=facts.heat || r.heatSeconds>0;
            if(result==JobOutcome.Escaped)
            {
                r.cash=facts.cash; r.jewelry=facts.jewelry; r.goods=facts.goods; r.stores=facts.Stores;
            }
            Record("raid."+r.outcome,r.cash+r.jewelry);
            if(robberies.Count==100) robberies.RemoveAt(0);
            robberies.Add(r);
            current=null;
        }
        static bool TimeOK(double n)=>n>=0 && n<1e12;
        static bool Key(string k)=>!string.IsNullOrEmpty(k)&&k.Length<=128;
        internal bool Valid()
        {
            if(schema!=1 || !TimeOK(garageSeconds)||!TimeOK(raidSeconds)||!TimeOK(inventorySeconds)||
                !TimeOK(shoppingSeconds)||!TimeOK(planningSeconds)||inventorySeconds+shoppingSeconds+planningSeconds>Total+.001||
                !(chapterSeconds==-1||TimeOK(chapterSeconds)&&chapterSeconds<=Total)||
                chapter==null||chapter.Length>128||!Array.TrueForAll(chapter,Key)||
                missions==null||missions.Count>128||robberies==null||robberies.Count>100||
                metrics==null||metrics.Count>512||events==null||events.Count>1000||cells==null||cells.Count>4096) return false;
            var keys=new HashSet<string>();
            foreach(var m in missions)
                if(m==null||!Key(m.key)||!keys.Add(m.key)||!TimeOK(m.unlocked)||m.unlocked>Total||
                    !(m.completed==-1||m.completed>=m.unlocked&&m.completed<=Total)||m.firstRaid<0||m.lastRaid<0) return false;
            keys.Clear();
            foreach(var m in metrics)
                if(m==null||!Key(m.key)||!keys.Add(m.key)||m.count<0||!TimeOK(m.seconds)) return false;
            foreach(var e in events) if(!Key(e.key)||!TimeOK(e.seconds)||e.seconds>Total||e.raid<0)return false;
            foreach(var c in cells) if(c==null||!TimeOK(c.seconds))return false;
            int last=0;
            foreach(var r in robberies)
            {
                if(r==null||r.number<=last||!TimeOK(r.seconds)||!TimeOK(r.ended)||r.ended>Total||
                    !TimeOK(r.heatSeconds)||r.heatSeconds>r.seconds||r.outcome is not ("Escaped" or "Died" or "Busted" or "Abandoned")||
                    r.kills<0||r.heads<0||r.heads>r.kills||r.locks<0||r.safes<0||r.cash<0||r.jewelry<0||
                    r.goods<0||r.stores<0||r.damage<0||r.attacks<0||r.hits<0||r.hits>r.attacks||r.visited is <0 or >15) return false;
                if (!string.IsNullOrEmpty(r.destination) &&
                    !Array.Exists(AlphaLevel.Maps,m=>m.id==r.destination)) return false;
                last=r.number;
            }
            return true;
        }
    }
}
