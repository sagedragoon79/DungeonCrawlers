"""Animated effects: bursts, flames, spikes, bolts, sword swings and rings, in the same 32 pixels per unit as everything else.

build.py packs them into effects.png and effects.txt. Everything is drawn in the Endesga 32 palette, apart from the
strips called Light, Wave, Slash and Chevron: those are grey, and the game gives them the colour of a hero."""
import numpy as np
from canvas import PAL,S
GREY=[(255,)*3,(214,)*3,(165,)*3,(112,)*3]
# From the hot middle to the last wisp.
RAMPS=dict(Fire=(19,11,10,9,7),Frost=(19,18,17,16),Storm=(19,19,18,17),Arcane=(19,18,28,27),Shadow=(20,28,27,24),Holy=(19,11,10,3),
 Nature=(11,12,13,14),Blood=(29,8,7,6),Smoke=(20,21,22,23),Dust=(3,31,4,5),Bone=(2,30,31,4))
def ramp(n): return np.array(GREY if n=='Light' else [PAL[i] for i in RAMPS[n]],np.uint8)
def blank(w,h): return np.zeros((h,w,4),np.uint8)
def smooth(rng,n,size):
    """Soft noise from 0 to 1, one lump every size/n pixels."""
    g=rng.random((n+1,n+1)); t=np.linspace(0,n,size,endpoint=False); i=t.astype(int); f=t-i; f=f*f*(3-2*f)
    a=g[i][:,i]*(1-f)+g[i][:,i+1]*f; b=g[i+1][:,i]*(1-f)+g[i+1][:,i+1]*f; return a*(1-f[:,None])+b*f[:,None]
def level(a,value,colors):
    """Paints where value is above zero: 1 and more gets the first colour, just above zero the last."""
    k=np.clip(((1-value)*len(colors)).astype(int),0,len(colors)-1); m=value>0; a[m,:3]=colors[k][m]; a[m,3]=255; return a
def lone(a):
    """Removes single pixels, which look like dirt."""
    f=np.pad(a[...,3]>0,1); n=f[:-2,1:-1].astype(int)+f[2:,1:-1]+f[1:-1,:-2]+f[1:-1,2:]; a[(n==0)]=0; return a

def burst(name,size,frames,seed,opens=.35):
    """A blast that swells, opens up in the middle and breaks into wisps."""
    rng=np.random.default_rng(seed); n1,n2=smooth(rng,4,size),smooth(rng,8,size); noise=n1*.6+n2*.4-.5
    y,x=np.mgrid[:size,:size]+.5; r=np.hypot(x-size/2,y-size/2)/(size/2); out=[]
    for f in range(frames):
        t=(f+1.1)/(frames+.7); reach=.97*(1-(1-t)**3); hole=max(0,(t-opens)/(1-opens))**.8*1.02
        heat=1.4-t*1.15
        edge=np.minimum((reach-r+noise*.42)/.34,(r-hole*reach+noise*.6)/.3 if hole>0 else 9)
        v=np.minimum(edge,1)*heat*(.62+.75*(n2*.5+n1*.5)); v[(edge<=.06+t*.28)|(r>.97)]=0
        out.append(lone(level(blank(size,size),np.maximum(v,(edge>.06+t*.28)*(r<=.97)*.02),ramp(name))))
    return out
def puff(name): return burst(name,20,6,7,.5)

def star(name,size=9):
    c=ramp(name); m=size//2; out=[]
    for reach,wide in ((m-1,0),(m,1),(m-1,0),(1,0),(0,0)):
        a=blank(size,size)
        for i in range(reach,-1,-1):
            k=0 if i<=reach//2 else 1
            for dx,dy in ((i,0),(-i,0),(0,i),(0,-i)): a[m+dy,m+dx]=(*c[k],255)
        if wide:
            for dx,dy in ((1,1),(-1,1),(1,-1),(-1,-1)): a[m+dy,m+dx]=(*c[2],255)
        out.append(a)
    return out

