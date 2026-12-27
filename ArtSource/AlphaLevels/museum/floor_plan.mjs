// Typeset the orthographic Blender plate. Anchors, clear openings and points use metres.
import { readFileSync, writeFileSync, renameSync } from 'node:fs'
import { dirname, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import { execFileSync } from 'node:child_process'
import { strict as assert } from 'node:assert'

const here = dirname(fileURLToPath(import.meta.url))
const root = resolve(here, '../../..')
const work = resolve(here, '.work')
const survey = JSON.parse(readFileSync(resolve(work, 'survey.json')))
const layout = JSON.parse(readFileSync(resolve(root, 'Assets/Resources/AlphaLevels/museum/Layout.json')))
const plate = readFileSync(resolve(work, 'plate.jpg')).toString('base64')
const path = resolve(root, 'ArtSource/FloorPlans/AlphaMuseum.png')

const ink = '#081d25', paper = '#f8eed6', gold = '#ffd37e', jade = '#7df0d0'
const pearl = '#b9d3d8', grey = '#8caeb6', line = '#31535a', blue = '#9bd5ff'
const width = 3104, height = 1944, left = 40, top = 158, unit = 36
const [xmin, ymin, xmax, ymax] = survey.frame
const project = ([x, y]) => [left + (x - xmin)*unit, top + (ymax - y)*unit]
const xml = str => String(str).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;')
const id = i => String(i+1).padStart(2,'0')
const body = []
const add = value => body.push(value)
const segment = (x1, y1, x2, y2, color, weight=2) =>
  add(`<path d="M ${x1} ${y1} L ${x2} ${y2}" stroke="${color}" stroke-width="${weight}"/>`)
const text = (str,x,y,size,color=paper,anchor='start',family='Barlow SemiBold',tracking=0) =>
  add(`<text x="${x}" y="${y}" font-family="${family}" font-size="${size}" text-anchor="${anchor}" fill="${color}" letter-spacing="${tracking}">${xml(str)}</text>`)
const circle = (x,y,r,fill,stroke='none',sw=0) =>
  add(`<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" stroke-width="${sw}"/>`)
const diamond = (x,y,r) =>
  add(`<path d="M ${x} ${y-r} l ${r} ${r} -${r} ${r} -${r} -${r} Z" stroke="${ink}" stroke-width="3.5" fill="${gold}"/>`)

add(`<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}"><rect width="100%" height="100%" fill="${ink}"/>`)
text('VESPER', 44, 103, 78, gold, 'start', 'Georgia', 6)
segment(430,42,430,114,line,3)
text('on the Quay', 473, 101, 68, paper, 'start', 'Georgia')
text('OPENING NIGHT', 2468, 72, 30, gold, 'end', 'Barlow ExtraBold', 3)
text('Museum floor plan', 2468, 113, 30, pearl, 'end')
segment(2518,38,2518,1814,line)
text('Room guide', 2556, 80, 48, paper, 'start', 'Georgia')
text('Span in metres',3062,79,25,pearl,'end')
segment(2556,120,3062,120,line)
add(`<image x="${left}" y="${top}" width="${(xmax-xmin)*unit}" height="${(ymax-ymin)*unit}" xlink:href="data:image/jpeg;base64,${plate}"/>`)

// Read powers and swing arcs from the delivered mechanisms.
const doors = layout.actions.filter(a => a.kind === 'door')
assert.equal(doors.length, survey.doors.length)
for (const [i,door] of survey.doors.entries()) {
  const action = doors[i]
  const part = action.parts[0]
  const center = key => action.parts.reduce((sum,p) => sum+p.box.center[key],0)/action.parts.length
  assert.ok(Math.hypot(center('x')-(door.a[0]+door.b[0])/2,
                       center('z')-(door.a[1]+door.b[1])/2)<.001)
  const [x,y] = project(door.a), [X,Y] = project(door.b)
  const dx = (X-x)*.14, dy = (Y-y)*.14
  segment(x+dx,y+dy,X-dx,Y-dy,ink,10)
  segment(x+dx,y+dy,X-dx,Y-dy,action.autoClose ? blue : paper,5)
  if (part.turn) {
    const [px,py] = project([part.pivot.x,part.pivot.z])
    const closed = Math.atan2((y+Y)/2-py,(x+X)/2-px)
    const opened = closed+part.turn.y*Math.PI/180, r = part.box.size.x*unit
    const tx = px+r*Math.cos(opened), ty = py+r*Math.sin(opened)
    segment(px,py,tx,ty,paper,3)
    add(`<path d="M ${px+r*Math.cos(closed)} ${py+r*Math.sin(closed)} A ${r} ${r} 0 0 ${part.turn.y>0 ? 1 : 0} ${tx} ${ty}" fill="none" stroke="${paper}" stroke-width="2"/>`)
  }
}

for (const walk of layout.walks) {
  const path = walk.points.map(p => project([p.x,p.z]).join(',')).join(' ')
  for (const [color, stroke] of [[ink,10],[jade,5]]) {
    add(`<polyline points="${path}" fill="none" stroke="${color}" stroke-width="${stroke}" stroke-linecap="round" stroke-linejoin="round"/>`)
  }
}
for (const item of layout.inspections) diamond(...project([item.at.x,item.at.z]),11)

const labels = {
  entry:[-2.68,-11.45],foyer:[-3.3,-7.91],cafe:[-11.8,-7.41],wc:[-18.5,-6],coat:[-18.19,-8.48],
  shop:[10.81,-7.8],clock:[-2.18,6.79],fish:[-18.17,4.16],coral:[-26.96,.27],
  prints:[-13.15,7.61],time:[10.82,1.04],atlas:[10.32,7.59],moth:[18.04,7.59],orchid:[20.65,-7.94],
  walk:[2.68,11.5],dock:[-19.39,13.47],prep:[-13.42,14.51],store:[-7.63,16.93],
  bell:[2.3,17.92],lab:[9.79,14.24],staff:[12.18,13.57],office:[18.58,11.88],files:[17.85,16.08],
}
const group = [
  [0,6,'Public rooms',paper],
  [6,14,'Galleries',gold],
  [14,23,'Conservation and staff',blue]
]
let cursor = 184
for (const [first,last,title,color] of group) {
  text(title,2556,cursor,36,color,'start','Georgia')
  cursor += 54
  for (let i=first;i<last;i++) {
    const room=survey.rooms[i]
    const [x,y]=project(labels[room.id])
    const exhibit = {clock:['Eclipse Engine',193], fish:['The Belljaw',159], moth:['Vesper Moth',175]}[room.id]
    if (exhibit) {
      const [label, span] = exhibit
      add(`<rect x="${x}" y="${y-19}" width="${span+25}" height="38" rx="6" fill="${ink}"/>`)
      text(label,x+34,y+8,23,paper)
    }
    circle(x,y,23,ink,color,2.5)
    text(id(i),x,y+8,24,color,'middle','Barlow ExtraBold')
    const spans = [0,1].map(j => {
      const values=room.poly.map(p=>p[j])
      return Math.max(...values)-Math.min(...values)
    })
    text(id(i),2556,cursor,25,color,'start','Barlow ExtraBold')
    text(room.name,2616,cursor,29,paper)
    text(spans.join(' × '),3062,cursor,27,pearl,'end')
    cursor += 54
  }
  segment(2556,cursor-18,3062,cursor-18,line)
  cursor += 45
}
text('Spans include angled bays.',2556,1749,25,grey)
text('Measurements run east–west by north–south.',2556,1788,24,grey)

const [sx,sy]=project(survey.start)
circle(sx,sy,27,ink,jade,3)
add(`<path d="M ${sx} ${sy-19} l 14 34 -14 -7 -14 7 Z" fill="${jade}"/>`)
add(`<rect x="${sx-305}" y="${sy-24}" width="256" height="48" fill="${ink}" rx="5"/>`)
text('South Wharf entrance',sx-177,sy+9,25,jade,'middle')
const [nx,ny]=project([29.2,19.65])
circle(nx,ny,56,ink,paper,2)
add(`<path d="M${nx} ${ny-43} l 15 47 -15 -9 -15 9 Z" fill="${paper}"/>`)
text('N',nx,ny+37,28,paper,'middle','Barlow ExtraBold')

segment(42,1846,3062,1846,line)
segment(50,1893,141,1893,jade,6)
text('Checked walks',166,1903,30)
segment(480,1893,540,1893,paper,6)
text(`${doors.length} doorways`,562,1903,30)
segment(850,1893,910,1893,blue,6)
text(`${doors.filter(a=>a.autoClose).length} powered entrances`,935,1903,30)
diamond(1335,1893,14)
text(`${layout.inspections.length} fixture locations`,1371,1903,30)
text('Quay   63.4 × 41.4 m',2007,1903,29,pearl)
segment(2477,1893,2477+unit*10,1893,paper,5)
for(const m of [0,5,10]) segment(2477+unit*m,1880,2477+unit*m,1906,paper,4)
text('10 m',2868,1903,30,paper)
add('</svg>')

// Use game fonts for the room key without installing anything system-wide.
const config = resolve(work, 'fonts.conf')
const fonts = resolve(root, 'Assets/Resources/JobUI')
writeFileSync(config, `<fontconfig><dir>${xml(fonts)}</dir><dir>/System/Library/Fonts/Supplemental</dir><cachedir>${xml(work)}</cachedir></fontconfig>`)
const output = resolve(work,'plan.png')
execFileSync('rsvg-convert',['--format=png','--output',output], {
  input: body.join('\n'), env: {...process.env, FONTCONFIG_FILE:config}
})
renameSync(output, path)
console.log(path)
