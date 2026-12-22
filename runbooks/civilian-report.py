"""Export only game measurements from the isolated Play Mode benchmark."""
import csv
import statistics as stats
import sys
from pathlib import Path
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

source, dest = map(Path, sys.argv[1:3])
dest.mkdir(exist_ok=True, parents=True)
fields="job scenario seed actor moved dial shelter activity report_frame role persona eventual_frame disposition".split()
def extract(log):
    if log.suffix==".csv":
        with log.open() as f:
            return list(csv.DictReader(f))
    rows=[]
    traits={}
    with log.open() as lines:
        for line in lines:
            if line.startswith("CIVTRAIT "):
                *who,trait=line.strip()[9:].split(",")
                traits[tuple(who)]=trait
            if line.startswith("CIVSIM "):
                parts=line.strip()[7:].split(",")
                assert len(parts) in (9,12)
                rows.append(dict(zip(fields,parts)))
    if traits:
        assert len(traits)==len(rows)
        for row in rows:
            row["disposition"]=traits[tuple(row[k] for k in fields[:4])]
    return rows

def save(name,rows,columns):
    with (dest/name).open("w",newline="") as f:
        w=csv.DictWriter(f,fieldnames=columns,lineterminator="\n")
        w.writeheader()
        w.writerows(rows)

current=extract(source)
if len(sys.argv)>3:
    base=extract(Path(sys.argv[3]))
    if Path(sys.argv[3]).suffix!=".csv":
        save("baseline.csv",base,list(base[0]))
else:
    with Path("Docs/Research/AI/CivilianTrials/baseline.csv").open() as f:
        base=list(csv.DictReader(f))

def key(row):
    return tuple(row[k] for k in fields[:4])

def validate(rows):
    seeds={r["seed"] for r in rows}
    expected={(job,scene,seed,str(i)) for job,n in [("Corner",3),("Market",4),("Royale",5)]
              for scene in ("clear","guard","orders") for seed in seeds for i in range(n)}
    assert seeds and expected==set(map(key,rows)) and len(expected)==len(rows),"Incomplete or duplicate runs"

validate(current)
validate(base)
save("trials.csv",current,fields)
keys=set(map(key,base))
matched=[r for r in current if key(r) in keys]
assert len(matched)==len(base)
def pct(rows,field):
    return round(100*sum(int(r[field]) for r in rows)/len(rows),1)

summary=[]
for group,rows in [("before",base),("matched",matched),("all",current)]:
    for scene in ("clear","guard","orders"):
        subset=[r for r in rows if r["scenario"]==scene]
        runs=[r for r in subset if r["actor"]=="0"]
        frames=[int(r.get("eventual_frame",r["report_frame"])) for r in runs]
        times=[f/20 for f in frames if f>0]
        summary.append(dict(group=group,scenario=scene,runs=len(runs),people=len(subset),
            moved_pct=pct(subset,"moved"),dial_pct=pct(subset,"dial"),shelter_pct=pct(subset,"shelter"),
            exited=sum(r["activity"]=="Gone" for r in subset),
            surrendered=sum(r["activity"]=="Surrendered" for r in subset),
            reports14=sum(int(r["report_frame"])>0 for r in runs),
            median_seconds=round(stats.median(times),2) if times else "",latest_seconds=max(times,default="")))
save("summary.csv",summary,list(summary[0]))
fig,axes=plt.subplots(1,2,figsize=(11.8,4.35),layout="constrained")
colors=["#8c9bab","#137b71"]
for ax in axes:
    ax.spines[:].set_visible(False)
    ax.set_xlim(0,112)
    ax.set_xticks([])
    ax.tick_params(length=0,pad=7)
    ax.invert_yaxis()
for panel,(label,groups) in enumerate([("Same seeds · open and guarded doors",[base,matched]),
                                      ("Runner outcomes · all seeds",["clear","guard"])]):
    ax=axes[panel]
    ax.set_title(label,loc="left",pad=15,weight="bold",fontsize=12)
    for j,group in enumerate(groups):
        if panel==0:
            rows=[r for r in group if r["scenario"]!="orders"]
            labels=["Moved by 5s","Started a call","Took shelter"]
            values=[pct(rows,k) for k in ("moved","dial","shelter")]
            legend=["Before","Current"][j]
        else:
            rows=[r for r in current if r["scenario"]==group and r["role"]=="Shopper" and r["persona"]=="Runner"]
            labels=["Left the map","Started a call","Took shelter"]
            values=[100*sum(r["activity"]=="Gone" for r in rows)/len(rows),pct(rows,"dial"),pct(rows,"shelter")]
            legend=["Clear","Guarded"][j]+f" (n={len(rows)})"
        y=[i+(j-.5)*.34 for i in range(3)]
        ax.barh(y,values,height=.28,color=colors[j],label=legend)
        for pos,value in zip(y,values):
            ax.text(value+1.5,pos,f"{value:.0f}%",va="center",fontsize=9)
    ax.set_yticks(range(3),labels)
    ax.legend(loc="upper left",bbox_to_anchor=(0,0),ncol=2,frameon=False)
fig.savefig(dest/"behavior.png",dpi=155)