def flame(name):
    """A tongue of fire that shoots up, licks to both sides and tears off. Stands on its lower edge."""
    c=ramp(name); w,h=18,26; out=[]; y,x=np.mgrid[:h,:w]+.5
    for f,(tall,wide,base,lean) in enumerate(((.38,.8,0,0),(.75,1,0,.10),(1,1,0,-.12),(.95,.9,0,.14),(.92,.7,.18,-.10),(.88,.5,.42,.12),(.84,.28,.62,-.08))):
        up=(h-y)/h; s=(up-base)/(tall-base)
        middle=w/2+np.sin(up*6+f*1.9)*lean*w*np.clip(up*1.6,0,1)
        half=w*.44*wide*np.clip(1-s,0,1)**.75*np.clip(s*4+.45,0,1)
        v=np.where((s>0)&(s<1)&(half>.7),1-np.abs(x-middle)/np.maximum(half,.01),0)
        out.append(level(blank(w,h),np.where(v>0,np.clip(v*1.15-s*.35+.12-f*.05,.02,1),0),c))
    return out

SPIKES=dict(Ice=((19,18,17,16),24),Stone=((2,4,5,6),25),Bone=((19,2,30,31),6),Thorn=((12,13,14,15),25),Lava=((11,10,9,7),6))
def spike(name):
    """Breaks through the floor, stands for a moment and crumbles from the top."""
    c,line=SPIKES[name]; w,h=16,28; out=[]
    def draw(tall,cut=0):
        a=blank(w,h)
        # One tall point with a small one on each side.
        for cx,wide,high,skew in ((4,2.4,.5,-.10),(12,2.4,.6,.10),(8,3.8,1,.03 if name!='Thorn' else .22)):
            hh=high*tall*(h-3)
            for y in range(h):
                up=h-1-y
                if up>=hh or up<cut and False: continue
                s=up/hh; half=wide*(1-s)**(.8 if name!='Bone' else .6); mid=cx+skew*up*(1 if name!='Thorn' else np.sin(up*.35))
                for x in range(w):
                    d=x+.5-mid
                    if abs(d)<=half:
                        k=0 if d<-half*.45 else 1 if d<half*.1 else 2 if d<half*.7 else 3
                        a[y,x]=(*PAL[c[min(3,k+(1 if s<.18 else 0))]],255)
                    elif abs(d)<=half+1 and a[y,x,3]==0: a[y,x]=(*PAL[line],255)
        return a
    rng=np.random.default_rng(3); worn=smooth(rng,6,28)[:,:16]
    for tall in (.35,.8,1.0,.95,.95): out.append(draw(tall))
    for gone in (.42,.68):
        a=draw(.95); keep=worn+np.linspace(-.18,.3,28)[:,None]>gone; a[~keep]=0; out.append(lone(a))
    return out

def bolt():
    """One stretch of lightning. It starts and ends in the middle of its edges, so that stretches join up."""
    out=[]; w,h=48,16
    for seed in range(4):
        rng=np.random.default_rng(40+seed); xs=[0]; ys=[h/2]
        while xs[-1]<w-9: xs.append(xs[-1]+int(rng.integers(5,9))); ys.append(h/2+rng.choice([-1,1])*(2+rng.random()*3.4)*(1 if len(ys)%2 else -1))
        xs.append(w); ys.append(h/2); a=blank(w,h); line=np.interp(np.arange(w)+.5,xs,ys); before=line[0]
        for x in range(w):
            lo,hi=sorted((before,line[x])); before=line[x]
            for y in range(h):
                d=max(lo-y-.5,y+.5-hi,0)
                if d<=.8: a[y,x]=(*PAL[19],255)
                elif d<=1.8: a[y,x]=(*PAL[18],255)
                elif d<=2.6: a[y,x]=(*PAL[17],255)
        out.append(a)
    return out

def ray(name,h=24,halves=(7,11,9.5,7,4.2,1.8),colors=None,w=32):
    """A stretch of a beam that is at full width at once and then thins out."""
    c=ramp(name) if colors is None else [PAL[i] for i in colors]; out=[]; rng=np.random.default_rng(9)
    phase=rng.random(3)*6.28
    for f,half in enumerate(halves):
        a=blank(w,h)
        for x in range(w):
            wob=sum(np.sin(x/w*6.283*k+phase[k-1]+f*1.3)/k for k in (1,2,3))*h/34
            for y in range(h):
                d=abs(y+.5-h/2)/max(1,half+wob*(half>3))
                if d<=1: k=sum(d>=e for e in ((.42,.68,.88) if h<48 else (.2,.5,.8))); a[y,x]=(*c[k],255)
        out.append(a)
    return out

