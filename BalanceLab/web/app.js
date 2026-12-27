'use strict';
const $=s=>document.querySelector(s), page=$('#page'), modal=$('dialog');
const icons={
 overview:'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',
 run:'M4 19V9m6 10V4m6 15v-6m6 6H2',history:'M3 12a9 9 0 1 0 2-6L3 9m0-5v5h5m4-2v6l4 2',
 locations:'M20 10c0 6-8 12-8 12S4 16 4 10a8 8 0 0 1 16 0M15 10a3 3 0 1 1-6 0 3 3 0 0 1 6 0',
 missions:'M5 22V3m0 1c6-5 10 5 16 0v11c-6 5-10-5-16 0',
 inventory:'M3 7l9-5 9 5v10l-9 5-9-5zM3 7l9 5 9-5m-9 5v10M8 4l9 5',
 assets:'M3 4h18v16H3zM3 17l6-7 5 5 3-3 4 4M17 8a1 1 0 1 1-2 0 1 1 0 1 1 2 0',
 trades:'M3 7h18l-5-5m5 15H3l5 5',tests:'M9 4h6v4H9zM8 5H4v17h16V5h-4M8 15l3 3 5-7',
 clock:'M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0M12 6v6l4 2',
 money:'M20 7H4a2 2 0 0 1 0-4h13v4M2 5v14a2 2 0 0 0 2 2h16V7m1 5h-6v5h6z',
 vault:'M4 3h16v18H4zM16 12a4 4 0 1 1-8 0 4 4 0 1 1 8 0M2 7h3M2 17h3M12 8v8m-4-4h8',
 escape:'M10 3H4v18h6m-1-9h13l-5-5m0 10 5-5',
 tune:'M3 6h6m4 0h8M3 18h10m4 0h4M9 3h4v6H9zM13 15h4v6h-4z',
 play:'M6 3v18l15-9z',arrow:'M4 12h16l-6-6m6 6-6 6',refresh:'M4 10a8 8 0 1 1 1 7M4 4v6h6',
 close:'M5 5l14 14M5 19 19 5',plus:'M12 4v16M4 12h16',save:'M4 3h13l4 4v14H4zM8 3v6h8V3M8 21v-8h9v8',
 book:'M4 3h16v18H4zM8 3v18m4-13h5m-5 4h5'};
