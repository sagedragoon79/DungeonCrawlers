"""What hallways are made of: wall tops, locked doors, cracks that give hidden doors away, the key, gates, traps and springs."""
from canvas import *
from scenery import KINDS

def walltop(kind):
    """The top of a wall, seen from above. Repeats in both directions, and is as dark as the rock behind it, so no edge shows."""
    c=M['stone' if kind=='Sanctum' else KINDS[kind]]; s=S(32,32); s.g[:]=c[0]; r=np.random.default_rng(len(kind)+7)
    for _ in range(7):
        x,y=(int(v) for v in r.integers(0,32,2)); w=int(r.integers(3,8))
        s.g[y,[(x+i)%32 for i in range(w)]]=c[1]; s.g[(y+1)%32,[(x+i+1)%32 for i in range(max(1,w-2))]]=c[1]
    return s
def doorleaf():
    """Planks with iron bands. Repeats, because hallways differ in width."""
    s=S(32,32); c=M['wood']; s.g[:]=c[1]
    for x in range(0,32,8): s.g[:,x]=c[0]; s.g[:,x+1]=c[3]; s.g[:,x+2]=c[2]; s.g[:,x+5]=c[2]
    for y in(4,23): s.g[y:y+5]=22; s.g[y]=20; s.g[y+4]=24; s.g[y+2,3::8]=19; s.g[y+3,3::8]=24
    s.g[0]=c[0]; s.g[31]=c[0]
    return s
def padlock():
    s=S(24,28); s.rows(2,[(8,15),(6,17),(5,18),[(5,7),(16,18)],[(5,7),(16,18)],[(5,7),(16,18)],[(5,7),(16,18)],[(5,7),(16,18)],[(5,7),(16,18)]],'steel')
    s.rows(11,[(3,20)]*13,'gold'); s.rows(15,[(10,13),(10,13),(11,12),(11,12),(11,12)],(INK,)*4,edge=False); return s.done()
def crack():
    """Thin enough to walk past, for players who look closely. Its lit edge shows on dark rock, the crack itself on lighter walls."""
    s=S(32,32); cracks=[(15,1),(18,8),(13,14),(17,21),(14,30)],[(13,14),(7,18),(5,24)],[(17,21),(24,24)],[(18,8),(25,5)]
    for pts in cracks: s.line([(x+1,y+1) for x,y in pts],(21,)*4,1,edge=False)
    for pts in cracks: s.line(pts,(INK,)*4,1,edge=False)
    return s
def key():
    s=S(); s.ell(10,10,7.5,7.5,'gold'); s.g[7:14,7:14]=-1; s.line([(15,15),(27,27)],'gold',4); s.poly([(21,26),(24,23),(27,26),(24,29)],'gold'); s.poly([(16,21),(19,18),(21,20),(18,23)],'gold')
    s.px(19,(5,7),(6,6),(7,5)); return s.done()

def plate(s,mat='iron'):
    s.ell(31.5,33,29,24,'stone'); s.ell(31.5,31.5,26,21,mat)
    for x,y in((9,31),(54,31),(31,13),(31,50)): s.px(20,(x,y),(x+1,y)); s.px(25,(x,y+1),(x+1,y+1))
HOLES=[(20,22),(32,20),(44,22),(15,32),(26,31),(38,31),(49,32),(20,42),(32,43),(44,42)]
def spikes(up=False):
    s=S(64,64); plate(s)
    for x,y in HOLES:
        s.ell(x,y,3.4,2.4,(INK,)*4,edge=False)
        if up: s.poly([(x-3,y+1),(x,y-15),(x+3,y+1)],'silver'); s.px(8,(x,y-13),(x,y-12))
    return s.done()
def webs(up=False):
    s=S(64,64); c=19 if up else 21; m=31.5
    for k in range(8):
        a=k*np.pi/4+.2; s.line([(m,m),(m+30*np.cos(a),m+25*np.sin(a))],(c,)*4,2 if up else 1,edge=False)
    for r in((.25,.5,.75,.97) if up else (.35,.7)):
        s.line([(m+30*r*(1-.12*(i%2))*np.cos(i*np.pi/8+.2),m+25*r*(1-.12*(i%2))*np.sin(i*np.pi/8+.2)) for i in range(17)],(c,)*4,2 if up else 1,edge=False)
    s.ell(m,m,5,4,'white' if up else 'steel'); return s.done() if up else s
