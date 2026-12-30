"""What enemies throw at the party, and the marks on the floor that warn of it.

Every shot of an enemy has a red rim, whatever it is made of, so nobody takes it for one of the party's. The strips
called Edge, Cracks, Ripple, Lane, DashLane and Swipe are grey, and the game colours them."""
import numpy as np
from canvas import PAL
RIM=8
def blank(w,h): return np.zeros((h,w,4),np.uint8)
def put(a,m,i): a[m,:3]=PAL[i]; a[m,3]=255
def around(m):
    f=np.pad(m,1); return (f[:-2,1:-1]|f[2:,1:-1]|f[1:-1,:-2]|f[1:-1,2:])&~m
def rim(a,color=RIM): put(a,around(a[...,3]>0),color); return a
def tidy(a):
    m=a[...,3]>0; f=np.pad(m,1).astype(int); a[m&(f[:-2,1:-1]+f[2:,1:-1]+f[1:-1,:-2]+f[1:-1,2:]==0)]=0; return a

# Shots fly to the right. Their middle, which is what hits, is at HEART.
W,H=30,18; HEART=(20,9)
def grid(): y,x=np.mgrid[:H,:W]+.5; return x-HEART[0],y-HEART[1]
def comet(f,colors,heart,wobble=1.,length=17,size=6.):
    """A glowing ball with a tail that flickers behind it."""
    a=blank(W,H); dx,dy=grid(); back=np.clip(-dx/length,0,1)
    wave=np.sin(back*7-f*np.pi/2)*2.2*back*wobble
    half=np.where(dx<=0,size*(1-back)**.8*(1+.25*np.sin(back*11-f*np.pi/2+1)),np.sqrt(np.clip(size**2-dx**2,0,None)))
    v=np.abs(dy-wave)/np.maximum(half,.01); inside=(v<1)&(dx>-length)&(half>.7)
    heat=v*.75+back*.75
    for limit,c in reversed(list(zip((.3,.62,.95,9),colors))): put(a,inside&(heat<=limit),c)
    heart(a,dx,dy,f); return rim(tidy(a))
def ember(f):
    def heart(a,dx,dy,f): put(a,np.hypot(dx-.6,dy)<2.6+(f%2)*.5,19)
    return comet(f,(11,10,9,7),heart)
def soul(f):
    """A small ghost: two dark eyes in a pale light. Pink, because the party's frost is blue."""
    def heart(a,dx,dy,f):
        put(a,np.hypot(dx-.4,dy)<3.6,19)
        for s in(-1,1): put(a,(np.abs(dx-1.5)<1)&(np.abs(dy-s*1.6)<.8),24)
    return comet(f,(19,30,29,28),heart,1.6)
def bog(f):
    """A blob of slime that wobbles and drips."""
    a=blank(W,H); dx,dy=grid(); s=np.sin(f*np.pi/2)*.8
    put(a,(dx/(6+s))**2+(dy/(6-s))**2<1,13); put(a,((dx-.8)/(4.4+s))**2+((dy+.8)/(4.2-s))**2<1,12); put(a,((dx-1.5)/2)**2+((dy+2)/1.4)**2<1,11)
    for back,r in((9+f*.8,2.2),(13+f,1.3)): put(a,np.hypot(dx+back,dy-np.sin(f*1.6+back))<r,13)
    return rim(a,26)
def bone(f):
    """A thigh bone that tumbles."""
    a=blank(W,H); dx,dy=grid(); t=f*np.pi/4; u,v=dx*np.cos(t)+dy*np.sin(t),dy*np.cos(t)-dx*np.sin(t)
    m=(np.abs(u)<5)&(np.abs(v)<1.5)
    for e in(-1,1):
        for s in(-1,1): m|=np.hypot(u-e*5,v-s*1.7)<2.1
    put(a,m,2); put(a,m&(dx+dy<-.5),19); put(a,m&(dx+dy>3.4),31); return rim(a)
def web(f):
    """A net of silk that spins open."""
    a=blank(W,H); dx,dy=grid(); r=np.hypot(dx,dy); t=np.degrees(np.arctan2(dy,dx))+f*15
    near=np.abs((t+30)%60-30); put(a,r<5.7,23)
    put(a,(r<5.7)&(near*np.pi/180*np.maximum(r,1)<.75),19)
    for ring in(2.9,5.1): put(a,np.abs(r-ring-np.cos(np.radians(near*6))*.35)<.55,20)
    put(a,r<1.3,19)
    return rim(a)
def dart(f):
    """An archer's arrow of bone with a glowing head."""
    a=blank(W,H); dx,dy=grid(); ay=np.abs(dy)
    put(a,(ay<1)&(dx>-11)&(dx<4),2); put(a,(ay<1)&(dx>-11)&(dx<4)&(dy>0),31)
    put(a,(ay<3)&(dx>-12)&(dx<-6)&((dx+ay).astype(int)%2==0),29); put(a,(ay<3.4)&(dx>=2)&(ay<(8-dx)*.62),10); put(a,(dx>=3)&(ay<(7-dx)*.4),19)
    return rim(a,RIM if f%2==0 else 26)