def tip(name,h=24,halves=(7,11,9.5,7,4.2,1.8),colors=None):
    """The round end of a ray, which points to the right."""
    c=ramp(name) if colors is None else [PAL[i] for i in colors]; w=h//2; out=[]
    for half in halves:
        a=blank(w,h); y,x=np.mgrid[:h,:w]+.5; d=np.hypot(x,y-h/2)/half
        for e,k in reversed(list(zip((.42,.68,.88,1) if h<48 else (.2,.5,.8,1),c))): a[d<=e]=(*k,255)
        out.append(a)
    return out

def axe():
    """A fiery axe with two blades, the grip on the left."""
    h,w=40,44; a=blank(w,h); y,x=np.mgrid[:h,:w]+.5; up=abs(y-h/2); mid=30
    side=3+(np.clip(up-4,0,20)/14)**1.6*10; blade=(up>=3)&(np.hypot(x-mid,(y-h/2)*.95)<18.5)&(abs(x-mid)<side)
    def put(m,i): a[m]=(*PAL[i],255)
    put((up<2.2)&(x>1)&(x<38),24); put((up<1.2)&(x>2)&(x<37),4)
    put(blade,8); put(blade&(up>7),9); r=np.hypot(x-mid,(y-h/2)*.95); put(blade&(r>13.5),11); put(blade&(r>16),19)
    f=np.pad(blade,1); edge=~blade&(f[:-2,1:-1]|f[2:,1:-1]|f[1:-1,:-2]|f[1:-1,2:]); put(edge&(up>2.2),24)
    put((up<4)&(abs(x-mid)<4),24); put((up<3)&(abs(x-mid)<3),10)
    return [a]
def hand(length):
    """A hand of a clock that points to the right, with a gem for a tip."""
    h=13; a=blank(length,h); y,x=np.mgrid[:h,:length]+.5; up=abs(y-h/2)
    gem=6-abs(x-(length-9)); shape=np.maximum(np.where(x<length-9,4.6-x/length*1.5,0),gem); shape=np.maximum(shape,np.sqrt(np.clip(36-(x-6)**2,0,None)))
    for less,i in ((0,24),(1,27),(2,18),(3.4,19)): a[(up<shape-less)]=(*PAL[i],255)
    return [a]
def wave(radius):
    """The front of a shock wave: a bright edge with a thinning trail behind it."""
    R=round(radius*32); n=2*R; y,x=np.mgrid[:n,:n]; d=R-np.hypot(x+.5-R,y+.5-R); a=blank(n,n)
    trail=2.5+min(5,radius*2)
    def put(m,g,al=255): a[m,:3]=g; a[m,3]=al
    put((d>=0)&(d<2),255); put((d>=2)&(d<3.2),200)
    put((d>=3.2)&(d<3.2+trail*.5)&((x+y)%2==0),200); put((d>=3.2+trail*.5)&(d<3.2+trail)&(x%2==0)&(y%2==0),165)
    return [a]

def slash(radius,degrees=135):
    """A blade's path, seen from the middle of the left edge. Thick and bright where the blade is, thin where it was."""
    R=round(radius*32); y,x=np.mgrid[:2*R,:R]; dx,dy=x+.5,R-(y+.5); r=np.hypot(dx,dy)/R; ang=np.degrees(np.arctan2(dy,dx)); out=[]
    g=np.array([255,255,214,165],np.uint8); half=degrees/2
    for head,tail,thick in ((-.25,-1,.7),(.35,-1,1),(1,-.8,1),(1,-.1,.75),(1,.45,.4)):
        a=blank(R,2*R); h0,t0=head*half,tail*half
        s=(ang-t0)/(h0-t0) # 0 at the tail, 1 at the blade
        inside=(s>0)&(s<1); wide=.23*thick*np.sin(np.clip(s,0,1)**1.4*np.pi*.62+.05)*np.clip((1-s)*9,0,1)**.5
        d=np.where(inside,(.985-r)/np.maximum(wide,.001),9)
        m=inside&(d>=0)&(d<1)&(wide*R>1); k=np.clip((d*4).astype(int),0,3)
        fade=(s<.45)&(d>.5)&((x+y)%2==0); m&=~fade
        a[m,:3]=g[k[m]][:,None]; a[m,3]=255; out.append(a)
    return out

