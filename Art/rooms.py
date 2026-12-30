"""What stands in special rooms. One piece fills one cell of 32 pixels and may be taller. Long pieces have four frames: alone, left end, middle, right end.
Pits, lava and water have sixteen, one for each set of sides where they end: 1 above, 2 on the right, 4 below, 8 on the left."""
from canvas import *
import scenery # adds marble and other stones
import random

def joined(fn): return [fn(l,r) for l,r in((0,0),(0,1),(1,1),(1,0))]
def shadow(s,cx,cy,rx,ry): s.ell(cx,cy,rx,ry,(24,)*4,edge=False)
BOOKS=[(7,8),(14,13),(16,17),(27,28),(5,1),(9,10),(22,21)]
def shelf(l,r,seed=0):
    """Books up to the ceiling. l and r say whether the next cell goes on with it."""
    rnd=random.Random(seed*4+l*2+r); s=S(32,58); a,b=0 if l else 1,31 if r else 30
    s.rows(1,[(a,b)]*55,'wood'); s.g[1:5,a:b+1]=1; s.g[5,a:b+1]=6
    for y in(8,24,40):
        s.g[y:y+13,(a if l else a+3):(b+1 if r else b-2)]=25; s.g[y+13,a:b+1]=5
        x=a if l else a+3
        while x<(b if r else b-3):
            w=rnd.choice((2,3,3,4)); h=rnd.randint(8,12); c=rnd.choice(BOOKS)
            if rnd.random()<.12: x+=w; continue
            e=min(x+w,b+1 if r else b-2); s.g[y+13-h:y+13,x:e]=c[1]; s.g[y+13-h:y+13,e-1]=c[0]; s.g[y+15-h,x:e]=c[0]; x+=w
    return s if l or r else s.done()
def rack(i):
    """A stand with weapons."""
    s=S(32,48); shadow(s,15.5,43,14,3)
    for x in(5,24): s.rows(12,[(x,x+3)]*31,'wood')
    def sword(x,y): s.rows(y,[(x+1,x+1)]+[(x,x+2)]*20,'silver'); s.rows(y+21,[(x-3,x+5)]*2,'gold'); s.rows(y+23,[(x,x+2)]*6,'leather')
    def axe(x,y): s.rows(y,[(x,x+2)]*34,'wood'); s.poly([(x-5,y+1),(x+1,y+4),(x+1,y+9),(x-5,y+13)],'steel'); s.poly([(x+8,y+1),(x+2,y+4),(x+2,y+9),(x+8,y+13)],'steel')
    def spear(x,y): s.rows(y+8,[(x,x+1)]*32,'wood'); s.poly([(x,y-1),(x+3,y+5),(x+1,y+10),(x-2,y+5)],'silver')
    def shield(x,y): s.ell(x,y,7.5,8.5,'crimson'); s.ell(x,y,3,3.5,'gold')
    if i==0: sword(10,8); sword(19,8)
    if i==1: axe(15,6)
    if i==2: spear(11,3); spear(19,3)
    if i==3: sword(15,6); shield(15,24)
    s.rows(16,[(4,28)]*3,'wood'); s.rows(35,[(4,28)]*4,'wood'); return s.done()
def bars():
    """Part of a fence that runs up and down the picture."""
    s=S(32,60); s.rows(26,[(12,19)]*33,'stone')
    for y in(2,13,24): s.rows(y,[(14,17)]*(33),'iron'); s.rows(y-1,[(15,16)],'steel')
    s.rows(8,[(12,19)]*3,'iron'); return s.done()
def table(l,r):
    s=S(32,44); a,b=0 if l else 1,31 if r else 30
    if not l: s.rows(28,[(3,6)]*13,'wood')
    if not r: s.rows(28,[(25,28)]*13,'wood')
    s.rows(9,[(a,b)]*16,'brown'); s.rows(25,[(a,b)]*5,'wood')
    for y in(14,19): s.g[y,a:b+1]=5
    k=l*2+r
    if k in(0,1): s.ell(12,14,6,4,'silver'); s.ell(12,13,3.5,2.5,'crimson'); s.rows(10,[(23,26)]*6,'gold')
    if k==2: s.ell(16,14,8,4.5,'silver'); s.ell(16,11,5.5,4,'orange'); s.ell(22,10,2.5,2,'bone')
    if k==3: s.rows(5,[(9,10)]*3+[(7,12)]*8,'green'); s.ell(21,16,5.5,3.5,'silver'); s.ell(21,15,3,2,'gold')
    return s if l or r else s.done()