def scream(f):
    """Three curved waves, one behind the other, that swell and shrink."""
    a=blank(W,H); dx,dy=grid(); s=np.sin(f*np.pi/2)*.8
    for x,r,c in((-9,4.2,27),(-4,6.2,28),(1.5,8+s,19)):
        d=np.hypot(dx-x+r*.8,dy); put(a,(np.abs(d-r)<1.25)&(dx>x-r*.55),c)
    return rim(a)
def light(f):
    """A splinter of light with four points."""
    a=blank(W,H); dx,dy=grid(); s=1+(f%2)*.18
    put(a,(np.abs(dy)<2.2*(1+dx/17))&(dx<0)&(dx>-14+f%2*2),10)
    star=(np.abs(dx/(8*s))**.62+np.abs(dy/(7.4*s))**.62)<1; put(a,star,11); put(a,(np.abs(dx/5)**.7+np.abs(dy/4.4)**.7)<1,19)
    return rim(tidy(a))
SHOTS=dict(Arrow=dart,Web=web,Bone=bone,Ember=ember,Bog=bog,Soul=soul,Scream=scream,Light=light)

# Marks on the floor. Each is drawn for a few radii, in hundredths of a unit.
EDGES=(95,100,130,160,180,220,230,250,300); CRACKS=(95,100,130,160,180); RIPPLES=(130,230)
def disc(size):
    R=round(size*.32); y,x=np.mgrid[:2*R,:2*R]+.5; dx,dy=x-R,R-y; return R,dx,dy,np.hypot(dx,dy),np.degrees(np.arctan2(dy,dx))%360
def shade(a,m,g,alpha=255): a[m,:3]=g; a[m,3]=alpha
def edge(size):
    """A solid line with teeth that point at the middle. Wide circles have a wider line, to stand out as much as small ones."""
    R,dx,dy,r,t=disc(size); a=blank(2*R,2*R); d=R-r; line=min(6,max(3,round(R*.085))); n=max(8,round(2*np.pi*R/26)); step=360/n
    side=np.abs((t+step/2)%step-step/2)*np.pi/180*r
    tooth=(d>=line)&(d<line+6.5)&(side<(line+6.5-d)*.62)
    shade(a,(d>=0)&(d<line+1),90); shade(a,(d>=0)&(d<line),255); shade(a,tooth,255); return [a]
def branches(size):
    rng=np.random.default_rng(size); R=round(size*.32); lines=[]; n=5+R//24; start=rng.random()*360
    def grow(x,y,way,length,at,wide):
        while length>0:
            step=min(length,3+rng.random()*4); way+=rng.normal(0,24); nx,ny=x+np.cos(np.radians(way))*step,y+np.sin(np.radians(way))*step
            lines.append((x,y,nx,ny,at,wide)); x,y=nx,ny; at+=step; length-=step
            if wide>1 and rng.random()<.3: grow(x,y,way+rng.choice([-1,1])*(35+rng.random()*25),R*(.16+rng.random()*.2),at,1)
    for i in range(n): grow(0,0,start+i*360/n+rng.normal(0,8),R*(.68+rng.random()*.22),0,2)
    return lines
def cracks(size):
    """The floor breaks open from the middle. Bright inside, with a dark side so it reads on any floor."""
    R,dx,dy,r,t=disc(size); lines=branches(size); out=[]
    for part in(.3,.55,.8,1.05):
        a=blank(2*R,2*R); reach=np.full((2*R,2*R),9.)
        for x0,y0,x1,y1,at,wide in lines:
            if at>part*R: continue
            half=(1.25 if wide>1 else .75)*np.clip(1.25-at/(R*1.15)+part*.15,.55,1.2)
            l=(x1-x0)**2+(y1-y0)**2+1e-6; s=np.clip(((dx-x0)*(x1-x0)+(dy-y0)*(y1-y0))/l,0,1)
            reach=np.minimum(reach,np.hypot(dx-x0-s*(x1-x0),dy-y0-s*(y1-y0))-half)
        ok=r<R-4; shade(a,(reach<=.8)&ok,60,150); shade(a,(reach<=0)&ok,200); shade(a,(reach<=-.7)&ok,255); out.append(a)
    return out
