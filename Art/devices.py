"""What the maps for depth 10, 15 and 20 have: things to use, what rolls through their halls, and floor that moves."""
from canvas import *
import scenery # adds marble and other stones
import math, random

def shadow(s,cx,cy,rx,ry): s.ell(cx,cy,rx,ry,(24,)*4,edge=False)
def seal(i):
    """A round stone with a rune that binds the dead to their king. The second one is broken."""
    s=S(64,60); shadow(s,31.5,50,29,8); s.ell(31.5,40,28,15,'stone'); s.ell(31.5,34,28,15,'marble'); s.ell(31.5,34,23,11.5,(25,)*4 if i else (24,24,23,23))
    if i==0:
        s.ell(31.5,34,17,8,(21,)*4,edge=False); s.ell(31.5,34,14,6,(24,)*4,edge=False)
        s.poly([(31,4),(39,14),(31,32),(23,14)],(20,28,21,21)); s.px(20,(29,12),(30,11),(29,13))
        for x,y in((12,33),(50,33),(31,42),(20,40),(42,40)): s.ell(x,y,1.6,1.3,(20,)*4,edge=False)
    else:
        s.line([(14,28),(28,34),(24,42)],(23,)*4,2,edge=False); s.line([(28,34),(47,29)],(23,)*4,2,edge=False)
        for x,y in((22,31),(38,36),(32,28)): s.poly([(x,y-4),(x+5,y),(x,y+3),(x-4,y)],'marble')
    return s.done()