const icon=k=>`<svg class="icon" viewBox="0 0 24 24" aria-hidden="true"><path d="${icons[k]}"/></svg>`;
const esc=x=>String(x??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const num=x=>x.toLocaleString('en-US'), money=x=>x==null?'—':(x<0?'−':'')+'$'+num(Math.abs(x)), time=x=>x==null?'—':(x>=60?Math.floor(x/60)+'h ':'')+(x%60||x<60?Math.round(x%60)+'m':'');
const sites={Corner:'Corner Shop',Market:'8/12 Market',Royale:'Royale Jewelry',Bank:'Royale Bank'};
const art={Corner:'ShopFront.jpg',Market:'EightTwelve.jpg',Royale:'RoyaleBrief.jpg',Bank:'Guide/BankClearing.png'};
const pic=k=>'/Assets/Resources/JobUI/'+art[k];
const names={overview:'Overview',run:'Simulator',history:'Saved runs',tests:'Playtests',locations:'Locations',missions:'Missions',inventory:'Inventory',trades:'Trades',assets:'Asset library',book:'Methodology'};
const policies={Vault:'Vault progression',Circuit:'Store circuit',Market:'Market only',Royale:'Jewelry only'};
const btn=(a,t,i='',cls='')=>`<button class="${cls}" data-do="${a}">${i?icon(i):''}${esc(t)}</button>`;
const pill=(t,c='')=>`<span class="pill ${c}">${esc(t)}</span>`;
const link=(k,t)=>`<a class="row" href="#${k}">${t}${icon('arrow')}</a>`;
const head=(t,sub,controls='')=>`<div class="line heading"><div><h1>${esc(t)}</h1><p>${esc(sub)}</p></div><div class="actions">${controls}</div></div>`;
const panel=(t,body,sub='',ctl='')=>`<div class="panel"><div class="line"><div><h2>${esc(t)}</h2>${sub?`<p>${esc(sub)}</p>`:''}</div>${ctl}</div>${body}</div>`;
const table=(headers,rows)=>`<div class="scroll"><table><thead><tr>${headers.map(h=>`<th>${esc(h)}</th>`).join('')}</tr></thead><tbody>${rows.map(r=>'<tr>'+r.map(v=>`<td>${v}</td>`).join('')+'</tr>').join('')}</tbody></table></div>`;
const stat=(i,t,v,s)=>`<div class="stat"><div class="label"><span class="badge">${icon(i)}</span>${t}</div><div class="number">${v}</div><small>${s}</small></div>`;
const bar=(p,color='')=>`<div class="track"><div style="width:${Math.max(0,Math.min(p,100))}%;background-color:${color}"></div></div>`;
const options=(obj,val)=>Object.entries(obj).map(([k,v])=>`<option value="${esc(k)}" ${k===val?'selected':''}>${esc(v)}</option>`).join('');
const input=(label,key,value,min,max,step=1)=>`<label>${label}<input type="number" name="${key}" min="${min}" max="${max}" value="${value}" step="${step}" required></label>`;
let data,run,base,screen,filter='',query='',timer,activeName='Workspace',baseName='Baseline';
const runs=()=>data.records.filter(r=>r.kind==='run'), logs=()=>data.records.filter(r=>r.kind==='raid');
async function api(path,body){
 const response=await fetch('/api/'+path,body?{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)}:{});
 const json=await response.json(); if(!response.ok)throw Error(json.error);return json;
}
function toast(msg){const t=$('#toast');t.textContent=msg;t.hidden=false;clearTimeout(timer);timer=setTimeout(()=>t.hidden=true,4000)}
function open(title,body){
 modal.innerHTML=`<div class="line"><h2>${esc(title)}</h2>${btn('close','Close','close','plain')}</div>${body}`;
 modal.showModal();
}
modal.onclose=()=>modal.replaceChildren();
function nav(){
 const counts={history:runs().length,tests:logs().length+chapters().length,inventory:data.items.length,missions:data.missions.length,assets:data.assets.length,trades:data.trades.length};
 $('nav').innerHTML=Object.entries(names).map(([k,v])=>
 ({overview:'<small>WORKSPACE</small>',locations:'<small>GAME DATA</small>',book:'<small>REFERENCE</small>'}[k]||'')+
 `<a href="#${k}" class="${screen===k?'active':''}">${icon(k)}${v}${k in counts?'<span>'+counts[k]+'</span>':''}</a>`).join('');
 $('#status').innerHTML=`<b><i class="dot"></i>Local workspace</b><p>Git ${esc(data.revision)} · ${data.assets.length} files</p>`;
 $('#crumb').innerHTML=`<span>Rob &amp; Repeat</span><span>/</span><b>${names[screen]}</b>`;
 $('#tools').innerHTML='<span id="sync" class="pill">Auto-sync on</span>'+btn('refresh','Refresh data','refresh');
}
function stats(){
 const e=run.events.at(-1),v=run.series.at(-1)[1];
 return `<div class="stats">${stat('clock','Simulated playtime',time(run.minutes[1]),'Median over '+run.config.raids+' raids')+
 stat('money','Net earnings',money(v),'Median after expenses')+
 stat('escape','Escape rate',run.escape+'%','All simulated attempts')+
 stat('vault','First vault haul',time(e.times[1]),e.reach+'% reached this point')}</div>`;
}
function graph(){
 const box=$('#graph');if(!box)return;
 const width=Math.max(260,box.clientWidth),left=52,right=17,w=width-left-right,h=186;
 const rows=run.series, baseline=base.series;
 const values=rows.flat().concat(baseline.map(v=>v[1]));
 const ceil=Math.max(1,Math.max(...values)),floor=Math.min(0,...values);
 const unit=Math.pow(10,Math.floor(Math.log10((ceil-floor)/4)));
 const step=Math.ceil((ceil-floor)/4/unit)*unit;
 const low=Math.floor(floor/step)*step,high=Math.ceil(ceil/step)*step;
 const x=i=>left+i*w/(Math.max(rows.length,baseline.length)-1), y=v=>12+h*(high-v)/(high-low);
 const pts=(a,j)=>a.map((v,i)=>x(i)+','+y(v[j]));
 let grid='';
 for(let v=low;v<=high;v+=step)grid+=`<path d="M${left} ${y(v)}h${w}" stroke="#e5eceb" stroke-dasharray="3 3"/><text x="${left-10}" y="${y(v)+4}" text-anchor="end">${Math.abs(v)>=1000?money(v/1000)+'k':money(v)}</text>`;
 const last=Math.max(rows.length,baseline.length)-1;
 for(let i=0;i<=4;i++){const j=Math.round(i*last/4);grid+=`<text x="${x(j)}" y="222" text-anchor="middle">${j}</text>`}
 box.innerHTML=`<svg viewBox="0 0 ${width} 230" role="img" aria-label="Cumulative net earnings by raid"><defs><linearGradient id="shade" x2="0" y2="1"><stop stop-color="#97e5c6" stop-opacity=".64"/><stop offset="1" stop-color="#ccf4e9" stop-opacity=".38"/></linearGradient></defs>${grid}
 <polygon points="${pts(rows,2).concat(pts(rows,0).reverse()).join(' ')}" fill="url(#shade)"/>
 <polyline points="${pts(rows,1).join(' ')}" fill="none" stroke="#098464" stroke-width="3" stroke-linejoin="round"/>
 <polyline points="${pts(baseline,1).join(' ')}" fill="none" stroke="#8d79c9" stroke-dasharray="5 5" stroke-width="2" opacity="${JSON.stringify(rows)===JSON.stringify(baseline)?0:1}"/>
 <circle cx="${x(rows.length-1)}" cy="${y(rows.at(-1)[1])}" r="5" fill="#098464" stroke="white" stroke-width="2"/>
 <path id="cross" stroke="#79938e" stroke-dasharray="3 3"/></svg><div id="tip" hidden></div>`;
 box.onpointermove=e=>{
 const i=Math.min(rows.length-1,Math.max(0,Math.round((e.clientX-box.getBoundingClientRect().left-left)*last/w)));
 $('#cross').setAttribute('d',`M${x(i)} 12v${h}`);
 const tip=$('#tip');tip.hidden=false;tip.style.left=Math.max(0,Math.min(width-184,x(i)+10))+'px';
 tip.innerHTML=`<b>Raid ${i}</b><br>Median ${money(rows[i][1])}<br>${money(rows[i][0])} – ${money(rows[i][2])}<br>Reference ${money(baseline[i]?.[1])}`;
 };
 box.onpointerleave=()=>{$('#tip').hidden=true;$('#cross').removeAttribute('d')};
}
const chapters=()=>data.records.filter(r=>r.kind==='chapter').concat(data.careers.filter(c=>!c.partial&&c.chapterSeconds>=0).map(c=>({
 chapter:c.chapter,date:c.date,outcome:'Completed',minutes:Math.round(c.chapterSeconds/60),source:c.source})));
