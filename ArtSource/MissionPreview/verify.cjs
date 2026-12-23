const {chromium}=require('playwright'),path=require('path'),assert=require('node:assert/strict')
const out=path.resolve(__dirname,'../../Builds/Previews/Missions')
;(async()=>{
const b=await chromium.launch({executablePath:process.env.CHROME,headless:true})
try{
const p=await b.newPage({viewport:{width:1440,height:860}}),errors=[]
p.on('pageerror',e=>{console.log(e.message);errors.push(e.message)})
await p.goto('file://'+out+'/Preview.html')
await p.evaluate(()=>document.fonts.ready)
const click=async name=>p.getByRole('button',{name,exact:true}).first().click({timeout:2500}),nav=i=>p.selectOption('select',String(i))
let shot=async n=>{await p.evaluate(()=>Promise.all([...document.images].map(im=>im.decode())));await p.locator('#stage').screenshot({path:out+'/'+n+'.png'});const overflow=await p.evaluate(()=>[...document.querySelectorAll('#stage button,#stage .case,#stage .detail,#stage .panel')].filter(e=>e.scrollHeight>e.clientHeight+2||e.getBoundingClientRect().bottom>861).map(e=>e.innerText.slice(0,30)));if(overflow.length)errors.push([n,overflow])}
await shot('Missions');await click('Pin mission');await click('Try Double Dip');await shot('HUD');await click('Guide');await shot('Guide');await click('Back');await click('Loot second store');await shot('Ready');await click('Escape');await shot('Receipt')
await p.keyboard.press('Enter');await click('Fence');await shot('Rewards');await click('Collect what fits');await click('Typewriter');await click('Save career');await shot('Save');await click('Reload saved snapshot')
assert.equal(await p.evaluate(()=>wait()),1)
await click('Open stash');await shot('Stash');await click('Move duffle to backpack');await click('Back to rewards');await click('Collect');assert.equal(await p.evaluate(()=>wait()),0);await shot('Collected')
await nav(12);await click('Reload saved snapshot');assert.equal(await p.evaluate(()=>wait()),1)
await click('Open stash');await click('Move duffle to backpack');await click('Back to rewards');await click('Collect what fits')
await nav(12);await click('Save career');await click('Reload saved snapshot')
assert.deepEqual(await p.evaluate(()=>[wait(),s.bag,s.picks,s.moved]),[0,true,true,true])
assert.equal(await p.getByRole('button',{name:'Collect',exact:true}).count(),0)
await click('Reset demo');await nav(4);await shot('Failure');assert.equal(await p.evaluate(()=>wait()),0)
for(let [i,n] of [[7,'Career'],[8,'Wealth'],[9,'Milestones'],[10,'Garage'],[11,'Collection'],[13,'Sell'],[14,'Ledger']]){await nav(i);await shot(n)}
await nav(11);await click('Put on display');await shot('Displayed')
await click('Take off display');assert.equal(await p.evaluate(()=>s.mounted),false)
await nav(0);for(let i=0;i<6;i++){await p.locator('.list button').nth(i).click();if(i===2)await shot('Paperwork');if(i===4)await shot('Locked')}
await p.setViewportSize({width:1100,height:700});await nav(5);await shot('Small');assert.deepEqual(errors,[]);console.log('passed')
}finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
