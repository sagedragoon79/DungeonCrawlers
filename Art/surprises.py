"""What the surprises of a run look like: a thieving goblin, souls, a cracked wall, light in the dark and a waking dungeon."""
from canvas import *
from scenery import chest

M['goblin']=(15,14,13,12); OUT['goblin']=15

def goblin(f=0,loot=False):
    """With loot the picture is taller, because the chest is held up high. The goblin itself stays at the bottom."""
    s=S(32,54 if loot else 32); o=s.h-32; b=-(f%2)+o; st={0:(0,0),1:(3,0),2:(0,0),3:(0,3)}[f]
    if not loot: s.ell(22,17+b,6.5,7,'leather'); s.rows(10+b,[(20,24)]*2,'gold'); s.rows(8+b,[(19,20),(20,24)],'leather') # a sack on the back
    for i,x in enumerate((11,17)): s.rows(24+o,[(x,x+2)]*(5-st[i]),'goblin'); s.rows(29-st[i]+o,[(x-1,x+3)]*2,'leather')
    s.sym(17+b,[4,5,5,5,5,5,4],'brown',cx=15); s.rows(21+b,[(10,19)]*2,'gold',edge=False); s.px(25,(14,21+b),(15,21+b))
    if loot:
        for x in(7,20): s.rows(3+b,[(x,x+2)]*15,'goblin')
    else: s.rows(17+b,[(8,10),(7,9),(7,9),(6,8)],'goblin'); s.rows(16+b,[(19,21),(20,22),(20,22)],'goblin')
    # Ears as wide as the whole goblin.
    s.poly([(9,11+b),(0,6+b),(3,12+b),(9,15+b)],'goblin'); s.poly([(20,11+b),(29,6+b),(26,12+b),(20,15+b)],'goblin')
    s.px(29,(4,9+b),(5,10+b),(6,11+b),(25,9+b),(24,10+b),(23,11+b))
    s.sym(5+b,[4,6,7,7,7,7,7,7,7,6,5,3],'goblin',cx=15); s.sym(4+b,[4,6,7,7],'crimson',cx=15)
    for x in(10,17): s.rows(9+b,[(x,x+2)]*3,(11,)*4,edge=False); s.px(INK,(x+1,10+b),(x+1,11+b))
    s.rows(11+b,[(14,15),(13,16),(14,15)],(12,)*4,edge=False); s.rows(14+b,[(11,18)],(INK,)*4,edge=False); s.px(19,(12,14+b),(15,14+b),(17,14+b))
    s.done()
    if loot:
        c=chest().g; h=np.full_like(s.g,-1); h[:24]=c[6:30]; top=h>=0
        s.g[1:25][top[:24]]=h[:24][top[:24]]
        for x in(5,21): s.g[20+b-o+0:24+b-o,x:x+4]=13; s.g[20+b-o,x:x+4]=12; s.g[23+b-o,x:x+4]=15
    return s
def goblinicon(): return goblin(0)
def soul():
    s=S(20,26); s.poly([(9,0),(13,6),(17,13),(17,19),(13,24),(6,24),(2,19),(2,13),(7,8)],'blue'); s.ell(9.5,17,5.5,6,(17,18,18,19),edge=False)
    s.rows(15,[[(6,7),(12,13)]]*3,(24,)*4,edge=False); s.rows(20,[(9,10)]*2,(24,)*4,edge=False); return s.done()
def crackedwall():
    """The right wall. Its face is 16 pixels from the left edge, and the game mirrors it for the left wall."""
    s=S(48,160); g=np.random.default_rng(4)
    s.poly([(19,44),(30,30),(42,40),(44,70),(46,96),(38,124),(26,130),(18,112),(22,84)],(25,24,25,24),edge=False)
    for pts in([(17,80),(27,72),(24,60),(33,48),(30,32),(37,14)],[(17,80),(29,88),(26,100),(35,112),(32,128),(40,148)],[(29,88),(40,84),(47,90)],[(24,60),(17,50),(20,36)],[(26,100),(18,110),(21,126)],[(33,48),(44,44)],[(35,112),(46,116)]):
        s.line(pts,(25,)*4,5,edge=False); s.line([(x+1,y) for x,y in pts],(1,5,10,11),2,edge=False)
    for x,y,r in((9,66,5),(5,82,4),(11,94,6),(8,112,4),(12,48,3.4),(3,98,2.6)): s.ell(x,y,r,r*.8,'stone')
    for _ in range(9): x,y=int(g.integers(20,44)),int(g.integers(38,120)); s.px(11,(x,y)); s.px(19,(x,y-1))
    return s
def rubble():
    s=S(40,32)
    for x,y,r in((9,22,8),(29,23,9),(19,17,9),(19,26,7),(35,28,4),(4,28,3.4)): s.ell(x,y,r,r*.75,'stone')
    return s.done()
def torch():
    s=S(14,30); s.rows(14,[(6,7)]*15,'wood'); s.rows(12,[(4,9)]*4,'iron')
    s.poly([(6,0),(10,5),(11,10),(8,13),(5,13),(2,10),(4,5)],'lava'); s.ell(6.5,9,2,3,(11,11,19,19),edge=False); return s.done()
def brazier():
    s=S(36,48); s.line([(11,44),(17,30)],'iron',3); s.line([(24,44),(18,30)],'iron',3); s.rows(28,[(16,19)]*17,'iron')
    s.rows(21,[(4,31),(4,31),(5,30),(6,29),(8,27),(10,25),(13,22)],'steel'); s.rows(20,[(4,31)]*2,'gold')
    s.poly([(17,1),(22,8),(26,6),(27,14),(25,20),(10,20),(8,13),(11,8),(13,11)],'lava'); s.ell(17.5,15,4.5,5,(10,11,11,19),edge=False); return s.done()
def eye():
    """The dungeon looks back."""
    s=S(); s.poly([(1,16),(8,8),(15,5),(16,5),(23,8),(30,16),(23,23),(16,26),(15,26),(8,23)],'crimson'); s.ell(15.5,15.5,9.5,8,(10,10,11,11)); s.ell(15.5,15.5,5.5,7,'red'); s.ell(15.5,15.5,2,6.5,(INK,)*4,edge=False)
    s.px(19,(12,11),(13,11),(12,12)); return s.done()

SURPRISES=dict(Soul=soul,Rubble=rubble,Torch=torch,Brazier=brazier,WakingEye=eye)