def barrel(i):
    s=S(32,42); shadow(s,16,37,13,4); s.sym(8,[10,11,11,12,12,12,13,13,13,13,13,13,13,13,13,13,13,13,13,13,12,12,12,12,11,11,10,9],'wood')
    for x in(9,14,19,24): s.g[12:35,x]=5
    for y in(13,28): s.sym(y,[13,13,13],'iron')
    s.ell(15.5,8,10,4.5,'brown'); s.ell(15.5,8,7,2.6,(5,)*4 if i==0 else(16,17,17,18),edge=False); return s.done()
def crate(i):
    s=S(32,44); a=7 if i==0 else 9; s.rows(a,[(2,29)]*10,'fur'); s.rows(a+10,[(2,29)]*21,'wood')
    s.g[a+5,3:29]=5
    for y in(a+11,a+26): s.rows(y,[(2,29)]*4,'fur')
    s.line([(5,a+25),(26,a+14)],'fur',4); s.rows(a+11,[(2,5)]*19,'fur'); s.rows(a+11,[(26,29)]*19,'fur')
    if i==1: s.poly([(6,8),(20,3),(27,10),(12,16)],'crimson')
    return s.done()
def pew(l,r):
    s=S(32,40); a,b=0 if l else 1,31 if r else 30
    s.rows(17,[(a,b)]*7,'brown'); s.rows(24,[(a,b)]*12,'wood'); s.rows(5,[(a,b)]*13,'wood'); s.g[5:7,a:b+1]=1; s.g[12,a:b+1]=6
    if not l: s.rows(3,[(1,4)]*34,'fur')
    if not r: s.rows(3,[(27,30)]*34,'fur')
    return s if l or r else s.done()
def coffin(i):
    """Two cells high, with its foot in the lower one."""
    s=S(36,76); s.poly([(10,2),(25,2),(33,18),(28,64),(7,64),(2,18)],'stone'); s.rows(62,[(6,29)]*10,'stone')
    if i==0: s.poly([(12,6),(23,6),(29,18),(25,58),(10,58),(6,18)],'marble'); s.rows(14,[(16,19)]*30,'gold'); s.rows(21,[(11,24)]*4,'gold')
    else:
        s.poly([(12,6),(23,6),(29,18),(25,58),(10,58),(6,18)],(25,)*4); s.ell(17.5,17,6,6.5,'bone'); s.px(25,(15,17),(16,17),(19,17),(20,17),(15,18),(16,18),(19,18),(20,18)); s.rows(25,[(11,24),(17,18),(12,23),(17,18),(13,22),(17,18),(14,21)],'bone'); s.poly([(9,40),(31,34),(29,70),(6,66)],'marble')
    return s.done()
def skull(s,x,y): s.ell(x,y,5.5,5,'bone'); s.rows(int(y)+4,[(int(x)-2,int(x)+3)]*3,'bone'); s.px(25,*[(int(x)+d,int(y)+e) for d in(-3,-2,2,3) for e in(0,1)],(int(x),int(y)+3))
def bones(i):
    s=S(34,40); shadow(s,16.5,34,16,5); rnd=random.Random(i+3)
    if i<2:
        for k in range(9):
            x,y=rnd.randint(4,25),rnd.randint(22,34); d=rnd.randint(-5,5); s.line([(x,y),(x+7,y+d)],'bone',3)
    for x,y in([(10,28),(23,27),(16,18)],[(12,24),(24,30)],[(7,30),(17,31),(27,30),(12,21),(22,21),(17,12)])[i]: skull(s,x,y)
    return s.done()
