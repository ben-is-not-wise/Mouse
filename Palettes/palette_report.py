# Palette usage report: python3 Palettes/palette_report.py (run from project root)
import os,re,math,collections
from PIL import Image,ImageDraw
pal=[]
for l in open('Palettes/Mouse-Working.gpl'):
    m=re.match(r'\s*(\d+)\s+(\d+)\s+(\d+)\s*(.*)',l)
    if m: pal.append(((int(m[1]),int(m[2]),int(m[3])),m[4].strip()))
def lab(c):
    def f(u):
        u/=255; return ((u+.055)/1.055)**2.4 if u>.04045 else u/12.92
    r,g,b=map(f,c)
    x=(r*.4124+g*.3576+b*.1805)/.95047;y=r*.2126+g*.7152+b*.0722;z=(r*.0193+g*.1192+b*.9505)/1.08883
    h=lambda t:t**(1/3) if t>.008856 else 7.787*t+16/116
    return (116*h(y)-16,500*(h(x)-h(y)),200*(h(y)-h(z)))
L=[lab(c) for c,_ in pal]
idx={c:i for i,(c,_) in enumerate(pal)}
spr=collections.defaultdict(set);px=collections.Counter();off=collections.Counter()
for root,_,fs in os.walk('Assets/Content'):
    if 'archive' in root.lower(): continue
    for f in fs:
        if not f.endswith('.png') or f=='gradient.png': continue
        p=os.path.join(root,f)
        try: im=Image.open(p).convert('RGBA')
        except Exception: continue
        for n,(r,g,b,a) in im.getcolors(1<<24) or []:
            if a==0: continue
            if (r,g,b) in idx: spr[idx[(r,g,b)]].add(p.replace('/','\\'));px[idx[(r,g,b)]]+=n
            else: off[(r,g,b)]+=n
hx=lambda c:'%02x%02x%02x'%c
nn=[]
for i,(c,_) in enumerate(pal):
    j=min((k for k in range(len(pal)) if pal[k][0]!=c),key=lambda k:math.dist(L[i],L[k]))
    nn.append((math.dist(L[i],L[j]),j))
out=['# Mouse-Working palette: guilty entries','',f'{len(pal)} entries. ΔE = CIE Lab distance (under ~5 is hard to tell apart). Excludes Archive folders and gradient.png.','']
unused=[i for i in range(len(pal)) if not spr[i]]
out+=[f'## Unused ({len(unused)})','']+[f'- `{hx(pal[i][0])}` {pal[i][1]}' for i in unused]+['']
g=[]
for i in range(len(pal)):
    dd,j=nn[i]
    if not spr[i] or dd>=6 or len(spr[i])>2: continue
    if len(spr[i])>len(spr[j]): continue
    if len(spr[i])==len(spr[j]) and nn[j][1]==i and (px[i],i)>(px[j],j): continue  # mutual pair: keep bigger
    g.append((dd,i,j))
g.sort()
out+=[f'## Near-duplicates used by 1-2 sprites ({len(g)})','','| # | Colour | ΔE | Merge into | Pixels | Sprites |','|---|---|---|---|---|---|']
for k,(dd,i,j) in enumerate(g,1):
    out.append(f'| {k} | `{hx(pal[i][0])}` | {dd:.1f} | `{hx(pal[j][0])}` ({len(spr[j])} sprites) | {px[i]} | {"<br>".join(sorted(spr[i]))} |')
gi={i for _,i,_ in g}
lo=[i for i in range(len(pal)) if len(spr[i])==1 and i not in gi]
out+=['',f'## Other one-sprite colours ({len(lo)})','','| Colour | Name | Nearest ΔE | Pixels | Sprite |','|---|---|---|---|---|']
for i in lo: out.append(f'| `{hx(pal[i][0])}` | {pal[i][1]} | {nn[i][0]:.1f} | {px[i]} | {next(iter(spr[i]))} |')
out+=['',f'Colours in sprites but not in the palette: {len(off)}']
open('Palettes/palette-guilty-report.md','w').write('\n'.join(out))
H=22;im=Image.new('RGB',(900,H*len(g)+4),(30,30,30));d=ImageDraw.Draw(im)
for k,(dd,i,j) in enumerate(g):
    y=k*H+2;d.text((4,y+5),f'{k+1:2}',fill='white')
    d.rectangle([26,y,66,y+18],fill=pal[i][0]);d.rectangle([68,y,108,y+18],fill=pal[j][0])
    d.text((114,y+5),f'{hx(pal[i][0])} -> {hx(pal[j][0])}  dE{dd:.1f}  '+' + '.join(s.replace('Assets\\Content\\','') for s in sorted(spr[i])),fill='white')
im.resize((1800,im.height*2),Image.NEAREST).save('Palettes/near-duplicates.png')
print(len(pal),len(unused),len(g),len(lo),len(off))
