"""Floors, walls, pillars, chests, pickups, shots and the pictures of the town."""
from canvas import *

def chest(gold=False,open=False,trapped=False):
    s=S(); a,t=('gold','silver') if gold else ('wood','gold')
    if open: s.sym(6,[11,12,12,12,12],a); s.sym(8,[10,10,10],(25,)*4); s.sym(13,[11,11],(25,)*4); s.rows(12,[(7,24),(6,25)],'gold'); s.px(18,(10,12)); s.px(26,(20,12)); s.px(19,(14,11),(15,12))
    else: s.sym(9,[10,12,13,13,13,13],a)
    s.sym(15,[13]*13,a)
    for x in(5,24): s.rows(9+(open*5),[(x,x+2)]*(19-open*5),t)
    s.rows(15,[(3,28)]*2,t); s.px(5 if not gold else 1,*[(x,y) for x in range(9,23) for y in(20,24)])
    if not open: s.rows(13,[(13,18)]*7,'silver' if gold else 'gold'); s.px(INK,(15,16),(16,16),(15,17),(16,17),(16,18))
    if trapped: # steel spikes stick out of the lid, and the keyhole glows
        for x in(6,11,18,23): s.rows(1,[(x+1,x+1),(x+1,x+1),(x,x+1),(x,x+1),(x,x+2),(x,x+2),(x,x+2),(x,x+2)],(24,22,20,19)); s.px(19,(x+1,1),(x+1,2),(x,4),(x,5))
        s.px(8,*[(x,y) for x in(15,16) for y in(16,17,18)]); s.px(11,(15,16)); s.px(7,(14,17),(17,17))
    return s.done()
def mimic(f=0):
    """A chest with its lid torn open: teeth above and below, a long tongue and one eye that looks at the party."""
    s=S(32,36); up=(0,2,3,1)[f]; o=4
    s.rows(13+o,[(5,26)]*8,(25,6,6,7),edge=False)
    s.sym(7+o-up,[10,12,13,13,13,13],'wood')
    for x in(5,24): s.rows(8+o-up,[(x,x+2)]*5,'gold')
    s.ell(15.5,9.5+o-up,4,3,(1,10,11,11)); s.rows(8+o-up,[(15,16)]*4,(INK,)*4,edge=False)
    for x in range(5,26,4): s.rows(13+o-up,[(x,x+2),(x,x+2),(x+1,x+1)],'bone')
    s.sym(20+o,[13]*9,'wood')
    for x in(5,24): s.rows(20+o,[(x,x+2)]*9,'gold')
    s.rows(20+o,[(3,28)],'gold')
    for x in range(7,24,4): s.rows(17+o,[(x+1,x+1),(x,x+2),(x,x+2)],'bone')
    sway=(0,1,0,-1)[f]
    s.rows(17+o,[(13,18),(13,18),(13,18),(13,18),(13+sway,18+sway),(13+sway,18+sway),(14+sway,18+sway),(14+2*sway,17+2*sway),(15+2*sway,16+2*sway)],'pink')
    return s.done()
def potion():
    s=S(); s.ell(15.5,20,8,8,'red'); s.rows(8,[(13,18)]*5,'ghost'); s.rows(5,[(13,18)]*3,'wood'); s.rows(12,[(12,19)],'silver'); s.px(19,(11,17),(11,18),(12,16),(13,15)); s.px(29,(18,22),(15,24),(19,19)); return s.done()
def coins():
    s=S()
    for x,y in((11,24),(20,24),(15.5,19)): s.ell(x,y,5.4,4.6,'gold'); s.rows(int(y)-1,[(int(x),int(x)+1)]*3,(1,)*4,edge=False)
    return s.done()
def gem():
    s=S(16,16); s.rows(3,[(7,8),(6,9),(5,10),(4,11),(4,11),(5,10),(6,9),(7,8)],'blue'); s.px(19,(6,6),(7,5)); return s.done()