function sameChapter(row){
 return row.chapter.length===data.targets.chapter.length&&row.chapter.every(k=>data.targets.chapter.includes(k));
}
function pacingPanel(detailed=false){
 const {chapterMinutes:target,chapter}=data.targets;
 const attempts=chapters().filter(sameChapter);
 const completed=attempts.filter(r=>r.outcome==='Completed').map(r=>r.minutes).sort((a,b)=>a-b);
 const n=completed.length,median=n?(completed[Math.floor(n/2)]+completed[Math.floor((n-1)/2)])/2:null;
 const gap=median-target;
 const scale=Math.max(target*2,...attempts.map(r=>Math.ceil(r.minutes/30)*30));
 const pct=x=>100*x/scale+'%';
 const difference=gap===0?'On target':Math.abs(gap)+' min '+(gap<0?'faster':'slower');
 const marker=(x,label,cls)=>`<span class="paceMark ${cls}" style="left:${pct(x)}" title="${esc(label)}"></span>`;
 const chart=`<div class="pace"><div><div class="eyebrow">MAIN MISSIONS</div><div class="number">${target} min <small>target</small></div>
 <p>${chapter.length} contracts from a fresh career</p></div>
 <div class="paceScale"><div class="paceLine">
 ${attempts.map(a=>marker(a.minutes,a.outcome+' · '+a.minutes+' min',a.outcome==='Completed'?'finish':'stopped')).join('')}
 ${median===null?'':marker(median,'Median '+median+' min','median')}
 <span class="goal" style="left:${pct(target)}"><b>${target} min</b></span></div>
 <div class="line"><small>0</small><small>${scale} min</small></div></div>
 <div class="paceSummary"><h3>${n?median+' min median':'Awaiting completions'}</h3><p>${n?difference+' · ':''}${n} finished, ${attempts.length-n} stopped early</p></div></div>`;
 const history=detailed&&chapters().length?table(['Logged (UTC)','Chapter','Outcome','Elapsed','vs. target',''],chapters().map(a=>[
 a.date,sameChapter(a)?'Current':'Previous',a.outcome,a.minutes+' min',sameChapter(a)&&a.outcome==='Completed'?((a.minutes>target?'+':'')+(a.minutes-target)+' min'):'—',a.source?esc(a.source):btn('delete:'+a.id,'Delete','','plain')])):'';
 return panel('Demo pacing',chart+(detailed?'<p>Green dots show finishes, gray dots show early stops. Only finishes count toward the median. Optional challenges have no time goal.</p>':'')+history,
 'Focused playtests including preparation and retries',btn('chapter','Log chapter','plus'));
}