def bitmap(rows,colors,line=None):
    a=blank(len(rows[0]),len(rows))
    for y,r in enumerate(rows):
        for x,c in enumerate(r):
            if c in colors: v=colors[c]; a[y,x]=(*(PAL[v] if isinstance(v,(int,np.integer)) else v),255)
    return a
def plus():
    big=bitmap(['...ddd...','...dad...','...dad...','ddddadddd','daaaaaaad','ddddbdddd','...dbd...','...dbd...','...ddd...'],dict(a=11,b=12,d=14))
    small=bitmap(['.........','.........','...ddd...','..ddadd..','..daaad..','..ddbdd..','...ddd...','.........','.........'],dict(a=11,b=12,d=14))
    return [small,big,big,big,small]
def chevron():
    a=bitmap(['....a....','...aaa...','..aabaa..','.aab.baa.','aab...baa','ab.....ba','.........'],dict(a=(255,)*3,b=(165,)*3)); return [a]
def shard(name):
    """A splinter that tumbles as it flies."""
    c=[PAL[i] for i in dict(Ice=(19,18,16),Stone=(31,4,6),Bone=(19,2,31),Leaf=(12,13,15),Blood=(8,7,6))[name]]; k=dict(a=c[0],b=c[1],d=c[2])
    return [bitmap(r,k) for r in (['..a..','.aab.','.abb.','.abd.','..d..'],['.....','.aab.','aabbd','.bdd.','.....'],['...a.','..aab','.abbd','abbd.','.d...'],['.aa..','aabb.','.abbd','..bd.','.....'])]
def bee():
    """Two beats of its wings."""
    k=dict(w=19,y=11,b=24,o=9); return [bitmap(r,k) for r in (['.w.w...','..ww...','bybyyb.','ybybyo.','.......'],['.......','.......','bybyyb.','ybybyo.','..ww...'])]
def snake():
    """It winds to the right."""
    k=dict(a=11,b=12,d=15,r=8); rows=[]
    for shift in range(4):
        a=[['.']*24 for _ in range(12)]
        for x in range(20):
            y=round(5+2.2*np.sin((x+shift*2.5)/10*6.283)); fat=2 if 2<x<15 or x>16 else 1
            a[y-1][x]='d'; a[y+fat][x]='d'
            for up in range(fat): a[y+up][x]='a' if x//2%3==0 and x<16 else 'b'
        a[y-1][19]=a[y+1][20]='d'; a[y][20]='b'; a[y][18]='r'; a[y+1][21]=a[y+1][22]='r'; rows.append([''.join(r) for r in a])
    return [bitmap(r,k) for r in rows]
def hit():
    rows=(['.........','.........','....a....','...aaa...','..aaaaa..','...aaa...','....a....','.........','.........'],
      ['a.......a','.b.....b.','..a.a.a..','...aaa...','..aaaaa..','...aaa...','..a.a.a..','.b.....b.','a.......a'],
      ['b.......b','.a.....a.','..b...b..','.........','.........','.........','..b...b..','.a.....a.','b.......b'],
      ['d.......d','.b.....b.','.........','.........','.........','.........','.........','.b.....b.','d.......d'])
    return [bitmap(r,dict(a=19,b=11,d=10)) for r in rows]
def cut(name):
    """One long stroke from the upper right to the lower left."""
    c=ramp(name); n=40; out=[]; y,x=np.mgrid[:n,:n]+.5; along=((n-x)+y)/(2*n); off=(x+y-n)/2**.5
    for lo,hi,w in ((.05,.6,2.2),(.05,.95,3.4),(.2,.95,2.4),(.5,.95,1.3)):
        s=(along-lo)/(hi-lo); wide=w*np.sin(np.clip(s,0,1)*np.pi)**.7; bend=off+np.sin(along*np.pi)*3-2
        d=np.where((s>0)&(s<1),np.abs(bend)/np.maximum(wide,.01),9); a=blank(n,n)
        for k,l in ((1.0,2),(.75,1),(.45,0)): m=d<=k; a[m,:3]=c[l]; a[m,3]=255
        out.append(a)
    return out