# material of the stone, in the order of DungeonKind
KINDS=dict(Crypt='stone',Caverns='cave',Forge='rock',Marsh='moss',Sanctum='marble')
M.update(cave=(25,6,23,22),moss=(25,15,14,13),marble=(24,23,22,21)); OUT.update(cave=25,moss=25,marble=24)
PILLAR_RADII=(22,26,30,34,38,42) # in pixels, 32 to a unit
def pillar(kind,r):
    """The stump of a column. It covers the circle that blocks the way, whose middle is 'r' above the bottom edge."""
    mat=KINDS[kind]; c=M[mat]; w=2*r+4; h=2*r+16; s=S(w,h); m=w/2-.5
    s.ell(m,h-2-r*.8,r,r*.8,mat); s.rows(int(r*.8)+3,[(2,w-3)]*(h-5-int(1.6*r)),mat,edge=False)
    y0=int(r*.8)+4
    for k,x in enumerate(range(6,w-6,11)): s.rows(y0+int(r*.55)+(k%2)*3,[(x,x)]*(7+k%3*2),(c[0],)*4,edge=False)
    s.ell(m,r*.8+2,r,r*.8,mat); s.ell(m,r*.8+1,r*.82,r*.64,(c[0],c[2],c[2],c[3]))
    g=np.random.default_rng(r+len(kind))
    for _ in range(5): x,y=int(m+g.integers(-r//2,r//2)),int(r*.8+g.integers(-r//3,r//3)); s.px(c[1],(x,y),(x+1,y),(x+2,y+1))
    if kind=='Forge': s.line([(m-r*.4,r*.6),(m,r*.9),(m+r*.3,r*.7)],'lava',1,edge=False)
    if kind=='Marsh':
        for x in range(4,w-4,5): s.rows(int(r*1.3),[(x,x+2)]*(3+x%4),'leaf',edge=False)
    if kind=='Sanctum': s.ell(m,r*.8+1,r*.4,r*.3,(c[1],10,10,11),edge=False)
    return s.done()
def wall(kind):
    """One unit of wall that repeats in both directions."""
    c=M[KINDS[kind]]; s=S(32,32); s.g[:]=c[2]
    for y in(0,16):
        o=0 if y else 16
        s.g[y+15]=c[0]; s.g[y]=c[3]; s.g[y+14]=c[1]
        for x in(o,(o+16)%32): s.g[y:y+16,x]=c[0]; s.g[y+1:y+15,(x+1)%32]=c[3]; s.g[y+1:y+15,(x-1)%32]=c[1]
    g=np.random.default_rng(len(kind))
    for _ in range(9): x,y=g.integers(3,29,2); s.g[y,x]=c[1]; s.g[y,x-1]=c[1]
    return s
def floor(kind,seed=3):
    r=np.random.default_rng(seed); g=np.zeros((128,128),np.int8)
    if kind=='Crypt':
        base,line,hi,lo=24,25,23,25
        g[:]=base
        for y in range(0,128,32):
            for k,x0 in enumerate(range(0,128,32)):
                x=(x0+(16 if (y//32)%2 else 0))%128
                ys=slice(y,y+32); xs=[(x+i)%128 for i in range(32)]
                g[y,:]=line; g[y:y+32,x]=line
                g[y+1,xs[2:12]]=hi; g[y+2:y+8,xs[1]]=hi
                for _ in range(2): a,b=r.integers(5,24,2); g[y+b,xs[a]:xs[a]+1]=lo; g[y+b,xs[a+1]]=lo; g[y+b+1,xs[a+1]]=lo
                if r.random()<.3:
                    a=int(r.integers(6,20)); yy=y+4
                    for _ in range(9): g[yy,xs[a]]=lo; yy+=1; a+=int(r.integers(-1,2))
    elif kind=='Forge':
        g[:]=6
        for y in range(0,128,64):
            for x in range(0,128,64):
                g[y,x:x+64]=25; g[y:y+64,x]=25; g[y+1,x+1:x+64]=5; g[y+1:y+64,x+1]=5
                for a,b in((6,6),(56,6),(6,56),(56,56)): g[y+b:y+b+3,x+a:x+a+3]=25; g[y+b,x+a:x+a+2]=5
                if r.random()<.6:
                    a,b=int(r.integers(16,44)),int(r.integers(14,30))
                    for i in range(18): g[y+b+i,x+a]=25; g[y+b+i,x+a+1]=[7,0,9,0,7][min(4,i//4)] ; a+=int(r.integers(-1,2))
        for _ in range(40): a,b=r.integers(3,124,2); g[b,a]=25
    elif kind=='Caverns':
        g[:]=24; blobs(g,r,26,(4,11),25); blobs(g,r,14,(2,5),23)
        for _ in range(26):
            a,b=r.integers(0,128,2); g[b%128,[(a+i)%128 for i in range(3)]]=23; g[(b+1)%128,[(a+i)%128 for i in range(4)]]=25
        for _ in range(3): # old webs
            a,b=r.integers(0,128,2)
            for i in range(-7,8): g[(b+i)%128,(a+i)%128]=23; g[(b-i)%128,(a+i)%128]=23; g[b%128,(a+i)%128]=23
            for i in range(5): g[(b-5+i)%128,(a+i)%128]=23; g[(b-5+i)%128,(a-i)%128]=23; g[(b+5-i)%128,(a+i)%128]=23; g[(b+5-i)%128,(a-i)%128]=23
    elif kind=='Marsh':
        g[:]=15; blobs(g,r,16,(5,13),24); blobs(g,r,10,(2,6),25)
        for _ in range(70):
            a,b=r.integers(0,128,2)
            if g[b,a]==15: g[(b-1)%128,a]=14; g[b,(a+1)%128]=14; g[(b-2)%128,(a+2)%128]=14
        for _ in range(10):
            a,b=r.integers(0,128,2)
            if g[b,a]==24: g[b,[(a+i)%128 for i in range(4)]]=23
    else:
        for y in range(0,128,32):
            for x in range(0,128,32):
                on=(x+y)//32%2; g[y:y+32,x:x+32]=23 if on else 24; g[y,x:x+32]=22 if on else 23; g[y:y+32,x]=22 if on else 23
                g[y+31,x:x+32]=24 if on else 25; g[y:y+32,x+31]=24 if on else 25
                a,b=int(r.integers(6,22)),int(r.integers(6,18))
                for i in range(9): g[y+b+i,x+a]=24 if on else 25; a+=int(r.integers(-1,2)); a=max(2,min(28,a))
                if on and (x+y)%64==32 and r.random()<.5: g[y+14:y+18,x+14:x+18]=22; g[y+15:y+17,x+15:x+17]=21
    s=S(128,128); s.g=g; return s
def blobs(g,r,n,size,c):
    y,x=np.mgrid[:128,:128]
    for _ in range(n):
        a,b=r.integers(0,128,2); q=r.integers(*size); d=lambda u,v:(u-v+64)%128-64
        g[(d(x,a)/1.5)**2+d(y,b)**2+((x*7+y*3)%5)*q*.25<q*q]=c

def might():
    s=S(); s.poly([(21,3),(27,3),(27,9),(14,22),(9,17)],'steel'); s.line([(12,18),(25,5)],(20,)*4,1,edge=False); s.line([(6,16),(15,25)],'gold',3); s.line([(4,27),(9,22)],'leather',4); s.ell(5,26,2.5,2.5,'red'); return s.done()
def haste():
    s=S(); s.poly([(17,3),(26,3),(20,12),(26,12),(10,29),(14,17),(7,17)],'gold'); return s.done()
def shield():
    s=S(); s.rows(4,[(6,25)]*13+[(7,24),(7,24),(8,23),(9,22),(10,21),(12,19),(14,17)],'silver'); s.rows(7,[(9,22)]*10+[(10,21),(10,21),(11,20),(12,19),(14,17)],'blue'); s.rows(7,[(15,16)]*15,'gold',edge=False); s.rows(11,[(9,22)]*2,'gold',edge=False); return s.done()
def magnet():
    s=S(); s.rows(5,[[(6,11),(20,25)]]*13+[(6,25)]*3+[(7,24),(8,23),(9,22),(11,20)],'red'); s.rows(5,[[(6,11),(20,25)]]*5,'silver'); return s.done()
def hourglass():
    s=S(); s.poly([(9,6),(22,6),(22,10),(17,16),(22,22),(22,26),(9,26),(9,22),(14,16),(9,10)],'ghost'); s.poly([(11,10),(20,10),(16,15),(15,15)],'purple'); s.poly([(15,20),(16,20),(20,25),(11,25)],'purple'); s.rows(16,[(15,16)]*4,'purple',edge=False); s.rows(3,[(7,24)]*3,'wood'); s.rows(26,[(7,24)]*3,'wood'); return s.done()
def biggem():
    s=S(16,16); s.rows(1,[(7,8),(6,9),(5,10),(4,11),(3,12),(3,12),(3,12),(4,11),(5,10),(6,9),(7,8)],'gold'); s.px(19,(6,4),(7,3),(5,5)); return s.done()
def cage(open=False):
    s=S(56,60)
    if not open:
        # The middle stays open for the captive, who is drawn behind the bars.
        for x in(4,11,42,49): s.rows(12,[(x,x+2)]*40,'steel')
        for x in(18,37): s.rows(12,[(x,x)]*40,'steel')
    else:
        for x in(4,48): s.rows(12,[(x,x+3)]*40,'steel')
        for i in range(3): s.rows(16+i*2,[(50+i*2,50+i*2)]*34,'steel')
    s.rows(50,[(2,53)]*6,'iron'); s.rows(8,[(2,53)]*5,'iron'); s.poly([(8,8),(20,3),(35,3),(47,8)],'iron'); s.ell(27.5,3,3.5,2.6,'steel')
    for x in(4,27,50): s.px(20,(x,52),(x+1,52),(x,9),(x+1,9))
    if not open: s.rows(50,[(24,31)]*7,'gold'); s.px(INK,(27,52),(28,52),(27,53),(28,53),(27,54),(28,54))
    return s.done()

def exitgate():
    """The way out of a dungeon: an arch with daylight and stairs in it."""
    s=S(72,72); s.poly([(5,69),(5,28),(12,14),(24,5),(47,5),(59,14),(66,28),(66,69)],'stone')
    s.poly([(17,69),(17,32),(23,21),(31,16),(40,16),(48,21),(54,32),(54,69)],(5,1,10,11))
    s.poly([(24,69),(24,36),(30,25),(41,25),(47,36),(47,69)],(10,10,11,11),edge=False); s.ell(35.5,37,6,8,(19,)*4,edge=False)
    for i in range(5): s.rows(50+i*4,[(27-i*2,44+i*2)]*2,(21,)*4,edge=False); s.rows(52+i*4,[(27-i*2,44+i*2)]*2,(22,)*4,edge=False)
    for y in(20,34,48,61): s.rows(y,[[(6,15),(56,65)]],(25,)*4,edge=False)
    s.poly([(31,4),(40,4),(43,14),(35,18),(28,14)],'gold'); s.ell(35.5,10,2.6,2.6,'red')
    for x in(9,60): s.rows(38,[(x,x+2)]*6,'wood'); s.poly([(x-2,37),(x+1,29),(x+4,37)],'lava')
    return s.done()
def gateicon():
    """The same way out, small enough for pointers and news."""
    s=S(24,24); s.poly([(2,22),(2,9),(6,3),(17,3),(21,9),(21,22)],'stone')
    s.poly([(6,22),(6,11),(9,6),(14,6),(17,11),(17,22)],(5,1,10,11)); s.poly([(8,22),(8,12),(10,8),(13,8),(15,12),(15,22)],(10,10,11,11),edge=False)
    s.rows(10,[(11,12),(10,13),(10,13),(11,12)],(19,)*4,edge=False)
    for i in range(3): s.rows(17+i*2,[(9-i,14+i)],(21,)*4,edge=False); s.rows(18+i*2,[(9-i,14+i)],(22,)*4,edge=False)
    s.rows(1,[(10,13)]*3,'gold'); s.px(8,(11,2),(12,2)); return s.done()
def hoard():
    """A pile of a boss's treasure."""
    s=S(36,32); s.ell(17.5,25,15,6,'gold'); s.ell(17.5,20,10.5,6.5,'gold'); s.ell(17.5,15.5,6,5,'gold')
    for x,y in((7,25),(13,27),(20,26),(27,25),(11,20),(17,21),(24,20),(15,16)): s.rows(y,[(x,x+3)],(5,)*4,edge=False); s.rows(y-1,[(x,x+3)],(11,)*4,edge=False)
    s.rows(6,[[(12,12),(17,18),(23,23)],[(12,13),(16,19),(22,23)],(12,23),(12,23),(12,23)],'gold'); s.px(8,(17,9),(18,9)); s.px(17,(13,9),(22,9))
    s.poly([(25,17),(29,13),(32,17),(28,21)],'red'); s.poly([(4,20),(7,16),(10,20),(7,23)],'blue'); return s.done()
def altar(spent=False):
    s=S(48,48); s.rows(38,[(5,42)]*3+[(3,44)]*4,'stone'); s.rows(24,[(10,37)]*14,'marble'); s.rows(19,[(6,41)]*5,'marble')
    for x in(15,31): s.rows(26,[(x,x+1)]*10,(25,24,24,23),edge=False)
    s.rows(26,[(23,24),(23,24),(20,27),(20,27),(23,24),(23,24),(23,24),(23,24)],(23,23,23,22) if spent else (5,1,10,11),edge=False)
    s.rows(19,[(18,29)]*7+[(19,28),(21,26)],'night' if spent else 'blue')
    s.rows(12,[(16,31),(17,30),(18,29),(20,27),(22,25),(22,25),(20,27)],'iron' if spent else 'gold')
    for x in(9,37):
        s.rows(11 if not spent else 14,[(x-1,x+2)]*(8 if not spent else 5),'bone')
        if not spent: s.rows(5,[(x,x+1),(x-1,x+2),(x-1,x+2),(x-1,x+2),(x,x+1)],'lava')
    if not spent: s.rows(2,[(23,24),(22,25),(21,26),(21,26),(20,27),(20,27),(20,27),(21,26),(21,26),(22,25)],(16,17,18,19)); s.rows(6,[(23,24)]*4,(19,)*4,edge=False)
    return s.done()
def idol(spent=False):
    s=S(48,48); body,eye='moss' if spent else 'slime',(25,)*4 if spent else (7,8,9,11)
    s.rows(39,[(7,40)]*3+[(4,43)]*4,'stone')
    s.poly([(12,14),(6,4),(8,2),(17,10)],'bone'); s.poly([(35,14),(41,4),(39,2),(30,10)],'bone')
    s.rows(8,[(16,31),(14,33)]+[(12,35)]*12+[(13,34),(14,33),(16,31)],body)
    s.rows(24,[(10,37)]+[(8,39)]*13+[(9,38)],body)
    s.rows(13,[[(16,20),(27,31)]]*4,eye)
    if not spent: s.px(19,(17,14),(28,14))
    s.rows(18,[(23,24)]*2,(25,)*4,edge=False); s.rows(20,[(16,31)]*2,(25,)*4,edge=False); s.px(19,(17,20),(17,21),(21,20),(26,20),(30,20),(30,21))
    s.ell(23.5,32,7.5,5.5,'iron' if spent else 'gold')
    if not spent: s.px(11,(20,29),(21,29),(20,30)); s.px(1,(25,33),(26,33),(24,34))
    s.rows(28,[[(9,14),(33,38)]]*4+[[(10,17),(30,37)]]*4,body); s.rows(37,[[(11,18),(29,36)]]*3,body)
    if spent: s.px(25,(18,9),(19,10),(18,11),(20,12),(30,25),(31,26),(30,27),(32,28))
    return s.done()
def heart():
    s=S(); s.rows(6,[[(7,12),(19,24)],[(5,14),(17,26)],(4,27),(3,28),(3,28),(3,28),(3,28),(4,27),(5,26),(6,25),(7,24),(8,23),(9,22),(10,21),(11,20),(12,19),(13,18),(14,17)],'red'); s.px(19,(7,9),(8,8),(6,10),(9,8)); return s.done()
def leaf():
    s=S(); s.poly([(27,3),(29,14),(22,24),(11,25),(6,19),(9,9),(18,4)],'leaf'); s.line([(3,29),(10,21),(23,8)],'wood',2,edge=False); s.line([(13,18),(12,11)],(15,)*4,1,edge=False); s.line([(14,17),(22,18)],(15,)*4,1,edge=False); return s.done()
def boot():
    s=S(); s.rows(4,[(11,20)]*2,'gold'); s.rows(6,[(12,20)]*12+[(12,22),(12,25),(12,27),(12,28),(12,28)],'leather'); s.rows(23,[(11,29)]*3,'wood')
    s.poly([(13,17),(2,13),(1,8),(6,10),(4,4),(12,10)],'white'); s.line([(4,11),(12,15)],(21,)*4,1,edge=False); return s.done()

# Shots point right, because the game turns them.
def arrow():
    s=S(24,8); s.rows(3,[(3,18)]*2,'wood'); s.rows(1,[(17,18),(17,20),(17,22),(17,22),(17,20),(17,18)],'silver'); s.rows(1,[(1,4),(2,5),None,None,(2,5),(1,4)],'white'); return s.done()
def dagger():
    s=S(18,8); s.rows(2,[(7,13),(7,16),(7,16),(7,13)],'silver'); s.rows(1,[(5,6)]*6,'gold'); s.rows(3,[(1,4)]*2,'leather'); return s.done()
def spear():
    s=S(36,10); s.rows(4,[(1,25)]*2,'wood'); s.rows(2,[(26,28),(25,31),(25,34),(25,34),(25,31),(26,28)],'silver'); s.rows(3,[(22,24)]*4,'red'); return s.done()
def totem():
    """A wolf over a bird over a turtle, carved from one trunk. The bottom touches the ground."""
    s=S(32,48)
    s.poly([(10,6),(9,0),(14,4)],'steel'); s.poly([(21,6),(22,0),(17,4)],'steel')
    s.rows(4,[(9,22)]*11,'steel'); s.rows(11,[(12,19)]*5,'silver'); s.px(18,(12,8),(13,8),(18,8),(19,8)); s.px(INK,(15,11),(16,11),(13,14),(14,14),(15,14),(16,14),(17,14),(18,14))
    s.poly([(9,17),(1,14),(0,19),(3,23),(9,25)],'crimson'); s.poly([(22,17),(30,14),(31,19),(28,23),(22,25)],'crimson')
    s.rows(16,[(9,22)]*11,'orange'); s.px(INK,(12,19),(13,19),(18,19),(19,19),(12,20),(13,20),(18,20),(19,20)); s.poly([(13,21),(18,21),(16,25),(15,25)],'gold')
    s.rows(28,[(8,23)]*12,'leaf'); s.px(INK,(11,32),(12,32),(19,32),(20,32),(11,33),(12,33),(19,33),(20,33)); s.rows(36,[(11,20)]*2,(25,)*4,edge=False); s.px(19,(12,36),(19,36))
    s.rows(40,[(6,25)]*3+[(4,27)]*3,'rock'); return s.done()
def orb(mat,size=14):
    s=S(size,size); m=size/2-.5; s.ell(m,m,m-1,m-1,mat); s.ell(m,m,m*.45,m*.45,(M[mat][3],M[mat][3],19,19),edge=False); return s.done()
def fireball():
    """Bigger than a firebolt, with flames streaming behind it."""
    s=S(26,20); s.poly([(1,5),(9,4),(5,8),(0,10),(6,12),(3,15),(10,15),(16,18),(16,1),(8,2)],'red'); s.ell(16,9.5,8,8,'lava'); s.ell(17,9,4.5,4.5,(10,10,11,19),edge=False); return s.done()
def hammer():
    """A warhammer striking down, with its head at the bottom."""
    s=S(36,48); s.rows(1,[(15,20)]*3,'gold'); s.rows(4,[(16,19)]*26,'wood'); s.rows(26,[(14,21)]*3,'gold')
    s.rows(29,[(4,31)]+[(3,32)]*13+[(4,31)],'gold'); s.rows(31,[(9,10)]*11,(1,)*4,edge=False); s.rows(31,[(25,26)]*11,(1,)*4,edge=False)
    s.poly([(18,32),(22,36),(18,40),(14,36)],(19,)*4,edge=False); return s.done()
def falcon():
    """Diving to the lower right with its wings swept back."""
    s=S(40,40); s.poly([(14,14),(4,9),(7,7),(9,4)],'leather')
    for turn in(lambda x,y:(x,y),lambda x,y:(y,x)):
        s.poly([turn(*p) for p in((29,25),(29,13),(34,1),(22,8),(17,17),(22,23))],'brown'); s.line([turn(*p) for p in((22,18),(31,5))],(5,)*4,edge=False); s.line([turn(*p) for p in((26,20),(32,7))],(5,)*4,edge=False)
    s.poly([(11,14),(14,11),(29,23),(34,29),(34,34),(29,34),(23,29)],'fur'); s.line([(17,17),(28,28)],(19,)*4,2,edge=False)
    s.poly([(33,30),(38,38),(30,33)],'gold'); s.px(INK,(32,28),(33,28),(28,32),(28,33)); return s.done()
def missile():
    """Pointed, with a fading tail, so it differs from the round bolts."""
    s=S(18,10); s.poly([(1,4),(10,1),(16,4),(16,5),(10,8),(1,5)],(24,27,28,30)); s.rows(4,[(9,14)]*2,(19,)*4,edge=False); return s.done()
def note():
    s=S(14,16); s.g[:]=-1; s.rows(1,[(6,10),(6,11),(6,11),(6,7),(6,7),(6,7),(6,7),(6,7)],(19,)*4); s.rows(9,[(3,7),(2,7),(2,7),(3,6)],(19,)*4); return s
def pointer():
    s=S(16,16); s.g[:]=-1; s.rows(1,[(3,3+k) for k in(1,4,7,9,11,11,9,7,4,1)],(19,)*4,flat=3); s.rows(1,[(3,3+k) for k in(1,3,5,7,9,11,12,11,9,7,5,3,1)],(19,)*4,flat=3); return s

# The town
def gate():
    s=S(); s.poly([(2,31),(2,12),(7,5),(13,1),(18,1),(24,5),(29,12),(29,31)],'stone'); s.poly([(8,31),(8,14),(12,9),(19,9),(23,14),(23,31)],(25,25,25,27)); s.px(12,(12,18),(18,18)); s.px(29,(13,18),(19,18))
    for y in(8,14,20,26): s.rows(y,[[(3,6),(25,28)]],(25,)*4,edge=False)
    return s.done()
def anvil():
    s=S(); s.rows(15,[(6,29),(3,29),(3,28),(5,27),(8,25)],'steel'); s.rows(20,[(12,21)]*4,'iron'); s.rows(24,[(9,24)]*2+[(7,26)]*3,'iron'); s.line([(9,3),(19,11)],'wood',2); s.poly([(5,6),(10,1),(14,5),(9,10)],'steel'); s.px(10,(20,10),(23,8),(25,12)); s.px(11,(22,11),(19,8),(26,9)); return s.done()
def target():
    s=S(); s.line([(8,24),(4,30)],'wood',3); s.line([(23,24),(27,30)],'wood',3); s.ell(15.5,14.5,13,13,'red'); s.ell(15.5,14.5,9.5,9.5,'white'); s.ell(15.5,14.5,6.5,6.5,'red'); s.ell(15.5,14.5,3,3,'gold'); s.line([(17,13),(29,5)],'wood',2); s.poly([(27,2),(31,2),(30,8),(26,7)],'blue'); return s.done()
def banner():
    s=S(); s.rows(2,[(2,29)]*2,'wood'); s.rows(5,[(6,25)]*18+[[(6,14),(17,25)],[(6,13),(18,25)],[(6,11),(20,25)],[(6,9),(22,25)],[(6,7),(24,25)]],'crimson'); s.poly([(10,18),(9,9),(13,13),(15.5,8),(18,13),(22,9),(21,18)],'gold'); s.px(18,(15,15),(16,15)); return s.done()
def mug():
    s=S(); s.rows(12,[(22,28),(23,29),(26,29),(26,29),(26,29),(26,29),(26,29),(26,29),(23,29),(22,28)],'steel'); s.rows(8,[(5,22)]*21,'wood'); s.rows(12,[(5,22)]*2,'steel'); s.rows(23,[(5,22)]*2,'steel')
    for x in(10,16): s.rows(14,[(x,x)]*9,(25,)*4,edge=False)
    s.rows(3,[(8,12),(6,20),(4,23),(4,23),(4,23),(5,22),(6,9)],'white'); return s.done()
def board():
    s=S(); s.rows(7,[[(4,6),(25,27)]]*24,'wood'); s.poly([(1,8),(15,1),(16,1),(30,8),(30,10),(1,10)],'leather'); s.rows(11,[(2,29)]*14,'wood')
    s.rows(13,[(5,12)]*9,'bone'); s.rows(12,[(15,20)]*6,'white'); s.rows(14,[(22,27)]*8,'bone'); s.rows(19,[(15,20)]*4,'bone')
    for y,a,b in((16,6,11),(18,6,10),(14,16,19),(17,23,26),(19,23,25),(21,16,19)): s.rows(y,[(a,b)],(5,)*4,edge=False)
    s.px(8,(8,13),(9,13),(17,12),(24,14),(25,14)); s.px(10,(17,19)); return s.done()

# In the order of PickupType. The rest is looked up by name.
PICKUPS=dict(Coins=coins,Potion=potion,Might=might,Haste=haste,Shield=shield,Magnet=magnet,Hourglass=hourglass)
# In the order of BlessingKind. Four look like the boost that does something similar.
BLESSINGS=dict(War=might,Swiftness=haste,Stone=shield,Life=heart,Renewal=leaf,Insight=hourglass,Wind=boot)
THINGS=dict(Altar=altar,SpentAltar=lambda:altar(True),Idol=idol,SpentIdol=lambda:idol(True),Chest=chest,GoldenChest=lambda:chest(True),OpenChest=lambda:chest(False,True),TrappedChest=lambda:chest(trapped=True),TrappedGoldenChest=lambda:chest(True,trapped=True),Cage=cage,OpenCage=lambda:cage(True),Gate=exitgate,GateIcon=gateicon,Hoard=hoard,Gem=gem,BigGem=biggem,
    Arrow=arrow,Dagger=dagger,Spear=spear,Firebolt=lambda:orb('lava'),Frostbolt=lambda:orb('blue'),ShadowBolt=lambda:orb('purple'),Missile=missile,Fireball=fireball,Hammer=hammer,Falcon=falcon,
    EnemyShot=lambda:orb('red',12),WebShot=lambda:orb('white',12),Note=note,Pointer=pointer,
    TownGate=gate,TownAnvil=anvil,TownTarget=target,TownBanner=banner,TownMug=mug,TownBoard=board)