function overview(){
 const c=run.config, routes=Object.keys(sites).sort((a,b)=>run.bench[b].minute-run.bench[a].minute);
 const different=JSON.stringify(run.series)!==JSON.stringify(base.series);
 const chart=panel('Earnings by raid',`<div class="legend"><span><i></i>Median</span><span><i class="band"></i>10th–90th percentile</span>${different?'<span><i class="base"></i>'+esc(baseName)+'</span>':''}</div><div class="plot" id="graph"></div>`,'Cumulative cash after costs',pill(c.raids+' raids','gray'));
 const locations=panel('Route profitability',routes.map((k,i)=>`<a class="route" href="#locations"><img src="${pic(k)}" alt=""><div><div class="line"><b style="color:var(--ink)">${sites[k]}</b><strong>${money(run.bench[k].minute)}</strong></div>${bar(run.bench[k].minute/Math.max(1,run.bench[routes[0]].minute)*100,i?'#8ccdb5':'#0c936e')}</div></a>`).join(''),'Expected net per minute',link('locations',''));
 const milestones=table(['Milestone','Reached','Fast · P10','Median','Slow · P90','Reference median'],run.events.map((e,i)=>[e.name,`<div class="row">${bar(e.reach)}${e.reach}%</div>`,time(e.times[0]),'<b>'+time(e.times[1])+'</b>',time(e.times[2]),time(base.events[i].times[1])]));
 return head('Career overview',policies[c.strategy]+'  /  '+num(c.careers)+' simulated careers  /  Seed '+c.seed,btn('save','Save run','save')+btn('configure','Tune simulation','tune','primary'))+
 pacingPanel()+`<div class="line" style="margin-bottom:15px"><div class="row">${pill('Simulation')}<small>${esc(activeName)} vs. ${esc(baseName)}</small></div>${run.hash!==data.live.hash?btn('rerun','Inputs changed · Run again','refresh'):run.hash!==base.hash?pill('Different model inputs','warn'):''}</div>`+
 stats()+`<div class="pair">${chart}${locations}</div>`+
 panel('Simulated milestones',milestones,'The first vault haul is one milestone. Chapter completion requires every main mission.',link('history','Compare runs'))+
 panel('What to test next',`<div class="note">${sites[routes[0]]} leads by ${money(Math.round((run.bench[routes[0]].minute-run.bench[routes[1]].minute)*10)/10)} per minute. Try both top routes with the same kit and record actual returns. The bank estimate charges one ring but excludes preparation time.</div>`,'Predictions depend on your inputs.',link('tests','Log a raid'));
}
function simulator(){
 const c=run.config;
 const field=(key,label,min,max)=>input(label,key,c[key],min,max);
 const rows=Object.entries(c.routes).map(([k,r])=>[sites[k],...['minutes','escape','cost','payout'].map((v,i)=>input('',k+'.'+v,r[v],i?0:1,[90,100,10000,300][i]))]);
 return head('Simulator','Try a different economy without changing the Unity project.',btn('defaults','Restore defaults','refresh'))+
 `<form id="simulate">${panel('Career settings',`<div class="formgrid"><label>Route policy<select name="strategy">${options(policies,c.strategy)}</select></label>${field('careers','Careers',100,3000)}${field('raids','Raids per career',5,50)}${field('seed','Random seed',0,9999999)}${field('garage','Garage minutes per raid',0,30)}${field('carry','Loot kept on escape (%)',0,100)}${field('ring','Find guaranteed ring (%)',0,100)}${field('vault','Open reserve with kit (%)',0,100)}</div><p id="policy"></p>`)}
 ${panel('Location assumptions',table(['Location','Minutes on site','Escape %','Cost per raid ($)','Loot value %'],rows),'Costs apply on failure too. Loot value scales the haul except the guaranteed ring. 100% uses current prices.')}
 <div class="line">${link('book','How estimates work')}<button class="primary">${icon('play')}Run simulation</button></div></form>`;
}
function history(){
 const entries=[{id:'base',title:'Committed baseline',run:data.baseline,date:'Repository'},...runs()];
 return head('Saved runs','Compare experiments against a fixed reference. Saved runs stay on this Mac.',btn('save','Save current run','save','primary'))+
 panel('Experiments',table(['Name','Policy','Raids','First vault','Net earnings','Actions'],entries.map(e=>[
 esc(e.title)+'<br><small>'+esc(e.date)+' · '+e.run.hash+'</small>',policies[e.run.config.strategy],e.run.config.raids,time(e.run.events.at(-1).times[1]),money(e.run.series.at(-1)[1]),
 '<div class="row">'+btn('load:'+e.id,'View')+btn('compare:'+e.id,'Use as reference')+(e.id==='base'?'':btn('delete:'+e.id,'Delete','','plain'))+'</div>'])))+
 panel('Live policy comparison',table(['Policy','Bank escape','Playtime','Median net','First haul','Vault reach'],data.policies.map(r=>[policies[r.policy],r.bank_escape_pct+'%',time(+r.median_minutes),money(+r.median_net),r.first_vault_median_minutes?time(+r.first_vault_median_minutes):'—',r.vault_reach_pct+'%'])), 'Recalculated from workspace defaults. The last two rows vary bank survival.')+
 panel('Current comparison',table(['Metric',activeName,baseName,'Change'],[['Median minutes',run.minutes[1],base.minutes[1]],['Median earnings ($)',run.series.at(-1)[1],base.series.at(-1)[1]],['Escape (%)',run.escape,base.escape],['Vault reach (%)',run.events.at(-1).reach,base.events.at(-1).reach]].map(([k,a,b])=>[k,num(a),num(b),num(Math.round((a-b)*10)/10)])),
 'Compare equal raid counts for a fair earnings test.',link('overview','View chart'))+btn('export','Export results','save');
}
function tests(){
 const rows=logs();
 return head('Playtests','Saved careers and manual observations. Include garage time when logging a chapter.',btn('log','Log a raid','plus','primary'))+
 pacingPanel(true)+careerPanel()+panel('Observed vs. simulated',table(['Location','Attempts','Escape','Model escape','Actual $/min','Model $/min'],Object.keys(sites).map(k=>{
 const a=rows.filter(e=>e.site===k),rate=a.filter(e=>e.outcome==='Escaped').length/a.length;
 return [sites[k],a.length,a.length?Math.round(rate*100)+'%':'—',run.config.routes[k].escape+'%',a.length?money(Math.round(a.reduce((s,e)=>s+e.net,0)/a.reduce((s,e)=>s+e.minutes,0)*10)/10):'—',money(run.bench[k].minute)]})),
 'All local sessions pooled. Compare equivalent loadouts and model versions.')+
 panel('Raid log',rows.length?table(['UTC','Inputs','Location','Outcome','Minutes','Net',''],rows.map(e=>[e.date,e.hash,sites[e.site],e.outcome,e.minutes,money(e.net),btn('delete:'+e.id,'Delete','','plain')])):'<div class="empty">No raids logged yet. Record a real run to check your assumptions.</div>','','');
}
function locations(){
 const study=data.studies;
 return head('Locations','Compare expected returns, cash pools and the odds of finding mission supplies.',btn('configure','Tune routes','tune','primary'))+
 '<div class="cards">'+Object.keys(sites).map(k=>{
 const b=run.bench[k],a=run.config.routes[k];
 return `<div class="routecard"><img src="${pic(k)}" alt=""><div class="caption"><div class="line"><h2>${sites[k]}</h2>${pill(money(b.minute)+'/min')}</div><p>${a.escape}% escape · ${a.minutes+run.config.garage} min per attempt</p><dl><dt>Haul</dt><dd>${money(b.haul)}</dd><dt>Net / raid</dt><dd>${money(b.net)}</dd><dt>Visits</dt><dd>${num(b.visits)}</dd></dl>${btn('pool:'+k,'Inspect loot','inventory')}</div></div>`}).join('')+'</div>'+
 panel('Shopping List',table(['Route','All items present','Median attempts','Complete by raid 3'],study.shopping.map(s=>[sites[s.site]||'Both stores',study.availability.find(a=>a.site===s.site).shopping_pct+'%',s.median,s.complete_in_three_pct+'%'])),
 (data.studySource==='live'?'Current game data':'Reference CSV')+' • 50,000 stock rolls and 5,000 careers per route at 65% escape. Independent of slider changes.')+
 panel('Cash distribution',table(['Store','Fixture','Low · P10','Median','High · P90'],study.cash.map(s=>[sites[s.site],s.source,money(+s.p10),money(+s.median),money(+s.p90)])),(data.studySource==='live'?'Current game data':'Reference CSV')+', before extraction risk.');
}
function inspectPool(k){
 const l=data.loot;
 if(k==='Bank'){
 const b=data.bank;
 const rows=[['Tellers',b.teller],['Office',b.office],['Safes',b.safes],['Vault carts',b.reserve]].map(([name,n])=>[name,n,money(n*b.cash)]);
 rows.push(['Gold bars',b.bars,money(b.bars*b.low)+'–'+money(b.bars*b.high)]);
 return open(sites[k],table(['Source','Stacks','Value'],rows)+'<p>Vault access requires reserve cutters. All bars share one appraisal.</p>');
 }
 const goods=l.Goods.sources.filter(s=>s.site===k).map(s=>[s.fixture,s.count,[...new Set(s.pool)].map(id=>itemName(id)+' '+Math.round(100*s.pool.filter(x=>x===id).length/s.pool.length)+'%').join('<br>')]);
 const slots=l[k].cases.flatMap(c=>c.slots);
 open(sites[k],table(['Fixture','Draws','Per draw'],goods)+(slots.length?'<div class="note">One premium pad always holds a diamond ring.</div>'+table(['Pool','Pads','Weights'],l.Jewelry.tables.map(t=>[t.id,slots.filter(x=>x===t.id).length,t.entries.map(e=>itemName(e.item)+' × '+e.weight).join('<br>')])):''));
}
const itemName=id=>esc(data.items.find(i=>i.id===id)?.name||id);
const tradeText=t=>t.costs.map(([id,n])=>n+' × '+itemName(id)).concat(t.cash?[money(t.cash)]:[]).join(' + ');
function trades(){
 return head('Trades','Exchange costs, mission hand-ins and alternatives from the game.')+panel('Exchange catalog',table(['Offer','Give','Receive','Type'],data.trades.map(t=>[
 esc(t.name),tradeText(t),esc(t.reward),pill(t.kind,t.kind==='Mission'?'gray':'')])))+
 panel('Competing uses',table(['Item','Base value','Used for'],data.items.flatMap(i=>{
 const uses=data.trades.filter(t=>t.costs.some(([id])=>id===i.id));return uses.length?[[esc(i.name),money(i.price),[...new Set(uses.map(t=>esc(t.name)))].join(', ')]]:[]})));
}
function collection(){
 const list=data[screen==="inventory"?"items":screen],titles={inventory:'Browse prices, stack limits, sources and trade uses.',assets:'Explore Unity files, preview models and images, and audition sounds.',missions:'Aim for '+data.targets.chapterMinutes+' minutes across the main missions. Optional challenges are open-ended.'};
 const groups=screen==='missions'?['Main missions','Optional challenges']:screen==='assets'?['Models','Images','Audio','Data']:screen==='inventory'?['Jewelry','Bags','Supplies','Goods']:[];
 const strip=groups.length?'<div class="actions" style="margin-bottom:16px">'+groups.map(k=>btn('group:'+k,k+'  '+list.filter(a=>a.group===k).length)).join('')+'</div>':'';
 return head(names[screen],titles[screen])+strip+
 `<div class="search"><input id="query" placeholder="Search ${names[screen].toLowerCase()}…" aria-label="Search"><select id="filter" aria-label="Category"><option value="">All categories</option>${[...new Set(list.map(category))].sort().map(k=>`<option>${esc(k)}</option>`).join('')}</select><select id="order" aria-label="Order"><option value="name">Name A–Z</option>${screen==='assets'?'<option value="size">Largest first</option>':screen==='inventory'?'<option value="price">Highest value</option>':'<option value="key">Catalog order</option>'}</select><small id="count"></small></div><div id="results"></div>`;
}
function category(a){return a.group||(a.requires?'Prerequisite':'Open at start')}
const bytes=x=>x>=1048576?(x/1048576).toFixed(1)+' MB':Math.ceil(x/1024)+' KB';
function results(){
 const list=data[screen==="inventory"?"items":screen],order=$('#order').value;
 let rows=list.filter(a=>(!filter||category(a)===filter)&&Object.values(a).join(' ').toLowerCase().includes(query.toLowerCase()));
 if(order!=='key')rows.sort((a,b)=>order==='name'?a.name.localeCompare(b.name):(b[order]||0)-(a[order]||0));
 document.querySelectorAll('[data-do^="group:"]').forEach(b=>b.classList.toggle('selected',b.dataset.do==='group:'+filter));
 $('#count').textContent=rows.length+' of '+list.length;
 $('#results').className='grid';
 $('#results').innerHTML=rows.map(a=>{
 const sub=a.path?a.type+' · '+bytes(a.size)+(a.route?' · '+a.route:''):a.key?(a.requires?'After '+missionName(a.requires):'Open at start'):a.group+(a.price!=null?' · '+money(a.price):'');
 const visual=a.art?`<img loading="lazy" src="${esc(a.art)}" alt="" class="${a.group==='Images'?'cover':''}">`:a.audio?`<span class="badge">${icon('play')} &nbsp; ${a.seconds??'—'} s</span>`:pill(a.type,'gray');
 return `<button class="tile" data-do="detail:${list.indexOf(a)}"><div class="art">${visual}</div><div class="caption"><b>${esc(a.name)}</b><small class="truncate">${esc(sub)}</small></div></button>`;
 }).join('')||'<p>No matches</p>';
}
const missionName=id=>data.missions.find(m=>m.key===id)?.name||id;
function detail(i){
 const a=data[screen==="inventory"?"items":screen][i],v={...a};delete v.art;delete v.audio;delete v.name;
 if(a.price!=null)v.price=money(a.price);
 if(a.size)v.size=bytes(a.size);
 if(a.key){
 v.requires=missionName(a.requires)||'None';
 v.unlocks=data.missions.filter(m=>m.requires===a.key).map(m=>m.name).join(', ')||'—';
 }
 if(a.id)v.trades=data.trades.filter(t=>t.costs.some(([id])=>id===a.id)).map(t=>t.name).join(', ')||'—';
 open(a.name,(a.art?`<div class="detailart"><img src="${esc(a.art)}" alt=""></div>`:'')+(a.audio?`<audio controls autoplay src="${esc(a.audio)}"></audio>`:'')+
 (a.type==='FBX'&&!a.art?'<p>Generate missing previews with <code>make lab-models</code>.</p>':'')+
 '<dl>'+Object.entries(v).map(([k,val])=>`<dt>${esc(k)}</dt><dd>${esc(val??'—')}</dd>`).join('')+'</dl>'+
 (a.art?`<a href="${esc(a.art)}" target="_blank" rel="noopener">Open full image ↗</a>`:''));
 if(modal.querySelector('audio'))modal.querySelector('audio').volume=.25;
}
const descriptions={Vault:'Escape Corner, then Market. Search Royale for a ring, trade it for cutters and attempt the bank. Repeat the last two steps.',Circuit:'Rotate Corner, Market, Royale and Bank. Without a kit the bank only pays out its public and office loot.',Market:'Spend every raid at 8/12 Market.',Royale:'Spend every raid at Royale and sell every recovered ring.'};
function book(){
 return head('Methodology','What the numbers mean and how to interpret them.')+[
 ['Estimated playtime','A career lasts the chosen number of raids. Each attempt costs the full location time plus a garage visit. Milestone times measure only players reaching that milestone. A dash means nobody reached it. The vault attempt time is measured at the end of the bank visit before garage time.'],
 ['Route policy',descriptions[run.config.strategy]],
 ['Cash model','Each store draws from the live loot pools. The kept share approximates what fits and is found. A separate roll covers finding the guaranteed ring. On extraction, goods are sold with a rolled fence rate. Every attempt pays its configured expense, even below zero. Net earnings exclude unsold gear.'],
 ['Bank access','A ring is exchanged after a successful Royale search. The next bank visit spends that kit. Escape and opening the reserve are independent. The standalone route comparison charges the ring at base value and omits the time to obtain it. The career chart pays through the actual preceding raid instead.'],
 ['Reading uncertainty','The shaded band shows the middle 80% of simulated balances at each raid. It describes variation under your assumptions. Actual player behavior, inventory packing, combat, multiple stops, mission rewards and progression gates are outside this cash model.'],
 ['Data and privacy','The workspace refreshes automatically. Saved results stay frozen. Finish editing a scenario to apply pending changes. The baseline comes from Git. Saved runs and manually logged raids stay in local SQLite. Local career slots are read only. Imported summaries stay on this computer until forgotten. See BalanceLab/README.md for the experiment protocol.']
 ].map(([t,s])=>panel(t,'<p>'+esc(s)+'</p>')).join('');
}
function render(){
 editing=false;
 screen=location.hash.slice(1);if(!Object.hasOwn(names,screen))screen='overview';
 if(modal.open)modal.close();filter=query='';nav();indicator(data);
 page.innerHTML=({overview,run:simulator,history,tests,locations,trades,book}[screen]||collection)();
 if($('#results')){
 $('#query').oninput=e=>{query=e.target.value;results()};
 $('#filter').onchange=e=>{filter=e.target.value;results()};
 $('#order').onchange=results;results();
 }
 if($('#simulate')){
 const select=$('[name=strategy]');select.onchange=()=>$('#policy').textContent=descriptions[select.value];select.onchange();
 }
 graph();window.scrollTo(0,0);
}
let following='workspace',baselinePinned=false,syncing=false,editing=false;
function indicator(state,message){
 const label=message||(state.failed.length?'Check '+state.failed.join(', '):state.updating?'Updating '+state.updating+'…':'Auto-sync on');
 const el=$('#sync');
 if(el){
  el.textContent=label;
  el.className='pill '+(message||state.failed.length?'warn':'');
  el.title=state.failed.length?'Check BalanceLab/.local logs. Retry with Refresh data.':'Checks workspace changes every 4 seconds';
 }
}
async function refresh(manual=false){
 if(syncing)return;
 syncing=true;
 try{
  const prev=data,initialRun=run;
  const state=prev&&!manual?await api('state'):null;
  if(prev&&state?.version===prev.version&&String(state.saveVersion)===String(prev.saveVersion)){indicator(state);return}
  if(prev&&(modal.open||editing||document.querySelector('button:disabled'))){
   indicator(state||prev,'Update pending');
   return;
  }
  const next=await api(manual?'data?retry=1':'data');
  let candidate=run;
  if(following==='workspace')candidate=next.live;
  else if(following==='experiment'&&run.hash!==next.live.hash)candidate=await api('run',run.config);
  if(prev&&(modal.open||editing||document.querySelector('button:disabled'))){indicator(next,'Update pending');return}
  if(prev&&initialRun!==run)return;
  const scroll=window.scrollY,oldQuery=query,oldFilter=filter,order=$('#order')?.value;
  const focus=document.activeElement.id,caret=$('#query')?.selectionStart;
  data=next;run=candidate;
  if(!baselinePinned)base=data.baseline;
  render();
  if(prev){
   if($('#results')){
    $('#query').value=query=oldQuery;
    $('#filter').value=oldFilter;filter=$('#filter').value;
    if(order)$('#order').value=order;
    results();
    if(focus==='query'){$('#query').focus();$('#query').setSelectionRange(caret,caret)}
   }
   window.scrollTo(0,scroll);
   if(manual)toast('Workspace updated');
  }
  indicator(next);
 }catch(err){
  if(!data)page.textContent='Waiting for game data. '+err.message;
  else {indicator(data,'Retrying sync');$('#sync').title=err.message}
 }finally{syncing=false}
}
document.addEventListener('input',e=>{if(e.target.closest('#simulate'))editing=true});
setInterval(()=>{if(!document.hidden)refresh()},4000);
document.addEventListener('visibilitychange',()=>{if(!document.hidden)refresh()});
function navigate(dest){if(location.hash==='#'+dest)render();else location.hash=dest}
document.addEventListener('click',async e=>{
 const button=e.target.closest('[data-do]');if(!button)return;
 const [a,id]=button.dataset.do.split(':');
 try{
 if(a==='rerun'){run=await api('run',run.config);following='experiment';activeName='Experiment';render()}
 if(a==='configure')navigate('run');
 if(a==='close')modal.close();
 if(a==='group'){$('#filter').value=filter===id?'':id;$('#filter').dispatchEvent(new Event('change'))}
 if(a==='detail')detail(+id);
 if(a==='pool')inspectPool(id);
 if(a==='refresh')await refresh(true);
 if(a==='defaults'){following='workspace';run=data.live;activeName='Workspace';render()}
 if(a==='save')open('Save experiment',`<form id="save"><label>Run name<input required maxlength="60" name="title" value="${esc(policies[run.config.strategy])} · ${run.config.raids} raids"></label><br><button class="primary">Save to this Mac</button></form>`);
 if(a==='chapter')open('Log a focused chapter run',`<form id="chapter"><p>Start from a fresh career. Count garage prep and retries. Finish when all ${data.targets.chapter.length} main missions are complete. Exclude breaks and optional play.</p><div class="formgrid"><label>Outcome<select name="outcome"><option>Completed</option><option>Stopped early</option></select></label>${input('Total minutes','minutes','',1,10080)}</div><button class="primary">Record chapter</button></form>`);
 if(a==='log')open('Log a playtest',`<form id="log"><div class="formgrid"><label>Location<select name="site">${options(sites)}</select></label><label>Outcome<select name="outcome">${['Escaped','Killed','Arrested','Abandoned'].map(x=>'<option>'+x+'</option>').join('')}</select></label>${input('Minutes','minutes','',0.1,600,.1)}${input('Net earnings ($)','net','',-10000000,10000000)}</div><p>Use one location per run. Include lost supplies in net earnings.</p><br><button class="primary">Record raid</button></form>`);
 if(a==='delete'&&confirm('Delete this local record?')){const old=runs().find(r=>r.id===+id);data.records=await api('delete',{id});if(old?.title===activeName)activeName='Experiment';if(old?.title===baseName){baselinePinned=false;base=data.baseline;baseName='Baseline'}render()}
 if(a==='load'||a==='compare'){
 const entry=id==='base'?{run:data.baseline,title:'Baseline'}:runs().find(r=>r.id===+id);
 if(a==='load'){following='saved';run=entry.run;activeName=entry.title}else{baselinePinned=true;base=entry.run;baseName=entry.title}
 navigate('overview');
 }
 if(a==='export'){
 const url=URL.createObjectURL(new Blob([JSON.stringify({run,reference:base},null,2)],{type:'application/json'}));
 const a=document.createElement('a');a.href=url;a.download='balance-comparison.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),5000);
 }
 }catch(err){toast(err.message)}
});
document.addEventListener('submit',async e=>{
 e.preventDefault();const form=e.target, fields=Object.fromEntries(new FormData(form));
 const button=form.querySelector('button');button.disabled=true;
 try{
 if(form.id==='simulate'){
 const c=structuredClone(run.config);
 for(const [key,value] of Object.entries(fields)){
 const [s,k]=key.split('.');if(k)c.routes[s][k]=+value;else c[s]=s==='strategy'?value:+value;
 }
 run=await api('run',c);following='experiment';activeName='Experiment';navigate('overview');
 }else{
 if(form.id==='save')Object.assign(fields,{config:run.config,hash:run.hash});
 data.records=await api(form.id,fields);modal.close();
 if(form.id==='save'){following='saved';activeName=fields.title;navigate('history')}else render();
 toast('Saved locally');
 }
 }catch(err){if(modal.open)modal.close();toast(err.message)}finally{button.disabled=false}
});
window.addEventListener('resize',graph);
window.addEventListener('hashchange',()=>{if(data)render()});
refresh().catch(err=>page.textContent=err.message);

