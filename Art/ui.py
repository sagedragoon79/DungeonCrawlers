"""Frames, buttons, bars and icons of the interface. One pixel here is two units of the 720 unit high canvas, like in the dungeon."""
import numpy as np
from canvas import S,INK
LETTERS=dict(k=25,K=24,s=23,S=22,g=21,G=20,w=19,y=11,o=10,O=9,b=1,B=0,r=8,R=7,n=6,N=5,t=4,T=3,c=2,e=12,E=13,d=14,u=17,U=16,v=18,p=27,P=28,m=26)
def drawing(text):
    rows=text.strip('\n').split('\n'); w=max(map(len,rows)); s=S(w,len(rows))
    for y,r in enumerate(rows):
        for x,ch in enumerate(r):
            if ch not in '. ': s.g[y,x]=LETTERS[ch]
    return s
def icon(text):
    """Puts an outline around a small drawing."""
    a=drawing(text); s=S(a.w+2,a.h+2); s.g[1:-1,1:-1]=a.g; f=s.g>=0; o=np.zeros_like(f)
    o[1:]|=f[:-1]; o[:-1]|=f[1:]; o[:,1:]|=f[:,:-1]; o[:,:-1]|=f[:,1:]; s.g[o&~f]=INK; return s
def cut(s,n):
    """Takes steps out of the four corners."""
    for i in range(n):
        for j in range(n-i):
            for y in (i,s.h-1-i):
                for x in (j,s.w-1-j): s.g[y,x]=-1
def box(s,x0,y0,x1,y1,c): s.g[y0:y1+1,x0:x1+1]=c
def slab(body,light,lip,ring=None,shine=None,out=INK,size=20,pressed=False):
    """A thick plate with a lit upper edge and a dark lip below. The ring marks the button that a key would press."""
    s=S(size,size); e=size-1; box(s,0,0,e,e,out); cut(s,2)
    for y,x in ((1,2),(2,1)):
        for a in (y,e-y):
            for b in (x,e-x): s.g[a,b]=out
    a=1
    if ring is not None:
        box(s,2,1,e-2,e-1,ring); box(s,1,2,e-1,e-2,ring)
        if shine is not None: box(s,2,1,e-2,1,shine)
        a=3 if False else 2
        box(s,a,a,e-a,e-a,out if False else body)
    else: box(s,2,1,e-2,e-1,body); box(s,1,2,e-1,e-2,body)
    if pressed: box(s,a+1,a,e-a-1,a+1,lip); return s
    box(s,a+1,a,e-a-1,a,light)
    box(s,a,e-a-1,e-a,e-a,lip); box(s,a+1,e-a-2,e-a-1,e-a-2,lip)
    return s
def card(body,edge,light,stud,inner,size=28,pressed=False):
    """A dark board in a metal frame with a stud in every corner."""
    s=S(size,size); e=size-1; box(s,0,0,e,e,INK); cut(s,2)
    box(s,2,1,e-2,e-1,edge); box(s,1,2,e-1,e-2,edge); box(s,2,1,e-2,1,light); box(s,1,2,1,e-3,light)
    box(s,3,3,e-3,e-3,inner); box(s,4,4,e-4,e-4,body)
    if not pressed: box(s,4,4,e-4,4,inner)
    for y in (2,e-4):
        for x in (2,e-4):
            box(s,x-1,y-1,x+3,y+3,INK); box(s,x,y,x+2,y+2,stud[0]); s.g[y+2,x:x+3]=stud[1]; s.g[y:y+3,x+2]=stud[1]; s.g[y,x]=stud[2]
    cut(s,1)
    return s
def plain(body,edge,size=12,light=None):
    s=S(size,size); e=size-1; box(s,0,0,e,e,edge); box(s,1,1,e-1,e-1,body); cut(s,1)
    if light is not None: box(s,1,1,e-1,1,light)
    return s