def cocoon(i):
    s=S(36,56); shadow(s,17.5,50,14,4); t=(-2,3)[i]
    s.poly([(17+t,1),(27+t,12),(30,30),(25,49),(10,49),(5,30),(9+t,12)],'bone')
    for y in range(8,48,6): s.line([(7,y+4),(28,y-2)],(31,20,20,19),2,edge=False)
    s.line([(6,18),(29,28)],(21,)*4,1,edge=False); s.line([(6,32),(28,44)],(21,)*4,1,edge=False)
    if i: s.ell(17,24,4,5,(24,)*4)
    for x,y in((0,53),(35,52)): s.line([(17,46),(x,y)],(20,)*4,1,edge=False)
    return s.done()
def crystals(i):
    s=S(38,52); s.ell(18.5,45,17,6,'stone'); mat=('blue','violet')[i%2]
    for x,y,w,h in(((9,45,5,20),(29,45,5,26),(19,48,8,43)),((27,46,6,30),(10,46,7,36),(20,49,5,18)))[i%2]:
        s.poly([(x-w,y-h*.35),(x-w*.3,y-h),(x+w*.4,y-h*.95),(x+w,y-h*.3),(x+w*.6,y),(x-w*.6,y)],mat); s.line([(x-w*.4,y-h*.8),(x-w*.4,y-4)],(18 if i%2==0 else 29,)*4,2,edge=False)
    return s.done()
def anvil():
    s=S(38,38); s.rows(24,[(8,29)]*11,'wood'); s.rows(16,[(14,23)]*5+[(11,26)]*4,'iron'); s.poly([(1,7),(10,5),(34,5),(34,15),(24,17),(12,17)],'steel'); s.g[6:8,11:33]=20; s.rows(3,[(22,29)]*4,'orange'); return s.done()
def coal(i):
    s=S(34,36); rnd=random.Random(i); shadow(s,16.5,29,16,6)
    for k in range(16):
        y=30-k*1.15; w=13*(y-8)/22; x=16.5+rnd.uniform(-w,w); s.ell(x,y,4.5,4,'night')
    for k in range(4 if i else 2): s.px(9,(rnd.randint(9,24),rnd.randint(20,30)))
    return s.done()
def mushroom(i):
    s=S(38,46); mat=('crimson','violet')[i]; shadow(s,18.5,41,13,4)
    s.sym(20,[5,5,4,4,4,4,4,4,5,5,5,6,6,6,7,7,7,6],'bone',cx=20 if i else 18); s.ell(18.5,14,17,12.5,mat); s.g[23:,:][(s.g[23:,:]==M[mat][1])]=M[mat][0]
    for x,y,r in((10,12,3),(20,7,3.5),(28,14,3),(18,18,2)): s.ell(x,y,r,r*.8,(20,20,19,19),edge=False)
    s.rows(33,[(29,31)]*7,'bone'); s.ell(30,31,5,4,mat); return s.done()
def statue(i):
    """A robed figure of stone, singing or praying."""
    s=S(36,66); s.rows(52,[(4,31)]*11,'stone'); s.rows(48,[(7,28)]*5,'marble'); s.sym(20,[5,7,8,9,9,9,9,9,8,8,8,8,8,8,9,9,9,9,10,10,10,10,10,10,11,11,11,11,11],'marble',cx=18)
    s.ell(17.5,13,6.5,7.5,'marble'); s.rows(10,[(14,21)]*7,'stone'); s.rows(12,[(15,20)]*4,'marble')
    if i==0: s.ell(17.5,16,1.6,1.8,(24,)*4,edge=False); s.line([(8,30),(3,20)],'marble',5); s.line([(27,30),(32,20)],'marble',5)
    else: s.line([(9,28),(17,33)],'marble',5); s.line([(26,28),(18,33)],'marble',5)
    for x in(13,18,23): s.g[36:47,x]=22
    return s.done()
def candle(i):
    s=S(32,48); shadow(s,15.5,43,9,3); s.rows(24,[(14,17)]*17,'gold'); s.rows(40,[(9,22)]*4,'gold'); s.rows(20,[(6,25)]*3,'gold')
    for x,h in((7,8),(15,13),(23,7)):
        s.rows(21-h,[(x-1,x+2)]*h,'bone'); s.ell(x+.5,18-h,2.4,4,'lava'); s.px(19,(x,19-h),(x+1,19-h))
    return s.done()