def ripple(size):
    """Rings run over mud or water from below."""
    R,dx,dy,r,t=disc(size); out=[]
    for f in range(4):
        a=blank(2*R,2*R); wavy=r+np.sin(np.radians(t*5+f*40))*1.6
        for k in range(1,1+R//11):
            at=(k-1+f/4)*11+4; gap=np.sin(np.radians(t*2+k*140))>-.55
            if at<R-5: m=(np.abs(wavy-at)<1)&gap; shade(a,m,255 if k%2 else 190)
        out.append(a)
    return out
def lane(length,wide,frames):
    """Arrowheads that run along the way of a charge. Repeats to any length."""
    out=[]; y,x=np.mgrid[:wide,:length]+.5; ay=np.abs(y-wide/2); thick=length*.36
    for f in range(frames):
        d=(x+ay*.62-f*length/frames)%length; ok=ay<wide/2-max(2,wide*.1); a=blank(length,wide)
        shade(a,ok&((d<thick+2)|(d>length-2)),40); shade(a,ok&(d<thick),255); out.append(a)
    return out
def pool():
    """Poison that seethes. Dark, because pools pile up, with a bright rim that shows where it ends."""
    R=round(130*.32); y,x=np.mgrid[:2*R,:2*R]+.5; dx,dy=x-R,R-y; r=np.hypot(dx,dy); t=np.arctan2(dy,dx); out=[]
    rng=np.random.default_rng(4); spots=[(rng.random()**.5*(R-12),rng.random()*6.283,2.4+rng.random()*2.6,rng.integers(4)) for _ in range(15)]
    for f in range(4):
        a=blank(2*R,2*R); p=f*np.pi/2; inside=r<R
        put(a,inside,14); lumps=np.sin(dx*.17+np.sin(dy*.13+p)*1.2)+np.sin(dy*.21+np.cos(dx*.11-p)*1.3); put(a,inside&(lumps>.35),13)
        d=R-r; put(a,(d>=0)&(d<4+np.sin(t*9+p)*1.2),13); put(a,(d>=0)&(d<2),12)
        for sr,st,size,late in spots:
            grown=size*((.45,.8,1,0)[(f+late)%4]); q=np.hypot(dx-sr*np.cos(st),dy-sr*np.sin(st))
            if grown: put(a,q<grown,12); put(a,q<grown-1.2,13); put(a,np.hypot(dx-sr*np.cos(st)+grown*.35,dy-sr*np.sin(st)-grown*.35)<.8,11)
        out.append(a)
    return out

def swipe():
    """Where the claws of something small went through. Points to the right."""
    n=13; y,x=np.mgrid[:n,:n]+.5; out=[]
    for lo,hi,w in((0,.55,1.),(0,1,1.4),(.35,1,1.1),(.7,1,.7)):
        a=blank(n,n)
        for s in(-3.6,0,3.6):
            along=y/n; d=np.abs(x-n/2-s-np.sin(along*np.pi)*2+1); m=(along>=lo)&(along<=hi)&(d<w*np.sin(np.clip(along,.05,.95)*np.pi)**.5)
            shade(a,m,255 if s==0 else 214)
        out.append(a)
    return out
def boulder():
    """A piece of the ceiling that turns as it falls."""
    n=26; y,x=np.mgrid[:n,:n]+.5; dx,dy=x-n/2,y-n/2; out=[]
    for f in range(4):
        t=np.arctan2(dy,dx)+f*np.pi/5; r=np.hypot(dx,dy); R=10.4+1.2*np.cos(t*3+.6)+.8*np.cos(t*5+2); m=r<R; a=blank(n,n)
        u,v=dx*np.cos(f*np.pi/5)-dy*np.sin(f*np.pi/5),dx*np.sin(f*np.pi/5)+dy*np.cos(f*np.pi/5)
        light=-(dx+dy)/R; put(a,m,22); put(a,m&(light>.45),21); put(a,m&(light>.95),20); put(a,m&(light<-.4),23); put(a,m&(light<-.95),24)
        put(a,m&(np.abs(u*.7+v-2+np.sin(u*.8)*1.2)<.8),24); put(a,around(m),25); out.append(a)
    return out
def fireball():
    """What an imp throws, on its way down."""
    return [np.rot90(comet(f,(11,10,9,7),lambda a,dx,dy,f:put(a,np.hypot(dx-.6,dy)<2.8,19),1.3,20,7.5),-1).copy() for f in range(4)]

def all_attacks():
    """Name, frames, and the pivot from the lower left, or None for the middle."""
    for n,fn in SHOTS.items(): yield f'EnemyShot/{n}',[fn(f) for f in range(4)],HEART
    for r in EDGES: yield f'Edge/{r}',edge(r),None
    for r in CRACKS: yield f'Cracks/{r}',cracks(r),None
    for r in RIPPLES: yield f'Ripple/{r}',ripple(r),None
    yield 'Lane',lane(24,70,4),None
    yield 'DashLane',lane(12,20,4),None
    yield 'Pool',pool(),None
    yield 'Swipe',swipe(),None
    yield 'Boulder',boulder(),None
    yield 'Falling',fireball(),(9,10)
