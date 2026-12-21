from pathlib import Path
from subprocess import run
import base64
out=Path(__file__).resolve().parents[2]/'Builds/BackOffice'
dark='#153d3a';ink='#243937';muted='#516760';accent='#ba4928';line='#a4aca0';paper='#f7f3e9'
def start(w,h):
    global svg
    svg=[f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="{w}" height="{h}" viewBox="0 0 {w} {h}"><rect width="100%" height="100%" fill="{paper}"/>']
def text(x,y,t,size=32,col=ink,weight=400,align='start',space=0):
    svg.append(f'<text x="{x}" y="{y}" font-family="Arial, sans-serif" font-size="{size}" font-weight="{weight}" fill="{col}" text-anchor="{align}" letter-spacing="{space}">{t}</text>')
def seg(x,y,u,v,col=line,width=2,dash=''):
    svg.append(f'<path d="M{x},{y} L{u},{v}" fill="none" stroke="{col}" stroke-width="{width}" stroke-dasharray="{dash or "none"}"/>')
def pic(n,x,y,w,h):
    data=base64.b64encode((out/(n+'.png')).read_bytes()).decode()
    svg.append(f'<image x="{x}" y="{y}" width="{w}" height="{h}" xlink:href="data:image/png;base64,{data}"/>')
def disc(x,y,n):
    svg.append(f'<circle cx="{x}" cy="{y}" r="24" fill="{accent}" stroke="{paper}" stroke-width="4"/>')
    text(x,y+8,str(n),24,paper,700,'middle')
def hd(x,y,title):
    text(x,y,'ROB &amp; REPEAT     /     CORNER SHOP',23,accent,700,space=3)
    text(x-3,y+86,title,72,dark,700,space=-2)
def dim(x,y,z,t):
    seg(x,y,x,z,dark,2);seg(x-10,y,x+10,y,dark,3);seg(x-10,z,x+10,z,dark,3)
    svg.append(f'<g transform="translate({x-14},{(y+z)/2}) rotate(-90)">')
    text(0,0,t,26,dark,700,'middle');svg.append('</g>')
def finish(n):
    p=out/'Checks'/(n+'.svg');p.write_text(''.join(svg)+'</svg>')
    run(['rsvg-convert',str(p),'-o',str(out/(n+'.png'))],check=True)
start(1850,1780)
pic('Plan',60,109,1320,1584)
hd(103,143,'Store layout')
text(104,296,'Proposed back office beside the drinks coolers',30,muted)
text(104,352,'Top view  /  metres',25,muted)
seg(104,390,801,390)
for i in range(3):
    seg(105+i*110,438,215+i*110,438,dark if i!=1 else '#99a6a0',10)
text(104,477,'0',22);text(432,477,'3 m',22)
dim(80,571,1627,'9.60 m')
seg(137,1684,1193,1684,dark);seg(137,1671,137,1697,dark,3);seg(1193,1671,1193,1697,dark,3)
text(665,1727,'9.60 m',26,dark,700,'middle')
dim(1367,164,560,'3.60 m')
seg(916,117,1312,117,dark);seg(916,105,916,129,dark,3);seg(1312,105,1312,129,dark,3)
text(1114,93,'3.60 m',26,dark,700,'middle')
for x,y,num in [(665,1573,1),(929,1070,2),(1114,558,3),(1060,360,4),(1226,233,5)]:disc(x,y,num)
seg(1419,109,1419,1684)
text(1465,181,'FLOOR PLAN',24,accent,700,space=2)
for j,(name,details) in enumerate([('Entrance','1.8 m opening'),('Checkout','4.19 m counter'),('Staff door','Proposed opening'),('Back office','3.6 × 3.6 m'),('Robme D-60','Small safe only')]):
    y=282+j*169;disc(1484,y,j+1);text(1524,y+10,name,32,dark,700);text(1524,y+55,details,25,muted)
seg(1462,1112,1795,1112)
text(1465,1190,'INTERIOR AREA',23,accent,700,space=2)
for i,(label,number) in enumerate([('Shop','92.16 m²'),('Office','12.96 m²'),('Combined','105.12 m²')]):
    y=1269+138*i;text(1465,y,label,26,muted);text(1465,y+58,number,45,dark,700)
finish('FloorPlan')
start(1800,1190)
hd(85,80,'Scale reference')
text(1710,87,'FRONT VIEW   /   METRES',22,muted,700,'end',2)
seg(85,213,1715,213)
pic('Scale',0,137,1800,840)
seg(80,857,1715,857,dark,3)
dim(143,317,857,'1.80 m')
dim(525,617,857,'0.80 m')
dim(1214,542,722,'0.60 m')
dim(1214,722,857,'0.45 m')
dim(1676,542,857,'1.05 m')
for x,y,u in [(143,317,310),(525,617,622),(1214,542,1350),(1214,722,1297),(1532,542,1676)]:
    seg(x,y,u,y,muted,1.5,'6 6')
for x,a,b in [(324,'Player height','Cashier scaled for comparison'),(879,'Desk','Worktop height'),(1437,'Robme D-60','Small safe on its stand')]:
    text(x,931,a,36,dark,700,'middle');text(x,977,b,25,muted,400,'middle')
seg(85,1057,1715,1057)
text(85,1125,'Standing eye height   1.63 m',28,dark,700)
text(901,1125,'Counter height   1.09 m',28,dark,700,'middle')
text(1715,1125,'Ceiling height   3.30 m',28,dark,700,'end')
finish('SizeGuide')
start(1740,1510)
pic('Cutaway',44,44,1600,1440)
text(80,85,'ROB &amp; REPEAT',24,accent,700,space=3)
text(78,156,'Corner shop',56,dark,700)
text(80,207,'Proposed back office',29,muted)
text(1650,1432,'CUTAWAY   /   01',23,muted,700,'end',2)
finish('Overview')