# The middle and the edges of what lies in the floor.
def basin(kind,k):
    up,right,down,left=k&1,k&2,k&4,k&8; rnd=random.Random(kind); g=np.full((32,32),-1,np.int8); y,x=np.mgrid[:32,:32]
    inside=np.ones((32,32),bool)
    # Every cell has the same pattern, and it goes on at the other side, so nothing is cut off where two cells meet.
    def blob(a,b,rx,ry): u,v=(x-a+16)%32-16,(y-b+16)%32-16; return (u/rx)**2+(v/ry)**2<=1
    for a,b,cx,cy in((up,left,0,0),(up,right,31,0),(down,left,0,31),(down,right,31,31)):
        if a and b: u,v=abs(x-cx),abs(y-cy); inside&=~((u<9)&(v<9)&((9-u)**2+(9-v)**2>85))
    def ring(w):
        m=np.zeros((32,32),bool)
        if up: m|=y<w
        if down: m|=y>=32-w
        if left: m|=x<w
        if right: m|=x>=32-w
        for a,b,cx,cy in((up,left,0,0),(up,right,31,0),(down,left,0,31),(down,right,31,31)):
            if a and b: u,v=abs(x-cx),abs(y-cy); r=9.2-w; m|=(u<9)&(v<9)&((9-u)**2+(9-v)**2>r*r)
        return m
    if kind=='Pit':
        g[:]=25
        for a,b,w in((3,6,9),(20,13,8),(9,21,11),(25,28,9)):
            for i in range(w): g[b,(a+i)%32]=24
        if left: g[:,3:7]=24
        if right: g[:,25:29]=24
        if up:
            # The side of the hole, darker further down.
            for r in range(3,22):
                c=23 if r<10 else 24; g[r,:]=c
                if r in(9,16): g[r,:]=25
            for r,o in((3,4),(10,12),(17,0)):
                for q in range(o,32,14): g[r:min(r+6,22),q]=25
            g[19:22:2,::2]=25; g[20,1::2]=25
        rim=(21,23)
    if kind=='Lava':
        g[:]=9
        for _ in range(4):
            a,b=rnd.randint(2,29),rnd.randint(2,29); g[blob(a,b,7,3.5)]=10; g[blob(a,b,4,1.8)]=11
        for _ in range(3):
            a,b=rnd.randint(5,26),rnd.randint(5,26); g[blob(a,b,5,2.5)]=7; g[blob(a,b,3.4,1.4)]=6
        if up: g[3:8,:]=25; g[8:10,:]=7
        rim=(23,25)
    if kind=='Water':
        g[:]=16
        for _ in range(5):
            a,b,w=rnd.randint(0,31),rnd.randint(3,29),rnd.randint(4,9); g[b,np.arange(a,a+w)%32]=17
            if rnd.random()<.5: g[b+1,np.arange(a+2,a+w-1)%32]=17
        g[rnd.randint(8,28),rnd.randint(4,26)]=18
        if up: g[3:7,:]=24; g[7,:]=17; g[8,::3]=17
        rim=(22,24)
    g[ring(3)]=rim[0]; g[ring(3)&~ring(1)&((x+y*3)%11<2)]=rim[1]
    edge=ring(4)&~ring(3); g[edge]=25; g[~inside]=-1
    return g
def turn(kind,k):
    """The end of a rim that turns inwards: upper left, upper right, lower left, lower right."""
    a,b=dict(Pit=(21,23),Lava=(23,25),Water=(22,24))[kind]; g=np.full((32,32),-1,np.int8)
    g[:4,:4]=25; g[:3,:3]=a; g[1,1]=b
    if k%2: g=g[:,::-1]
    if k>1: g=g[::-1]
    return g.copy()
