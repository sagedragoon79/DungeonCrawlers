"""What the five dungeons look like further down. Every five depths have their own stone, their own things on the floor, and other lights on the walls.
The first look is the one in scenery.py. The others change its colours and put something on top."""
from canvas import *
from scenery import KINDS,floor,wall,blobs
from passages import walltop
import random

# For each dungeon and each look after the first: old colour to new colour, for the floor and for the walls.
FLOORS=dict(
 Crypt=[{},{24:15,23:14},{24:6,23:5},{24:25,25:24,23:27}],
 Caverns=[{24:15,23:14},{23:16},{24:25,23:24,25:6},{23:27,25:25}],
 Forge=[{6:24,5:23,0:4,7:5,9:31},{5:7},{6:24,5:25,0:23,7:23,9:22},{6:25,5:27,25:24,0:17,7:16,9:18}],
 Marsh=[{14:13,24:25},{15:24,14:27,24:25,23:27},{15:25,14:15,24:24,23:23},{15:6,14:5,24:25,23:5}],
 Sanctum=[{21:22},{24:25,23:24,22:16,21:17,25:25},{23:24,24:25,22:23,21:20},{24:25,23:6,22:5,21:3}])
WALLS=dict(
 Crypt=[{},{23:15,22:14},{24:6,23:5,22:31},{24:25,23:24,22:27}],
 Caverns=[{23:15,22:14},{23:16,22:17,6:24},{23:24,22:23,6:25},{23:24,22:27,6:27}],
 Forge=[{6:24,5:23,4:22},{4:0},{6:25,5:24,4:23},{6:25,5:24,4:27}],
 Marsh=[{15:6,14:5,13:13},{15:24,14:27,13:28},{15:25,14:24,13:15},{15:25,14:6,13:5}],
 Sanctum=[{},{24:24,23:16,22:22,21:21},{23:25,22:24,21:23,24:25},{24:6,23:5,22:4,21:3}])
LOOKS=4

def recolored(g,change):
    o=g.copy()
    for a,b in change.items(): o[g==a]=b
    return o
def cracks(g,r,n,c,length=16):
    for _ in range(n):
        a,b=r.integers(0,128,2)
        for _ in range(length): g[b%128,a%128]=c; a+=int(r.integers(-1,2)); b+=int(r.integers(0,2))
def dots(g,r,n,c,w=1):
    for _ in range(n): a,b=r.integers(0,128-w,2); g[b,a:a+w]=c
def ripples(g,r,n,water,light):
    blobs(g,r,n,(5,12),water)
    for _ in range(n*3):
        a,b=r.integers(0,120,2)
        if (g[b,a:a+5]==water).all(): g[b,a:a+5]=light
def roots(g,r,n,c,edge):
    for _ in range(n):
        a,b=map(float,r.integers(0,128,2)); t=r.random()*6.28
        for i in range(46):
            x,y=int(a)%128,int(b)%128; w=2 if i<24 else 1
            for k in range(w): g[(y+k)%128,x]=c
            g[(y+w)%128,x]=edge; a+=np.cos(t); b+=np.sin(t); t+=(r.random()-.5)*.6
def ground(kind,look):
    g=recolored(floor(kind,3+look).g,FLOORS[kind][look-1]); r=np.random.default_rng(look*7+len(kind))
    if kind=='Crypt':
        if look==1: blobs(g,r,7,(3,8),6); cracks(g,r,12,25); dots(g,r,14,23,2)
        if look==2: ripples(g,r,9,24,23); dots(g,r,20,14,2)
        if look==3: dots(g,r,30,31,2); dots(g,r,16,2); cracks(g,r,6,25)
        if look==4:
            for x,y in((16,16),(80,48),(48,80),(112,112)):
                for d in range(-4,5): g[(y+d)%128,(x+4-abs(d))%128]=5; g[(y+d)%128,(x-4+abs(d))%128]=5
                g[y,x]=10
    if kind=='Caverns':
        if look==1: dots(g,r,60,14,2); dots(g,r,16,13)
        if look==2: dots(g,r,24,17,2); dots(g,r,9,18)
        if look==3: cracks(g,r,16,24,24)
        if look==4: cracks(g,r,18,22,26); dots(g,r,12,28)
    if kind=='Forge':
        if look==1: blobs(g,r,6,(2,6),25); dots(g,r,30,22,2)
        if look==2: cracks(g,r,14,5,20); cracks(g,r,5,4,8)
        if look==3: blobs(g,r,12,(3,9),23); dots(g,r,40,22)
        if look==4: dots(g,r,26,17); dots(g,r,9,18); dots(g,r,5,19)
    if kind=='Marsh':
        if look==1: ripples(g,r,7,24,23); roots(g,r,4,5,25)
        if look==2: dots(g,r,40,28); dots(g,r,14,29); blobs(g,r,5,(2,4),27)
        if look==3: ripples(g,r,8,24,23); cracks(g,r,8,15)
        if look==4: roots(g,r,12,5,25); roots(g,r,3,4,25)
    if kind=='Sanctum':
        if look==1: cracks(g,r,20,25,20); dots(g,r,40,14,2); dots(g,r,12,13)
        if look==2: cracks(g,r,12,22,14); dots(g,r,14,17)
        if look==3: dots(g,r,26,22); dots(g,r,8,20); dots(g,r,3,19)
        if look==4: dots(g,r,18,4); dots(g,r,4,10)
    return g