def clutch(i):
    """Eggs in a bed of silk: whole, about to hatch, and empty."""
    s=S(60,48); shadow(s,29.5,41,27,6); s.ell(29.5,36,27,9,'silver'); eggs=[(14,30,8,10),(45,30,8,10),(29,33,10,12),(22,20,8,10),(38,20,8,10)]
    for x,y,a,b in eggs[3:]+eggs[:3]:
        if i<2:
            s.ell(x,y,a,b,'bone'); s.ell(x+1,y+2,a*.5,b*.5,(7,8,8,9) if i else (5,5,6,6),edge=False); s.px(20,(int(x-a*.4),int(y-b*.5)))
            if i: s.line([(x-4,y-4),(x,y-1),(x-1,y+4)],(25,)*4,1,edge=False)
        else:
            s.ell(x,y+4,a*.85,b*.5,(24,24,25,25)); s.poly([(x-a+1,y+3),(x-a*.4,y-2),(x,y+4),(x+a*.5,y-3),(x+a-1,y+3),(x+a*.6,y+9),(x-a*.6,y+9)],'bone')
    for x0,x1 in((3,20),(38,56)): s.line([(x0,40),((x0+x1)//2,35),(x1,43)],(20,)*4,1,edge=False)
    return s.done()
def choir(i):
    """A singing crystal as high as a hero. The second one rests."""
    s=S(56,84); m='steel' if i else (24,17,18,19); shadow(s,27.5,76,25,6); s.ell(27.5,72,24,8,'stone')
    for p in([(9,40),(16,34),(21,44),(20,72),(11,72)],[(46,36),(39,30),(34,42),(36,72),(45,72)],[(27,3),(37,18),(35,72),(20,72),(18,18)]): s.poly(p,m)
    if not i:
        s.line([(25,16),(23,56)],(20,)*4,2,edge=False); s.line([(14,44),(14,62)],(20,)*4,1,edge=False); s.line([(41,40),(41,60)],(20,)*4,1,edge=False)
        for x,y in((6,18),(48,12),(51,24)): s.px(20,(x,y),(x-1,y),(x+1,y),(x,y-1),(x,y+1))
    return s.done()
def lever(i):
    s=S(52,56); shadow(s,25.5,50,23,5); s.rows(36,[(6,45)]*13,'iron'); s.rows(32,[(9,42)]*6,'stone'); s.rows(34,[(14,37)]*2,(25,)*4)
    x=10 if i==0 else 42; s.line([(26,36),(x,10)],'steel',5); s.ell(x,9,6,6,'crimson' if i==0 else 'green'); return s.done()
def sluice(i):
    """A wheel on a wooden gate."""
    s=S(68,68); shadow(s,33.5,62,31,5)
    for x in(4,56): s.rows(10,[(x,x+7)]*51,'wood')
    s.rows(12,[(2,65)]*7,'fur')
    for k in range(5): s.rows((30 if i==0 else 20)+k*6,[(12,55)]*6,'brown')
    s.ell(33.5,30,17,17,'iron'); s.ell(33.5,30,12,12,(25,)*4)
    for k in range(3):
        a=k*math.pi/3+(.5 if i else 0); s.line([(33.5-15*math.cos(a),30-15*math.sin(a)),(33.5+15*math.cos(a),30+15*math.sin(a))],'iron',4)
    s.ell(33.5,30,4.5,4.5,'gold'); return s.done()
def boulder(f):
    s=S(72,72); s.ell(35.5,35.5,33,33,'brown'); a0=f*math.pi/2
    for r,a,q in((20,0,6),(17,1.9,5),(23,3.4,4.5),(9,4.6,5),(24,5.2,5)):
        x,y=35.5+r*math.cos(a+a0),35.5+r*math.sin(a+a0); s.ell(x,y,q*1.2,q,(6,6,6,5),edge=False)
    for r,a in((13,.9),(25,2.6)):
        x,y=35.5+r*math.cos(a+a0),35.5+r*math.sin(a+a0); s.line([(x-6,y-3),(x,y+1),(x+5,y-2)],(6,)*4,2,edge=False)
    return s.done()
def crest(f):
    """A piece of a wave as wide as a cell. Next to each other they make one long wave."""
    s=S(32,44)
    top=[round(9+4*math.sin((x/32+f/4)*2*math.pi)) for x in range(32)]
    for x in range(32):
        t=top[x]
        for y in range(t,44): s.g[y,x]=19 if y<t+4 else 18 if y<t+9 else 17 if y<34 else 16
        if (x*7+f*9)%16<6: s.g[t+6:t+8,x]=19
        if (x*5+f*13)%23<5: s.g[24:26,x]=18
        for y in range(39+(x+f*3)%4,44): s.g[y,x]=-1
    return s
def ball():
    s=S(44,44); s.ell(21.5,21.5,19,19,'iron'); s.ell(15,14,5,4,(21,)*4,edge=False); return s.done()
def muzzle(i):
    """The mouth of a cannon, seen from above. Points up, the game turns it."""
    s=S(64,72); s.rows(26,[(8,55)]*40,'wood')
    for x in(3,52): s.rows(34,[(x,x+8)]*26,'brown')
    s.poly([(20,6),(43,6),(48,62),(15,62)],'iron'); s.rows(4,[(16,47)]*8,'iron'); s.rows(5,[(22,41)]*5,(25,)*4 if i==0 else (9,10,10,11)); s.rows(40,[(16,47)]*4,'gold'); return s.done()
def turned(g,way): return np.rot90(g,way).copy() # 0 right, 1 up, 2 left, 3 down
def belt(way,f):
    """Plates with arrows, four steps until the pattern repeats."""
    g=np.full((32,32),23,np.int8)
    for x in range(32):
        u=(x-f*4)%16
        if u==0: g[:,x]=25
        if u==1: g[:,x]=22
    for y in range(32):
        d=abs(y-15.5)
        for k in range(2):
            x=int((k*16+10-d*.7+f*4)%32)
            if d<8: g[y,x]=10; g[y,(x-1)%32]=1
    return turned(g,way)
def river(way,f):
    """Water that runs: long bands that wind along with the current, and foam on some of them. Lighter than the water nobody can cross."""
    g=np.full((32,32),15,np.int8)
    for k,(y0,p,thick) in enumerate(((2,0,3),(8,2.1,2),(13,4,4),(20,1.2,2),(26,5.1,3))):
        for x in range(32):
            u=(x-f*8)%32; y=round(y0+1.6*math.sin(u/32*2*math.pi+p))
            for t in range(thick): g[(y+t)%32,x]=16 if k%2 else 14
            if (u+k*11)%32<17: g[y%32,x]=17
            if (u+k*11)%32 in range(3,9) and k%2==0: g[y%32,x]=18 if k else 20
    return turned(g,way)
def bank(sides):
    """The rim of a river or of ice on some sides: 1 up, 2 right, 4 down, 8 left. Pale, because the game colours it."""
    g=np.full((32,32),-1,np.int8); yy,xx=np.mgrid[0:32,0:32]; far=np.full((32,32),99.)
    for bit,d in((1,yy),(2,31-xx),(4,31-yy),(8,xx)):
        if sides&bit: far=np.minimum(far,d)
    # Two sides that meet have a round corner.
    for a,b,d,e in((1,2,yy,31-xx),(2,4,31-xx,31-yy),(4,8,31-yy,xx),(8,1,xx,yy)):
        if sides&a and sides&b: near=(d<9)&(e<9); far=np.where(near,np.minimum(far,9-np.hypot(9-d,9-e)),far)
    g[far<5]=24
    if sides&1: g[(yy<8)&(far>=5)&(far<8)]=24
    g[far<4]=22; g[far<3]=21; g[(far<3)&((xx+yy*3)%11<2)]=23; g[far<1]=20
    return g
def bankcorner(k):
    """Where the rim turns inwards: upper left, upper right, lower left, lower right."""
    yy,xx=np.mgrid[0:32,0:32]; far=np.hypot(xx,yy); g=np.full((32,32),-1,np.int8); g[far<5]=24; g[far<4]=22; g[far<3]=21; g[far<1]=20
    if k%2: g=g[:,::-1]
    if k>1: g=g[::-1]
    return g.copy()
def ice():
    g=np.full((64,64),21,np.int8); rnd=random.Random(3)
    for k in range(9):
        x,y,w=rnd.randint(0,63),rnd.randint(0,63),rnd.randint(8,20)
        for i in range(w):
            for t in range(2): g[(y-i)%64,(x+i+t)%64]=19 if k%2 else 20
    for k in range(3):
        x,y=rnd.randint(0,63),rnd.randint(0,63)
        for i in range(16):
            g[int(y)%64,int(x)%64]=22; x+=rnd.choice((0,1,1)); y+=rnd.choice((-1,0,1,1))
    return g
def portal(f):
    """Pale, because the game gives each pair a colour of its own."""
    s=S(84,84); s.ell(41.5,41.5,40,40,'stone'); s.ell(41.5,41.5,33,33,(25,)*4)
    yy,xx=np.mgrid[0:84,0:84]; dx,dy=xx-41.5,yy-41.5; r=np.hypot(dx,dy); a=np.arctan2(dy,dx)
    v=np.sin(a*3+r*.28-f*math.pi/2); inside=r<32
    s.g[inside&(v>.1)]=21; s.g[inside&(v>.65)]=20; s.g[inside&(r<6)]=20
    for k in range(8): s.ell(41.5+36.5*math.cos(k*math.pi/4),41.5+36.5*math.sin(k*math.pi/4),3,3,'silver')
    return s
def sun():
    """The lens of the great lamp, set in the floor."""
    s=S(96,96); s.ell(47.5,47.5,46,46,'marble'); s.ell(47.5,47.5,40,40,(24,)*4)
    for k in range(12):
        a=k*math.pi/6; b=.16; R=39 if k%2==0 else 31
        s.poly([(47.5+R*math.cos(a),47.5+R*math.sin(a)),(47.5+18*math.cos(a+b*2),47.5+18*math.sin(a+b*2)),(47.5+18*math.cos(a-b*2),47.5+18*math.sin(a-b*2))],'gold')
    s.ell(47.5,47.5,19,19,'gold'); s.ell(47.5,47.5,13,13,(10,11,11,20)); return s
class Flat:
    def __init__(f,g): f.g=g; f.h,f.w=g.shape
DEVICES=dict(Seal=[seal(0),seal(1)],Clutch=[clutch(i) for i in range(3)],Choir=[choir(0),choir(1)],Lever=[lever(0),lever(1)],Sluice=[sluice(0),sluice(1)],
 Boulder=[boulder(f) for f in range(4)],Crest=[crest(f) for f in range(4)],Ball=[ball()],Muzzle=[muzzle(0),muzzle(1)],Portal=[portal(f) for f in range(4)],Sun=[sun()],
 Belt=[Flat(belt(w,f)) for w in range(4) for f in range(4)],River=[Flat(river(w,f)) for w in range(4) for f in range(4)],Ice=[Flat(ice())],Bank=[Flat(bank(i)) for i in range(1,16)],BankCorner=[Flat(bankcorner(i)) for i in range(4)])
TILES=('Belt','River','Ice')
def foot(name,s): return (s.w/2,3) if name in('Seal','Clutch','Choir','Lever','Sluice','Crest') else (s.w/2,s.h/2)
if __name__=='__main__':
    im=Image.new('RGB',(700,430),(58,68,102)); x=y=4; row=0
    for n,v in DEVICES.items():
        for f in v:
            if x+f.w>696: x=4; y+=row+4; row=0
            t=S(f.w,f.h); t.g=f.g; im.paste(t.img(),(x,y),t.img()); x+=f.w+(0 if n=='Crest' else 4); row=max(row,f.h)
        x+=6
    im.resize((im.width*2,im.height*2),0).save('/tmp/devices.png')