def web(i):
    """A thick curtain. Next to each other, two of them close a way."""
    s=S(34,54); rnd=random.Random(i+9)
    for x in range(1,34,5): s.line([(x,2),(x+rnd.randint(-3,3),26),(x+rnd.randint(-2,2),51)],(21,)*4,1,edge=False)
    for y in range(4,50,7):
        o=rnd.randint(-2,2); s.line([(0,y+o),(8,y+4),(17,y+1),(26,y+4),(33,y-o)],(20,20,20,19),2,edge=False)
    s.line([(0,1),(33,3)],(19,)*4,2,edge=False)
    if i==1: s.ell(17,26,5,7,'bone'); s.line([(12,24),(22,27)],(21,)*4,1,edge=False); s.line([(12,29),(22,31)],(21,)*4,1,edge=False)
    if i==2: s.ell(20,18,3.5,3,'night'); s.px(8,(19,19),(21,19))
    return s
def tomb(i):
    """A stone chest for a king's servant. The second one has its lid pushed aside."""
    s=S(76,66); shadow(s,37.5,57,36,8); s.rows(24,[(4,71)]*32,'stone'); s.rows(52,[(1,74)]*8,'stone')
    for x in(12,30,48): s.rows(33,[(x,x+13)]*16,'iron'); s.ell(x+6.5,39,3,3.2,'bone'); s.rows(42,[(x+3,x+10)]*6,'bone')
    s.rows(8,[(2,73)]*17,'marble')
    if i==0:
        s.ell(15,15,6,5.5,'silver'); s.rows(11,[(22,60)]*9,'silver'); s.rows(14,[(26,64)]*2,'gold'); s.rows(11,[(33,35)]*8,'gold')
    else:
        s.rows(11,[(6,69)]*11,(25,)*4); s.poly([(34,0),(75,8),(72,24),(31,15)],'marble'); s.ell(16,16,5,4.5,'bone'); s.px(25,(14,16),(15,16),(18,16)); s.rows(18,[(23,29)]*2,'bone')
    return s.done()
def vent(i):
    """The mouth of a bellows in the floor, dark or glowing."""
    s=S(96,96); s.ell(47.5,47.5,46,46,'stone'); s.ell(47.5,47.5,39,39,'iron'); s.ell(47.5,47.5,33,33,(25,)*4 if i==0 else (7,8,9,10))
    if i: s.ell(47.5,47.5,20,20,(9,10,10,11),edge=False)
    for k in range(-3,4): s.rows(12+abs(k)*3,[(46+k*10,49+k*10)]*(72-abs(k)*6),'iron')
    s.rows(44,[(12,83)]*7,'iron')
    for x,y in((47,5),(47,89),(5,47),(89,47)): s.ell(x+.5,y+.5,3,3,'silver')
    return s
class Flat:
    def __init__(f,g): f.g=g; f.h,f.w=g.shape
    def img(f): s=S(f.w,f.h); s.g=f.g; return s.img()

ROOMS=dict(Shelf=joined(shelf),Rack=[rack(i) for i in range(4)],Bars=[bars()],Table=joined(table),Barrel=[barrel(0),barrel(1)],Crate=[crate(0),crate(1)],Pew=joined(pew),
 Coffin=[coffin(0),coffin(1)],Bones=[bones(i) for i in range(3)],Cocoon=[cocoon(0),cocoon(1)],Crystal=[crystals(0),crystals(1)],Anvil=[anvil()],Coal=[coal(0),coal(1)],
 Mushroom=[mushroom(0),mushroom(1)],Statue=[statue(0),statue(1)],Candle=[candle(0)],Web=[web(i) for i in range(3)],Tomb=[tomb(0),tomb(1)],Vent=[vent(0),vent(1)],**{k:[Flat(basin(k,i)) for i in range(16)] for k in('Pit','Lava','Water')},**{'Corner/'+k:[Flat(turn(k,i)) for i in range(4)] for k in('Pit','Lava','Water')})
def foot(name,s): return (s.w/2,s.h/2) if name in('Pit','Lava','Water','Vent') or name[:6]=='Corner' else (s.w/2,3)
if __name__=='__main__':
    im=Image.new('RGB',(760,330),(58,68,102)); x=y=4; row=0
    for n,v in ROOMS.items():
        for f in v:
            if x+f.w>756: x=4; y+=row+4; row=0
            im.paste(f.img(),(x,y),f.img()); x+=f.w+(0 if n in('Shelf','Table','Pew') else 4); row=max(row,f.h)
        x+=6
    im.resize((im.width*2,im.height*2),0).save('/tmp/rooms.png')