def side(kind,look):
    g=recolored(wall(kind).g,WALLS[kind][look-1]); r=np.random.default_rng(look+len(kind))
    if look==1: # something broke out of it
        a=int(r.integers(6,20)); g[4:9,a:a+7]=25; g[6:8,a+1:a+5]=24
    if look==2:
        c=dict(Crypt=14,Caverns=18,Forge=9,Marsh=29,Sanctum=20)[kind]
        for x in range(1,31,4): h=int(r.integers(2,9)); g[0:h,x]=c
    if look==3:
        if kind=='Crypt':
            for x in(7,23): g[8:14,x-3:x+4]=2; g[14:16,x-2:x+3]=31; g[10:12,x-2:x]=25; g[10:12,x+1:x+3]=25
        else:
            for x in(5,17,27): g[:,x]=25
    if look==4:
        c=dict(Crypt=10,Caverns=28,Forge=18,Marsh=4,Sanctum=11)[kind]; g[15:17,::4]=c; g[14,2::8]=c
    return g
def top(kind,look):
    g=recolored(walltop(kind).g,WALLS[kind][look-1])
    # Where the floor is as dark as rock, the walls are lighter, or nobody could tell them apart.
    return recolored(g,{25:24,24:23,6:23}) if look==4 and kind in('Crypt','Forge') else g

# Lies around. Nobody stumbles over it, so it stays low and dull.
def rubble(s,r,mat):
    for _ in range(6): x,y=r.randint(6,33),r.randint(14,32); s.ell(x,y,r.randint(2,5),r.randint(2,3),mat)
def pool(s,r,c,light):
    s.ell(19,22,r.randint(12,16),r.randint(6,8),(25,)*4,edge=False); s.ell(19,22,13,5.5,(c,)*4,edge=False)
    for y in(19,23,25): x=r.randint(10,20); s.g[y,x:x+r.randint(3,7)]=light
def bonepile(s,r):
    for _ in range(4): x,y,a=r.randint(8,26),r.randint(16,30),r.randint(-4,4); s.line([(x,y),(x+8,y+a)],'bone',2)
    if r.random()<.7: x=r.randint(12,26); s.ell(x,16,5,4.5,'bone'); s.px(25,(x-2,16),(x-1,16),(x+2,16),(x+1,16),(x,19))
def rune(s,r,c,light):
    s.ell(19,20,16,12,(c,)*4,edge=False); s.ell(19,20,13.5,9.8,(25,)*4,edge=False); s.line([(19,10),(28,25),(9,25),(19,10)],(c,)*4,1,edge=False); s.ell(19,20,2,1.6,(light,)*4,edge=False)
def caps(s,r,mat):
    for _ in range(4): x,y=r.randint(6,32),r.randint(12,30); s.rows(y,[(x-1,x)]*4,'bone'); s.ell(x-.5,y-1,3.5,2.4,mat)
def shards(s,r,mat):
    for _ in range(4): x,y,h=r.randint(7,31),r.randint(20,32),r.randint(6,14); s.poly([(x-3,y),(x-1,y-h),(x+3,y)],mat)
def webs(s,r,c):
    for k in range(8): t=k*.785; s.line([(19,20),(19+17*np.cos(t),20+13*np.sin(t))],(c,)*4,1,edge=False)
    for q in(.35,.65,.92): p=[(19+17*q*np.cos(k*.785),20+13*q*np.sin(k*.785)) for k in range(9)]; s.line(p,(c,)*4,1,edge=False)
def seam(s,r,a,b):
    x,y=4,r.randint(14,24); p=[(x,y)]
    while x<34: x+=r.randint(4,8); y+=r.randint(-5,5); p.append((x,max(8,min(32,y))))
    s.line(p,(a,)*4,4,edge=False); s.line(p,(b,)*4,1,edge=False)
