"""The Endesga 32 palette, the materials made from it, and a canvas that shades shapes with one light from the upper left."""
import numpy as np
from PIL import Image,ImageDraw
HEX="be4a2f d77643 ead4aa e4a672 b86f50 733e39 3e2731 a22633 e43b44 f77622 feae34 fee761 63c74d 3e8948 265c42 193c3e 124e89 0099db 2ce8f5 ffffff c0cbdc 8b9bb4 5a6988 3a4466 262b44 181425 ff0044 68386c b55088 f6757a e8b796 c28569".split()
PAL=np.array([[int(h[i:i+2],16) for i in (0,2,4)] for h in HEX],np.uint8)
INK=25
# material: inner line, shadow, base, light
M=dict(
 human=(4,31,30,2), elf=(31,30,2,19), dwarf=(5,4,31,30), halfling=(4,1,3,2), orc=(14,13,12,11), gnome=(4,31,3,2),
 dragonkin=(24,16,17,18), fiendkin=(6,7,8,29),
 steel=(24,22,21,20), silver=(23,21,20,19), iron=(25,23,22,21), gold=(5,1,10,11), blue=(24,16,17,18), green=(15,14,13,12),
 leaf=(14,13,12,11), purple=(24,27,28,29), violet=(25,24,27,28), white=(22,20,19,19), night=(25,24,23,22), crimson=(25,6,7,8),
 orange=(6,0,9,10), teal=(24,16,17,18), leather=(25,6,5,4), wood=(25,5,4,1), bone=(5,31,2,19), hair=(6,0,9,10), beard=(6,5,0,1),
 fur=(6,5,4,3), red=(6,7,8,29), ghost=(24,22,21,20), slime=(14,13,12,11), hide=(15,14,13,12), rock=(25,6,5,4), lava=(7,9,10,11),
 pink=(27,28,29,30), wing=(25,24,27,28), stone=(25,24,23,22), brown=(6,5,4,31))
# The outside line is the darkest shade of whatever it goes around.
OUT=dict(human=6,elf=6,dwarf=6,halfling=6,orc=15,gnome=6,dragonkin=24,fiendkin=6,steel=24,silver=24,iron=25,gold=6,blue=24,green=15,leaf=15,purple=24,violet=25,
 white=24,night=25,crimson=25,orange=6,teal=24,leather=25,wood=6,bone=6,hair=6,beard=6,fur=6,red=6,ghost=24,slime=15,hide=15,rock=25,lava=6,pink=24,wing=25,stone=25,brown=6)
SHINE=dict(silver=.3,steel=.28,gold=.3,blue=.28,slime=.26,bone=.2,red=.16,lava=.3,white=.6,iron=.16)
class S:
    def __init__(s,w=32,h=32): s.w,s.h=w,h; s.g=np.full((h,w),-1,np.int8); s.o=np.full((h,w),INK,np.int8)
    def paint(s,m,mat,edge=True,flat=None,line=None,box=None):
        c=M[mat] if isinstance(mat,str) else mat
        ys,xs=np.nonzero(m)
        if not len(ys): return
        s.o[m]=OUT.get(mat,c[0]) if isinstance(mat,str) else INK
        if edge:
            d=np.zeros_like(m); d[1:]|=m[:-1]; d[:-1]|=m[1:]; d[:,1:]|=m[:,:-1]; d[:,:-1]|=m[:,1:]
            s.g[d&~m&(s.g>=0)]=c[0] if line is None else line
        if flat is not None: s.g[m]=c[flat]; return
        x0,x1,y0,y1=xs.min(),xs.max(),ys.min(),ys.max()
        if box: x0,x1,y0,y1=box
        W,H=max(1,x1-x0),max(1,y1-y0)
        for y,x in zip(ys,xs):
            u,v=(x-x0)/W,(y-y0)/H
            wob=.09*((x*7+x//3*5)%4-1.5)/1.5
            low=v+wob+.18*u
            right=x+1>=s.w or not m[y,x+1]; under=y+1>=s.h or not m[y+1,x]
            k=2
            if H>2 and low>.8 or W>4 and right and v>.15 or H>4 and under: k=1
            elif (H<=2 or W<=2) and (u<.5 and v<.5) or SHINE.get(mat if isinstance(mat,str) else '',.13)>(v+wob*.6)*.75+u*.5+(.0): k=3
            s.g[y,x]=c[k]
    def rows(s,y0,sp,mat,**k):
        m=np.zeros((s.h,s.w),bool)
        for i,r in enumerate(sp):
            if r is None: continue
            for a,b in (r if isinstance(r,list) else [r]):
                y=y0+i
                if 0<=y<s.h: m[y,max(0,a):min(s.w,b+1)]=1
        s.paint(m,mat,**k)
    def sym(s,y0,hw,mat,cx=16,**k): s.rows(y0,[(cx-h,cx+h-1) if h else None for h in hw],mat,**k)
    def ell(s,cx,cy,rx,ry,mat,**k):
        y,x=np.mgrid[:s.h,:s.w]; s.paint(((x-cx)/rx)**2+((y-cy)/ry)**2<=1,mat,**k)
    def poly(s,pts,mat,**k):
        i=Image.new('1',(s.w,s.h)); ImageDraw.Draw(i).polygon([tuple(map(round,p)) for p in pts],fill=1); s.paint(np.array(i),mat,**k)
    def line(s,pts,mat,w=1,**k):
        i=Image.new('1',(s.w,s.h)); ImageDraw.Draw(i).line([tuple(map(round,p)) for p in pts],fill=1,width=w); s.paint(np.array(i),mat,**k)
    def px(s,c,*pts):
        for x,y in pts:
            if 0<=x<s.w and 0<=y<s.h: s.g[y,x]=c
    def done(s,line=INK):
        f=s.g>=0; d=np.zeros_like(f); d[1:]|=f[:-1]; d[:-1]|=f[1:]; d[:,1:]|=f[:,:-1]; d[:,:-1]|=f[:,1:]
        for y,x in zip(*np.nonzero(d&~f)):
            c=[s.o[j,i] for i,j in((x,y+1),(x+1,y),(x-1,y),(x,y-1)) if 0<=i<s.w and 0<=j<s.h and f[j,i]]; s.g[y,x]=min(c,key=lambda k:PAL[k].sum())
        return s
    def img(s):
        a=np.zeros((s.h,s.w,4),np.uint8); f=s.g>=0; a[f,:3]=PAL[s.g[f]]; a[f,3]=255; return Image.fromarray(a)

CLASSES="Paladin Ranger Wizard Cleric Rogue Druid Warlock Barbarian Fighter Bard Shaman".split()
RACES="Human Elf Dwarf Halfling Orc Gnome Dragonkin Fiendkin".split()

DIRS="S SE E NE N NW W SW".split()