GOLD=(10,1,11); IRON=(22,23,21)
def ribbon():
    s=S(44,27); 
    for side in (0,1):
        for y in range(7,27):
            for x in range(0,12):
                notch=5-abs(y-16.5)*.55
                if x<notch: continue
                X=43-x if side else x; s.g[y,X]=INK if y in (7,26) or x-notch<1 else 7 if y<24 else 6
        for y in range(8,26):
            X=43-11 if side else 11; s.g[y,X]=6
        for k in range(4): 
            for x in range(8+k,12): X=43-x if side else x; s.g[22+k,X]=INK
    box(s,8,0,35,22,INK); box(s,9,1,34,21,7); box(s,9,1,34,2,8); box(s,9,19,34,21,6); box(s,9,4,34,4,10); box(s,9,17,34,17,1)
    return s
def ring():
    s=S(56,56); y,x=np.mgrid[:56,:56]; d=np.hypot(x-27.5,y-27.5); up=(x+y)<50
    s.g[d<=27.9]=INK; r=(d<=26.9)&(d>22.6); s.g[r]=20; s.g[r&up]=19; s.g[r&((x+y)>66)]=21; s.g[(d<=22.6)]=-1; s.g[(d<=23.4)&(d>22.2)]=INK
    return s
def face():
    s=S(48,48); y,x=np.mgrid[:48,:48]; d=np.hypot(x-23.5,y-23.5); s.g[d<=23.6]=24; s.g[(d<=23.6)&(y<12+((x+y)%2)*3)]=25; s.g[(d<=23.6)&(d>21)&(y>30)]=23
    return s
def niche():
    """The alcove behind a portrait."""
    s=S(50,46); y,x=np.mgrid[:46,:50]; m=(np.hypot((x-24.5)/24.6,(y-21)/21.3)<=1)|((y>21)&(y<46))
    i=(np.hypot((x-24.5)/22.4,(y-21)/19.2)<=1)|((y>21)&(y<44)&(x>1)&(x<48)); i&=y<44
    s.g[m]=INK; s.g[m&~i&(y<44)]=22; s.g[(m&~i)&(y>=44)]=23
    d=np.hypot((x-24.5),(y-26)); s.g[i]=25; s.g[i&((d<15)|((d<19)&((x+y)%2==0)))]=24
    s.g[i&(y>39)]=23; s.g[i&(y==39)]=22
    ed=np.zeros_like(m); ed[1:]|=~m[:-1]; ed[0]=1; ed[:,1:]|=~m[:,:-1]; ed[:,0]=1; ed[:,:-1]|=~m[:,1:]; ed[:,-1]=1; ed[-1]=1
    s.g[m&ed]=INK
    return s
def bricks():
    s=S(64,64); rng=np.random.RandomState(4); s.g[:]=25
    for r in range(4):
        off=16*(r%2)
        for k in range(-1,3):
            x0=k*32+off; c=24
            for y in range(r*16+1,r*16+15):
                for x in range(x0+1,x0+31):
                    if (y in (r*16+1,r*16+14) and x in (x0+1,x0+30)) or not 0<=x%64<64: continue
                    s.g[y,x%64]=c
            for x in range(x0+3,x0+28): s.g[r*16+1,x%64]=23
            for _ in range(5):
                a,b=rng.randint(x0+4,x0+27),rng.randint(r*16+4,r*16+13); s.g[b,a%64]=25; s.g[b,(a+1)%64]=25
    return s