function careerPanel(){
 const saves=data.careers;
 const duration=s=>Math.floor(s/60)+'m '+Math.floor(s%60)+'s';
 const overview=table(['Career','Saved (UTC)','Active','Garage','Raids','Inventory','Shopping','Planning','Escapes','Chapter',''],saves.map(c=>[
 esc(c.source),esc(c.date),duration(c.garageSeconds+c.raidSeconds),duration(c.garageSeconds),duration(c.raidSeconds),duration(c.inventorySeconds),duration(c.shoppingSeconds),duration(c.planningSeconds),c.escapes+' / '+c.raids,c.partial?'Partial history':c.chapterSeconds<0?'In progress':duration(c.chapterSeconds),
 c.id?`<button class="plain" data-forget="${esc(c.id)}">Forget import</button>`:'']));
 const drop=`<div id="careerDrop" class="line" style="border:1px dashed var(--muted);padding:16px;margin:12px 0">
 <span>Drop a career JSON here or choose a file. Only summaries stay on this Mac.</span>
 <input aria-label="Import careers" type="file" id="careerFiles" accept=".json" multiple></div>`;
 const header=panel('Saved careers',drop+(saves.length?overview:''),'Local slots refresh after a typewriter save. Each career counts once. Menu times are included in active time.');
 if(!saves.length)return header;
 const missions=data.missions.map(m=>{
 const rows=saves.filter(c=>!c.partial).flatMap(c=>c.missions.filter(r=>r.key===m.key));
 const done=rows.filter(r=>r.completed>=0);
 const mean=fn=>done.length?duration(done.reduce((v,r)=>v+fn(r),0)/done.length):'—';
 return [esc(m.name),rows.length,done.length,mean(r=>r.completed-r.unlocked),mean(r=>r.completed),done.length?(done.reduce((v,r)=>v+r.lastRaid-r.firstRaid,0)/done.length).toFixed(1):'—'];
 });
 const raids=saves.flatMap((c,i)=>c.raidsHistory.slice().reverse().map(r=>[i+1,'#'+r.number,esc(r.outcome),duration(r.seconds),({airport:'Kitefin Cay',hotel:'Maravelle',train:'Copperlark',ship:'Sundog',museum:'Vesper'})[r.destination]||['Corner','Market','Royale','Bank'].filter((_,j)=>r.visited&(1<<j)).join(', ')||'—',duration(r.heatSeconds),money(r.cash+r.jewelry),r.goods,r.hits+' / '+r.attacks,r.kills,r.damage,r.locks,r.safes]));
 const totals=new Map(),cells=new Map();
 for(const c of saves){
  for(const m of c.metrics){
   const t=totals.get(m.key)||{count:0,seconds:0,value:0};
   for(const k of Object.keys(t))t[k]+=m[k];
   totals.set(m.key,t);
  }
  for(const p of c.cells){
   const k=p.x+','+p.z;
   cells.set(k,{...p,seconds:p.seconds+(cells.get(k)?.seconds||0)});
  }
 }
 const points=[...cells.values()];
 let map='';
 if(points.length){
  let left=Infinity,right=-Infinity,top=-Infinity,bottom=Infinity,max=0;
  for(const p of points){left=Math.min(left,p.x);right=Math.max(right,p.x);top=Math.max(top,p.z);bottom=Math.min(bottom,p.z);max=Math.max(max,p.seconds)}
  map=`<svg width="100%" height="280" viewBox="${left} ${-top} ${right-left+1} ${top-bottom+1}">${points.map(p=>`<rect x="${p.x}" y="${-p.z}" width=".96" height=".96" fill="#50c49c" opacity="${.12+.88*Math.sqrt(p.seconds/(max||1))}"><title>${duration(p.seconds)} at ${5*p.x}, ${5*p.z}</title></rect>`).join('')}</svg>`;
 }
 const details=(name,body)=>`<details style="margin:18px 0"><summary style="cursor:pointer">${name}</summary>${body}</details>`;
 return header+panel('Career breakdown',
 details('Mission pacing',table(['Mission','Unlocked','Finished','Avg. since unlock','Avg. career time','Avg. raids since unlock'],missions))+
 details('Recent robberies',table(['Career','Raid','Result','Active','Visited','Heat','Secured','Goods','Hits / attacks','Kills','Damage taken','Locks','Safes'],raids))+
 details('Economy and outcomes',table(['Career','Cash picked up','Cash out','Jewelry out','Sales','Spent','Peak worth','Deaths','Arrests','Abandoned','Kills','Headshots'],saves.map((c,i)=>[i+1,...[c.pickedUp,c.extracted,c.jewels,c.sales,c.spent,c.peak].map(money),c.deaths,c.arrests,c.abandons,c.kills,c.heads])))+
 details('Actions and locations',table(['Action','Count','Time','Value, hits or headshots'],[...totals].sort().map(([key,m])=>[esc(key),m.count,duration(m.seconds),m.value])))+
 (map?details('Time by district cell',map+'<p>Each square covers five metres. Brighter cells mean more active time.</p>'):''),
 'Career numbers follow the table above. Mission averages use completed timings from fresh careers. Each career retains its last 100 raids.');
}
async function importCareers(files){
 let count=0;
 for(const file of files){
  try{
   if(file.size>8388608)throw Error();
   data.careers=await api('import',JSON.parse(await file.text()));
   count++;
  }catch{}
 }
 render();
 toast(count+' of '+files.length+' saves read. The latest snapshot per career is shown.');
}
page.addEventListener('change',e=>{if(e.target.id==='careerFiles')importCareers([...e.target.files])});
for(const name of ['dragover','drop'])page.addEventListener(name,e=>{
 if(!e.target.closest('#careerDrop'))return;
 e.preventDefault();
 if(name==='drop')importCareers([...e.dataTransfer.files]);
});
page.addEventListener('click',async e=>{
 if(!e.target.dataset.forget)return;
 try{data.careers=await api('forget',{id:e.target.dataset.forget});render()}catch(err){toast(err.message)}
});