def log(s,r):
    d=r.choice((-5,4)); s.line([(6,22-d),(32,22+d)],'wood',7); s.ell(32,22+d,2.6,3.6,'fur'); s.ell(14,17-d//2,3,1.6,'leaf')
def slab(s,r):
    s.poly([(8,12),(28,9),(33,28),(12,32)],'stone'); s.line([(14,15),(20,22),(17,30)],(25,)*4,1,edge=False)
def heap(s,r,mat): s.ell(19,26,14,6,mat); s.ell(16,21,8,5,mat)
def stem(s,r):
    p=[(3,r.randint(12,28))]
    for x in(12,20,28,36): p.append((x,r.randint(10,30)))
    s.line(p,'leather',4); s.line(p[1:3]+[(24,6)],'leather',2)
def stump(s,r):
    for x in(12,20,27): h=r.randint(4,10); s.rows(28-h,[(x-2,x+2)]*h,'bone'); s.ell(x,29,4,1.6,'bone')
DECALS=dict(
 Crypt=[lambda s,r:rubble(s,r,'stone'),slab,lambda s,r:pool(s,r,24,22),bonepile,lambda s,r:rune(s,r,6,5)],
 Caverns=[lambda s,r:webs(s,r,23),lambda s,r:caps(s,r,'green'),lambda s,r:shards(s,r,'blue'),lambda s,r:webs(s,r,22),lambda s,r:caps(s,r,'purple')],
 Forge=[lambda s,r:heap(s,r,'night'),lambda s,r:rubble(s,r,'iron'),lambda s,r:seam(s,r,25,5),lambda s,r:heap(s,r,'iron'),lambda s,r:rune(s,r,24,16)],
 Marsh=[lambda s,r:caps(s,r,'brown'),log,lambda s,r:caps(s,r,'purple'),lambda s,r:pool(s,r,24,23),stem],
 Sanctum=[stump,lambda s,r:rubble(s,r,'marble'),lambda s,r:shards(s,r,'silver'),lambda s,r:rune(s,r,24,22),lambda s,r:rune(s,r,5,4)])
def decal(kind,look,i):
    s=S(40,38); DECALS[kind][look](s,random.Random(i*31+look*5+len(kind))); return s.g

def lamp(kind,f):
    """Hangs on a wall. Four frames."""
    s=S(32,40); w=(0,1,0,-1)[f]
    if kind=='Crypt':
        s.poly([(12,22),(19,22),(17,36),(14,36)],'wood'); s.rows(21,[(10,21)]*3,'iron'); s.ell(15.5+w*.5,14,4.5,7,'lava'); s.ell(15.5,16,2,3.5,(11,)*4,edge=False); s.px(11,(15+w,5-abs(w)))
    if kind=='Caverns':
        for x,y,q in((9,26,5),(20,20,6),(17,31,4)): s.ell(x,y,q,q*.62,'teal'); s.g[int(y),x-2:x+2]=18 if (f+x)%4 else 19
    if kind=='Forge':
        s.ell(15.5,22,13,11,'iron'); s.ell(15.5,23,9,8,'lava'); s.ell(15.5+w,25,5,4,(11,)*4,edge=False)
        for x in(9,15,21): s.rows(13,[(x,x+1)]*18,'iron')
    if kind=='Marsh':
        s.line([(15,2),(15,12)],'iron',1); s.rows(12,[(11,20)]*2,'iron'); s.rows(14,[(10,21)]*13,(14,13,12,12)); s.rows(27,[(9,22)]*3,'iron'); s.ell(15.5,21+w*.5,2.8,4,(11,)*4,edge=False)
    if kind=='Sanctum':
        s.rows(28,[(6,25)]*3,'silver')
        for x,h in((8,8),(15,13),(22,8)): s.rows(28-h,[(x-1,x+2)]*h,'bone'); s.ell(x+.5+w*.4,25-h,2,4,(16,17,18,19))
    return s.g
def all_depths():
    for k in KINDS:
        for n in range(1,LOOKS+1): yield f'Floor/{k}/{n}',[ground(k,n)],(64,64),True; yield f'Wall/{k}/{n}',[side(k,n)],(16,16),True; yield f'WallTop/{k}/{n}',[top(k,n)],(16,16),True
        for n in range(LOOKS+1): yield f'Decal/{k}/{n}',[decal(k,n,i) for i in range(3)],(20,19),False
        yield f'Lamp/{k}',[lamp(k,f) for f in range(4)],(16,20),False
if __name__=='__main__':
    # Every look as a little piece of dungeon, one dungeon in each row.
    o=np.zeros((5*232,5*264),np.int8)+25
    for a,k in enumerate(KINDS):
        for n in range(5):
            f=floor(k).g if n==0 else ground(k,n); w=wall(k).g if n==0 else side(k,n); t=walltop(k).g if n==0 else top(k,n)
            q=np.tile(f,(2,3))[:228,:260].copy(); q[:32]=np.tile(t,(1,9))[:,:260]; q[32:64]=np.tile(w,(1,9))[:,:260]
            def put(g,x,y): m=g>=0; q[y:y+g.shape[0],x:x+g.shape[1]][m]=g[m]
            put(lamp(k,0),110,26)
            for i,(x,y) in enumerate(((30,90),(150,120),(80,170))): put(decal(k,n,i),x,y)
            o[a*232:a*232+228,n*264:n*264+260]=q
    Image.fromarray(PAL[o]).resize((5*264,5*232),0).save('/tmp/looks.png')
