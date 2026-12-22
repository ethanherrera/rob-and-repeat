"""Export only benchmark measurements, never the Unity log or local identifiers."""
import csv, gzip, re, sys
from collections import defaultdict
from pathlib import Path
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

source, folder = map(Path, sys.argv[1:3])
lag_ms=int(sys.argv[3])
groups = defaultdict(list)
for key, data in re.findall(r"^SWARM (.+)\n([0-9,\n]+)ENDSWARM",source.read_text(),re.M):
    n, policy, route, hz = key.split(",")
    groups[int(n),policy,route,int(hz)].extend(tuple(map(int,line.split(","))) for line in data.splitlines())
if len(groups)!=100 or any([row[0] for row in rows]!=list(range(500)) for rows in groups.values()):
    raise SystemExit("Incomplete run. Expected 100 scenarios with 500 unique ordered seeds each.")
folder.mkdir(parents=True,exist_ok=True)
summary={}
with gzip.open(folder/'trials.csv.gz','wt',newline='') as raw, (folder/'summary.csv').open('w',newline='') as report:
    trials=csv.writer(raw,lineterminator='\n')
    table=csv.writer(report,lineterminator='\n')
    keys=['cops','policy','route','hz']
    trials.writerow(keys+['seed','frames','shots','hits','alive_at_cap'])
    table.writerow(keys+['trials','p10_s','median_s','p90_s','dead_by_2s_pct','alive_at_30s','shots','hits'])
    for k,rows in sorted(groups.items()):
        for r in rows: trials.writerow(k+r)
        times=sorted(row[1]/k[3] for row in rows)
        stats=[round(times[i],2) for i in (49,249,449)]+[sum(t<=2 for t in times)/5]
        summary[k]=stats
        table.writerow([*k,len(rows),*stats,sum(r[4] for r in rows),sum(r[2] for r in rows),sum(r[3] for r in rows)])

plt.rcParams.update({'font.size':10,'axes.spines.top':False,'axes.spines.right':False,
                    'axes.spines.left':False,'axes.edgecolor':'#afbfbc','text.color':'#163538',
                    'xtick.color':'#294947','ytick.color':'#294947','axes.labelcolor':'#294947'})
colors=['#bd4931','#1a5374','#007662']
def page(name,title,subtitle):
    fig,axes=plt.subplots(1,2,figsize=(12,5.6))
    fig.subplots_adjust(left=.085,right=.97,top=.72,bottom=.22,wspace=.25)
    fig.text(.045,.9,title,fontsize=19,weight='bold')
    fig.text(.045,.835,subtitle,fontsize=11)
    for ax in axes:
        ax.grid(axis='y',alpha=.23)
        ax.set_axisbelow(True)
        ax.tick_params(length=0,pad=7)
    return fig,axes
def save(fig,name,note):
    fig.text(.045,.05,note,fontsize=9)
    fig.savefig(folder/(name+'.png'),dpi=155)
    plt.close(fig)
fig,axes=page('pressure','How much pressure does a larger squad add?',
              'Continuous exposure at 5 m   /   stationary shooters   /   500 trials per point   /   60 Hz')
sizes=[1,2,4,8,16]
for ax,idx,title in zip(axes,[1,3],['Median survival (seconds)','Deaths within two seconds (%)']):
    for policy,color,label in [('legacy',colors[0],'Independent fire'),('normal',colors[2],'Shared burst + tracking')]:
        vals=[summary[n,policy,'still',60][idx] for n in sizes]
        ax.plot(range(5),vals,'o-',lw=2.5,color=color,label=label)
        for j,v in enumerate(vals):
            if policy=='legacy' and j==0:continue
            ax.annotate(f'{v:g}',(j,v),xytext=(0,8),textcoords='offset points',ha='center',color=color)
    ax.set_xticks(range(5),sizes)
    ax.set_xlabel('Cops')
    ax.set_title(title,loc='left',weight='bold')
    ax.set_ylim(-.15 if idx==1 else -4,6.6 if idx==1 else 118)
fig.legend(*axes[0].get_legend_handles_labels(),loc='lower center',bbox_to_anchor=(.5,.077),ncol=2,frameon=False)
save(fig,'pressure','Weapon simulation only. Live Heat 3 has two cops. Larger teams share one unobstructed angle, without navigation or flanking.')
fig,axes=page('routes','What buys the player time?',
              'Two cops   /   median seconds to zero health   /   500 trials per condition   /   60 Hz')
for ax,routes,labels in [(axes[0],['still','strafe','sprint'],['Standing','Strafing','Sprinting']),
                         (axes[1],['movingCops','far','cover'],['Cops moving','12 m away','Using cover'])]:
    for i,(pol,label) in enumerate([('legacy','Independent fire'),('slot','Shared burst'),('normal','Shared burst + tracking')]):
        bars=ax.bar([j+(i-1)*.26 for j in range(3)],[summary[2,pol,r,60][1] for r in routes],width=.245,color=colors[i],label=label)
        ax.bar_label(bars,fmt='%.2f',padding=3,fontsize=9)
    ax.set_xticks(range(3),labels)
    ax.set_ylim(0,11)
fig.legend(*axes[0].get_legend_handles_labels(),loc='lower center',bbox_to_anchor=(.5,.09),ncol=3,frameon=False)
save(fig,'routes','5 m except where marked. Cover alternates two seconds exposed and two hidden. Movement follows a repeating four-meter lateral path.')
fig,axes=page('tuning','How timing changes the escape window',
              'Two stationary cops at 5 m   /   crossing at sprint speed   /   500 trials per condition   /   60 Hz')
for ax,policies,labels,title in [
    (axes[0],['short','medium' if (2,'medium','still',60) in groups else 'long','normal'],
     ['0 ms','320 ms','600 ms'] if (2,'medium','still',60) in groups else ['0 ms','600 ms','320 ms'],'Delay between bursts'),
    (axes[1],['fast','slow','normal'],['45 ms','130 ms',f'{lag_ms} ms'],'Tracking time constant')]:
    for i,(policy,label) in enumerate(zip(policies,labels)):
        times=sorted(row[1]/60 for row in groups[2,policy,'sprint',60] if not row[4])
        ax.step([0]+times+[15],[100]+[100-(j+1)/5 for j in range(len(times))]+[100-len(times)/5],
                where='post',color=colors[i],lw=2,label=label+(' selected' if i==2 else ''))
    ax.set_xlim(0,15)
    ax.set_ylim(0,105)
    ax.set_title(title,loc='left',weight='bold')
    ax.set_xlabel('Seconds exposed')
    ax.set_ylabel('Players still alive (%)')
    ax.legend(frameon=False,loc='upper right',fontsize=8)
save(fig,'tuning','One variable changes per panel. Each step represents a simulated death. Observation continues to 30 seconds in the trial files.')