def claw():
    out=[]; base=cut('Bone')
    for a in base:
        o=blank(40,40)
        for s in (-9,0,9):
            b=np.roll(np.roll(a,s,0),s,1); m=b[...,3]>0
            if s>0: m[:s]=False; m[:,:s]=False
            if s<0: m[s:]=False; m[:,s:]=False
            o[m]=b[m]
        out.append(o)
    return out
def vine():
    """Roots that climb out of the floor and close like a hand."""
    out=[]; w,h=26,26
    for grown in (.3,.65,1,1,1,.7,.35):
        a=blank(w,h)
        def dot(x,y,c,r):
            for yy in range(h):
                for xx in range(w):
                    if (xx+.5-x)**2+(yy+.5-y)**2<=r*r: a[yy,xx]=(*PAL[c],255)
        for foot,bow,top,late in ((8,-6,21,0),(18,6,21,0),(13,2,13,.15)):
            n=int(46*max(0,grown-late))
            for pas in (1,0):
                for i in range(n):
                    t=i/46; x=foot+bow*np.sin(t*2.9)+(13-foot)*t*.75; y=h-2-t*top; r=2.5-1.3*t
                    if pas: dot(x,y,14,r)
                    else: dot(x-.6,y,13 if i%12<7 else 12,r*.5)
            for i in range(8,n,12):
                t=i/46; x=foot+bow*np.sin(t*2.9)+(13-foot)*t*.75; dot(x+(3 if bow>0 else -3),h-2-t*top-1,12,1.1)
        m=a[...,3]>0; f=np.pad(m,1); e=(f[:-2,1:-1]|f[2:,1:-1]|f[1:-1,:-2]|f[1:-1,2:])&~m; a[e]=(*PAL[15],255); out.append(a)
    return out

def crumble(a,gone,seed=5):
    h,w=a.shape[:2]; n=max(h,w); worn=smooth(np.random.default_rng(seed),7,n)[:h,:w]; a=a.copy(); a[worn+np.linspace(-.12,.22,h)[:,None]<gone]=0; return lone(a)
def drawn(s): return np.array(s.done(6).img())
def skull():
    a=bitmap(['....dddddd.....','..ddaaaaaadd...','.daaaaaaaaabd..','.daaaaaaaaabd..','daaaaaaaaaabbd.','daddaaaaddabbd.','ddxxdaadxxdbbd.','ddxxdaadxxdbbd.','daddaddaddabbd.',
      '.daaaddaaabbd..','..dbaaaabbbd...','...dadadabd....','...dadadabd....','....ddddddd....'],dict(a=19,b=2,d=25,x=26))
    low=blank(15,14); low[5:]=a[:9]; return [low,a,a,a,a,crumble(a,.42),crumble(a,.62)]
def shield():
    a=bitmap(['ddddddddddddddd','daaaaaabccccccd','dabbbbbbeeeeecd','dabbbbaaacceecd','dabbbbaaacceecd','dabaaaaaaccccecd'[:15],'dabaaaaaacccccd','dabbbbaaacceecd','dabbbbaaacceecd','dabbbbaaacceecd','.dabbbaaaceecd.','.dabbbaaaceecd.','..dabbbbeeecd..','...dabbbeecd...','....daabccd....','.....dabcd.....','......ddd......'],
      dict(a=19,b=11,c=10,d=1,e=10)); return [crumble(a,.5),a,a,a,a,crumble(a,.42),crumble(a,.62)]