def flames(up=False):
    s=S(64,64); plate(s,'rock')
    for y in range(18,48,6): s.rows(y,[(16+abs(33-y)//3,47-abs(33-y)//3)]*3,(7,9,10,11) if up else (7,0,0,9),edge=False)
    if up:
        for x,h in((18,20),(26,30),(33,36),(41,28),(48,18)): s.poly([(x-5,42),(x-3,42-h*.6),(x,42-h),(x+3,42-h*.5),(x+5,42)],'lava')
    return s.done()
def spores(up=False):
    s=S(64,64); s.ell(31.5,34,28,22,'moss')
    for x,y,r in((20,26,6),(40,24,7),(30,37,8),(47,38,5),(16,39,5)):
        s.ell(x,y,r,r*.8,'slime' if not up else 'leaf'); s.ell(x,y-1,r*.45,r*.35,(27,28,29,30) if not up else (INK,)*4,edge=False)
    if up:
        for x,y,r in((20,14,6),(41,10,7),(31,22,8),(51,24,5),(10,26,5)): s.ell(x,y,r,r*.85,(13,12,12,11))
    return s.done()
def frost(up=False):
    s=S(64,64); plate(s,'marble')
    for k in range(6):
        a=k*np.pi/3+np.pi/6; x,y=31.5+18*np.cos(a),31.5+14*np.sin(a); s.line([(31.5,31.5),(x,y)],(17,)*4,2,edge=False)
        for d in(-.5,.5): s.line([(31.5+11*np.cos(a),31.5+8.5*np.sin(a)),(31.5+16*np.cos(a+d),31.5+12.5*np.sin(a+d))],(17,)*4,1,edge=False)
    if up:
        for x,y,h in((18,32,18),(27,25,22),(38,26,24),(46,33,17),(24,43,20),(39,44,22)): s.poly([(x-4,y),(x-1,y-h),(x+4,y)],'blue')
    return s.done()

def gateslot():
    """An open gate: the sill with holes for its bars, across the floor of a hallway. Repeats along its length."""
    s=S(32,32); s.g[11:21]=24; s.g[11]=23; s.g[20]=INK; s.g[12]=22
    for x in(4,12,20,28): s.g[14:18,x-2:x+2]=INK; s.g[18,x-2:x+2]=22
    return s
def gatebars():
    """A shut gate across a hallway that leads up and down."""
    s=S(32,32)
    s.g[26:31]=24; s.g[26]=22; s.g[30]=INK
    for x in(4,12,20,28):
        s.g[0:29,x-3]=INK; s.g[0:29,x+2]=INK; s.g[0:29,x-2]=20; s.g[0:29,x-1]=21; s.g[0:29,x]=22; s.g[0:29,x+1]=23
    for y in(4,17): s.g[y-1]=INK; s.g[y+4]=INK; s.g[y]=20; s.g[y+1:y+3]=21; s.g[y+3]=23; s.g[y+1,(4,12,20,28)]=19
    return s
def gateside():
    """The same gate in a hallway that leads left and right, so its beam and bars are seen from the end."""
    s=S(32,32); s.g[:,11:22]=INK; s.g[:,12]=20; s.g[:,13:19]=22; s.g[:,19:21]=24
    for y in(2,10,18,26): s.g[y:y+5,14:19]=INK; s.g[y:y+4,14:18]=20; s.g[y+1:y+4,15:18]=21; s.g[y+3,14:18]=23
    return s
def gatebroken():
    """What a boss leaves of it."""
    s=gateslot()
    for pts in[(4,16),(4,8),(7,3)],[(12,16),(11,11)],[(20,16),(21,7),(17,2)],[(28,16),(28,10),(31,7)]:
        s.line(pts,(INK,)*4,5,edge=False); s.line(pts,(21,)*4,2,edge=False)
    s.line([(3,26),(14,23)],(INK,)*4,5,edge=False); s.line([(3,26),(14,23)],(22,)*4,2,edge=False)
    s.line([(20,24),(27,28)],(INK,)*4,5,edge=False); s.line([(20,24),(27,28)],(22,)*4,2,edge=False)
    return s
def spring(dry=False):
    """A basin with healing water. The party drinks it empty."""
    s=S(60,56); s.ell(29.5,33,28,20,'stone'); s.ell(29.5,31,24,16,'marble'); s.ell(29.5,32,21,13,(INK,)*4 if not dry else (24,24,23,INK),edge=False)
    if not dry:
        s.ell(29.5,33,20,11.5,'blue',edge=False)
        for y,x0,x1 in((29,16,25),(34,33,44),(38,20,28),(27,34,40)): s.g[y,x0:x1]=17
    for x,y in((6,38),(20,48),(39,48),(53,38)): s.px(24,(x,y),(x,y+1),(x+1,y+2))
    s.ell(29.5,30,7,4.5,'stone'); s.rows(14,[(26,33)]*15,'marble'); s.ell(29.5,14,8,4,'marble')
    if not dry:
        s.ell(29.5,12,5,2.6,'blue',edge=False); s.g[13:31,(23,36)]=17; s.g[15:31,(24,35)]=16
    return s.done()
def sleep():
    """Over the heads of sleeping monsters."""
    s=S(22,20)
    for x,y,n in((2,9,8),(12,1,6)):
        s.line([(x,y),(x+n,y),(x,y+n),(x+n,y+n)],('white' if n>6 else 'silver'),2,edge=False)
    return s.done()

# In the order of TrapKind. The second frame shows the trap going off.
TRAPS=dict(Spikes=spikes,Webs=webs,Flames=flames,Spores=spores,Frost=frost)
PASSAGES=dict(DoorLeaf=doorleaf,Padlock=padlock,WallCrack=crack,Key=key,GateSlot=gateslot,GateBars=gatebars,GateSide=gateside,GateBroken=gatebroken,Sleep=sleep)