def beam():
    """The rafter along the top of every room in town. Repeats sideways."""
    s=S(96,44); box(s,0,0,95,43,5); rng=np.random.RandomState(8)
    for y in (0,1): s.g[y]=6
    s.g[2]=4; s.g[36:39]=6; s.g[39]=INK; s.g[40:]=-1
    for y in (9,10,20,29):
        for x in range(96):
            if (x*7+y*5)%31>4: s.g[y+((x//19+y)%2),x]=6
    for _ in range(26):
        y,x=rng.randint(4,34),rng.randint(0,90); s.g[y,x:x+rng.randint(2,7)]=4 if y%3==0 else 6
    s.g[34:36]=1; s.g[34]=10; s.g[36]=INK
    for x in (12,60):
        box(s,x-3,31,x+4,38,INK); box(s,x-2,32,x+3,37,10); box(s,x-2,36,x+3,37,1); box(s,x-1,32,x,33,11)
    return s
def glow():
    s=S(160,160); y,x=np.mgrid[:160,:160]; d=np.hypot(x-79.5,y-79.5)/80; b=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16
    t=b[y%4,x%4]; v=1-d; s.g[(v>.02)&(v*1.15>t)]=9; return s
def fill():
    """Grey, to be coloured in."""
    s=S(8,8); box(s,0,0,7,7,19); s.g[6]=20; s.g[7]=21; return s
FRAMES=dict(
 Button=[slab(23,22,24),slab(27,28,6,ring=10,shine=11),slab(24,24,25,pressed=True)],
 Primary=[slab(10,11,0,out=6),slab(11,19,9,ring=19,out=6),slab(9,9,0,out=6,pressed=True)],
 Danger=[slab(7,8,6),slab(8,29,7,ring=10,shine=11),slab(6,6,25,pressed=True)],
 Tab=[slab(24,23,25),slab(27,28,6,ring=10,shine=11),slab(25,25,25,pressed=True)],
 Card=[card(24,23,22,GOLD,25),card(27,10,11,GOLD,6),card(25,10,1,GOLD,25,pressed=True)],
 Row=[card(24,23,22,IRON,25),card(27,10,11,GOLD,6),card(25,10,1,GOLD,25,pressed=True)],
 Panel=[card(25,23,22,GOLD,25)],
 Inset=[plain(25,23,size=12)],
 Chosen=[plain(10,INK,size=16,light=11)],
 Plate=[plain(25,24,size=12)],
 Bar=[plain(24,INK,size=8)],
 Fill=[fill()],
 Slot=[plain(25,20,size=12,light=25)],
 Ribbon=[ribbon()])
ICONS=dict(
Coin='''
...oooooo...
..oyyyyyoo..
.oyoooooobo.
oyoowyooobbo
oyoowoobbbbo
oyoowoobbobo
oyoowoobbobo
oyoowoobbobo
oyooobbbbobo
.obobbbbobo.
..obooooob..
...bbbbbb...
''',
Skull='''
...wwwwww...
..wwwwwwwG..
.wwwwwwwwGG.
.wwwwwwwwGG.
.wkkkwwkkkG.
.wkRkwwkRkG.
.wkkkwwkkkg.
.GwwwkkwwGg.
..GGwwwwGg..
...GkGkGg...
...GkGkGg...
''',
Clock='''
..oooooooo..
..bbbbbbbb..
...GwwwGg...
...GyyyGg...
...GyyyGg...
....GyGg....
.....yg.....
....GyGg....
...G.y.Gg...
...G.y.Gg...
...Gyyygg...
..oooooooo..
..bbbbbbbb..
''',
Pause='''
wwww..wwww
wwwG..wwwG
wwwG..wwwG
wwwG..wwwG
wwwG..wwwG
wwwG..wwwG
wwwG..wwwG
wwwG..wwwG
wwwG..wwwG
wGGG..wGGG
''',
Back='''
.....w.....
....ww.....
...www.....
..wwwwwwwww
.wwwwwwwwww
wwwwwwwwwww
.GGGGGGGGGG
..GGGGGGGGG
...GGG.....
....GG.....
.....G.....
''',
Left='''
......ww
....wwww
..wwwwww
wwwwwwww
wwwwwwww
GGGGGGGG
..GGGGGG
....GGGG
......GG
''',
Right='''
ww......
wwww....
wwwwww..
wwwwwwww
wwwwwwww
GGGGGGGG
GGGGGG..
GGGG....
GG......
''',
Plus='''
...www...
...wwG...
...wwG...
wwwwwwwww
wwwwwwwwG
wGGwwGGGG
...wwG...
...wwG...
...GGG...
''',
Minus='''
wwwwwwwww
wwwwwwwwG
wGGGGGGGG
''',
Check='''
.........ee
........eee
.......eeeE
ee....eeeE.
eee..eeeE..
.eeeeeeE...
..eeeeE....
...eeE.....
....E......
''',
Lock='''
...GGGG...
..GG..gG..
..G....g..
..G....g..
oooooooooo
oyyooooobo
oyokkoobbo
oyokkoobbo
oooookobbo
obbbbbbbbb
''',
Star='''
.....y.....
.....y.....
....yyo....
....yyo....
yyyyyyooooo
.yyyyyoooo.
..yyyyooo..
..yyyyooo..
.yyyo.oooo.
.yoo...oob.
yo.......ob
''',
Sound='''
.....w...u..
....ww....u.
...www.u...u
wwwwwG..u..u
wwwwwG..u..u
wwwwwG..u..u
wGGGGG..u..u
...GGG.u...u
....GG....u.
.....G...u..
''',
Door='''
.NNNNNNNN..
.NttttttN..
.NtNNNNtN..
.NtNNNNtN..
.NttttttN..
.NtttttoN..
.NttttttN..
.NtNNNNtN..
.NtNNNNtN..
.NttttttN..
.NNNNNNNN..
SSSSSSSSSS.
''',
Swords='''
ww.......ww
wwG.....Gww
.wwG...Gww.
..wwG.Gww..
...wwGww...
....Gww....
...wwGww...
o.wwG.Gww.o
oooG...Gooo
.oo.....oo.
Noo.....ooN
N.........N
''',
Link='''
.....vvvv..
....vu..uv.
....v....v.
.oooov...v.
oy..oov.uv.
o....ovvv..
o....oo....
oo..oo.....
.oooo......
''',
Gem='''
..vvvvvvv..
.vwwvvvuuv.
vwwvvvvuuUv
vvvvuuuuUUu
.vvvuuuUUu.
..vvuuuUu..
...vuuUu...
....vUu....
.....u.....
''',
Scroll='''
.ccccccccc.
cTcccccccTc
.TcNNNNNcT.
..ccccccc..
..cNNNNcc..
..ccccccc..
..cNNNNNc..
..cccccrr..
.TccccrRRr.
cTcccccrrTc
.TTTTTTTTT.
''',
Gear='''
....GG....
.GG.wG.GG.
.GwwwwwwG.
..wwGGwg..
GwwG..gwgG
GwwG..gwgG
..wwggwg..
.GwwwwwgG.
.gg.wg.gg.
....gg....
''',
Heart='''
.rrr..rrr.
rPrrrrrrrR
rwPrrrrrrR
rPrrrrrrrR
rrrrrrrrRR
.rrrrrrRR.
..rrrrRR..
...rrRR...
....RR....
''',
Diamond='''
.....eeeE.....
.....eeeE.....
.....eeeE.....
.....EEEE.....
..............
yyyo......vvvu
yyyo......vvvu
yyyo......vvvu
oooo......uuuu
..............
.....rrrR.....
.....rrrR.....
.....rrrR.....
.....RRRR.....
''',
Square='''
eeeE....yyyo
eeeE....yyyo
eeeE....yyyo
EEEE....oooo
............
............
............
............
vvvu....rrrR
vvvu....rrrR
vvvu....rrrR
uuuu....RRRR
''',
Snake='''
eeeE.........
eeeE..yyyo...
eeeE..yyyo...
EEEE..yyyo...
......oooo...
.............
.........vvvu
.........vvvu
.........vvvu
.........uuuu
....rrrR.....
....rrrR.....
....rrrR.....
....RRRR.....
''',
Scoot='''
...........nnnnnN.....
.www.......ncccnN.....
wwwwww.....nttttN.....
..wwwwww...nttTTN.....
.wwwwwwww..nttTTN.....
wwwwwwwwwG.nttTTN.....
...wwwwwwwGnttTTN.....
.....wwwwGGnttTTN.....
.......GGGntttTTNN....
.........ntttttTTTNN..
.........nttttttttTTN.
.........nTTTTTTTTTTTN
.........NNNNNNNNNNNNN
.........kkkkk..kkkkkk
''',
Crowd='''
....r..r....
....rrrr....
.p..ryry..p.
.pp.rrrr.pp.
pppprwwrpppp
pypyrrrrypyp
pppp.RR.pppp
.PP......PP.
''',
Badge='''
.rrrrr.
rrPwPrr
rrrwrrR
rrrwrrR
rrrrrrR
rrrwrRR
.RRRRR.
''')
UI={**{'Frame/'+n:f for n,f in FRAMES.items()},**{'Icon/'+n:[icon(t)] for n,t in ICONS.items()},
 'Ring':[ring()],'Face':[face()],'Niche':[niche()],'Bricks':[bricks()],'Beam':[beam()],'Glow':[glow()]}
TILED={'Bricks','Beam'}