def demon():
    """Head, shoulders and claws of a horned giant that climbs out of the fire."""
    s=S(72,64)
    for side in (-1,1):
        X=lambda v: 36+side*v
        s.poly([(X(9),40),(X(26),34),(X(33),42),(X(30),52),(X(22),63),(X(6),63)],'red')
        s.poly([(X(27),44),(X(34),50),(X(33),60),(X(27),63),(X(22),58)],'crimson')
        for k in (0,4,8): s.poly([(X(24+k),56),(X(27+k),56),(X(25+k),63)],'bone')
        s.poly([(X(8),18),(X(13),15),(X(21),13),(X(25),6),(X(24),0),(X(29),7),(X(28),16),(X(20),22),(X(11),25)],'bone')
    s.poly([(18,63),(20,44),(36,38),(52,44),(54,63)],'red')
    s.poly([(26,16),(46,16),(50,26),(46,40),(40,47),(32,47),(26,40),(22,26)],'red')
    s.poly([(24,22),(48,22),(45,26),(38,28),(34,28),(27,26)],'crimson')
    for side in (-1,1):
        X=lambda v: 36+side*v
        s.poly([(X(3),30),(X(11),25),(X(10),31),(X(5),32)],'gold',flat=3); s.px(19,(X(6),29),(X(7),29),(X(7),30))
    s.poly([(27,36),(45,36),(41,43),(31,43)],'night',flat=0)
    for x in (28,32,38,42): s.poly([(x,36),(x+2,36),(x+1,40)],'bone',flat=3)
    a=drawn(s); out=[]
    for up in (22,44,64,64,64,64):
        b=blank(72,64); b[64-up:]=a[:up]; out.append(b)
    return out+[crumble(a,.42),crumble(a,.64)]

# The game draws a ring or a swing with the size that comes closest and never stretches it, apart from the biggest ring.
WAVES=[.5,.75,1,1.25,1.5,1.75,2,2.25,2.5,2.75,3,3.5,4,5,6]
SLASHES=[2,2.5,3,3.5]
def all_effects():
    """Name, frames, and the pivot from the lower left, or None for the middle."""
    for i,n in enumerate([*RAMPS,'Light']):
        yield f'Burst/{n}',burst(n,52,7,20+i),None
        yield f'Puff/{n}',puff(n),None
        yield f'Spark/{n}',star(n),None
    for n in ('Fire','Shadow','Holy'): yield f'Flame/{n}',flame(n),(9,2)
    for n in SPIKES: yield f'Spike/{n}',spike(n),(8,2)
    yield 'Bolt',bolt(),None
    for n in ('Holy','Arcane','Shadow','Fire','Blood','Light','Nature'): yield f'Ray/{n}',ray(n),None
    for n in ('Holy','Shadow','Blood','Light','Nature'): yield f'Streak/{n}',ray(n,10,(3,4,3,2,1)),None
    for n in ('Holy','Shadow','Fire'): yield f'Beam/{n}',ray(n,72,(18,30,26,19,11,4),(27,28,20,28) if n=='Shadow' else None,64),None
    for r in WAVES: yield f'Wave/{r*100:g}',wave(r),None
    for r in SLASHES: yield f'Slash/{r*100:g}',slash(r),(0,round(r*32))
    for n in ('Holy','Fire','Light'): yield f'Tip/{n}',tip(n),None
    for n in ('Holy','Shadow','Blood','Light','Nature'): yield f'StreakTip/{n}',tip(n,10,(3,4,3,2,1)),None
    for n in ('Holy','Shadow','Fire'): yield f'BeamTip/{n}',tip(n,72,(18,30,26,19,11,4),(27,28,20,28) if n=='Shadow' else None),None
    yield 'Axe',axe(),None
    yield 'Hand/Long',hand(124),(6,6)
    yield 'Hand/Short',hand(80),(6,6)
    yield 'Plus',plus(),None
    yield 'Chevron',chevron(),None
    for n in ('Ice','Stone','Bone','Leaf','Blood'): yield f'Shard/{n}',shard(n),None
    yield 'Hit',hit(),None
    yield 'Bee',bee(),None
    yield 'Snake',snake(),None
    for n in ('Shadow','Blood','Light'): yield f'Cut/{n}',cut(n),None
    yield 'Claw',claw(),None
    yield 'Vine',vine(),(13,2)
    yield 'Skull',skull(),None
    yield 'Shield',shield(),None
    yield 'Demon',demon(),(36,2)
