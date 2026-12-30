"""Enemies, bosses and companions. Every function takes a walking pose from 0 to 3."""
from canvas import *

def skeleton(f=0):
    s=S(); b=-(f%2); st={0:(0,0),1:(2,0),2:(0,0),3:(0,2)}[f]
    for i,x in enumerate((12,18)): s.rows(24,[(x,x+1)]*(4-st[i]),'bone'); s.rows(28-st[i],[(x-(i==0),x+1+(i==1))]*2,'bone')
    s.rows(17+b,[(15,16)]*8,'bone'); s.rows(18+b,[(10,21),None,(11,20),None,(12,19)],'bone'); s.rows(23+b,[(11,20),(12,19)],'leather')
    for x in(8,22): s.rows(18+b,[(x,x+1)]*6,'bone')
    s.sym(5+b,[4,6,7,7,7,7,7,7,6,5,5,4],'bone')
    for x in(11,18): s.rows(10+b,[(x,x+2)]*3,(INK,)*4,edge=False); s.px(8,(x+1,11+b)); s.px(26,(x+1,11+b))
    s.px(INK,(15,13+b),(16,13+b),(13,15+b),(15,15+b),(17,15+b),(13,16+b),(15,16+b),(17,16+b)); s.px(31,(19,7+b),(20,8+b),(19,8+b))
    s.rows(13+b,[(24,24)]+[(23,25)]*8+[(21,27),(23,24),(23,24)],'iron'); s.px(1,(24,16+b),(25,18+b))
    return s.done()
def slime(f=0):
    s=S(); q=[0,1,0,-1][f]
    hw=[4,7,9,10,11,12,12,13,13,13,13,12]; hw=hw[:11-q]+[13]*(q>0)+[12]
    y=30-len(hw); s.sym(y,hw,'slime')
    s.rows(y+2,[(10,14),(9,12),(9,10)],(11,)*4,edge=False); s.px(19,(10,y+2),(11,y+2),(10,y+3))
    for x in(11,19): s.rows(y+5,[(x,x+1)]*3,(INK,)*4,edge=False); s.px(19,(x,y+5))
    s.px(INK,(15,y+8),(16,y+8)); s.px(14,(21,y+9),(22,y+8),(8,y+9)); return s.done()
def bat(f=0):
    s=S(); u=[-3,0,3,0][f]
    for d in(-1,1):
        c=lambda x,y:(15.5+d*x,y)
        s.poly([c(3,15),c(8,9+u),c(14,8+u),c(14,17+u/2),c(11,15+u/2),c(9,19+u/2),c(6,17),c(3,20)],'wing'); s.line([c(4,15),c(8,10+u),c(13,9+u)],(25,24,24,27),edge=False)
    s.ell(15.5,16,5,5.5,'wing'); s.rows(8,[[(11,11),(20,20)],[(11,12),(19,20)],[(11,13),(18,20)]],'wing')
    for x in(12,17): s.px(26,(x,14),(x+1,14),(x,15),(x+1,15)); s.px(11,(x,14))
    s.px(19,(14,18),(17,18),(14,19),(17,19)); s.px(INK,(15,18),(16,18)); return s.done()
def imp(f=0):
    s=S(); b=-(f%2); st={0:(0,0),1:(2,0),2:(0,0),3:(0,2)}[f]
    for d in(-1,1):
        c=lambda x,y:(15.5+d*x,y+b)
        s.poly([c(4,18),c(9,12-b),c(14,11-b*2),c(12,17),c(13,21),c(8,20)],'crimson')
    s.line([(19,24),(24,27),(27,24)],'red',1); s.px(8,(26,23),(28,23),(27,22))
    for i,x in enumerate((12,17)): s.rows(23,[(x,x+2)]*(5-st[i]),'red'); s.rows(28-st[i],[(x-(i==0),x+2+(i==1))]*2,'leather')
    s.sym(17+b,[4,5,5,5,5,4,4],'red'); s.sym(19+b,[2,3,3],(29,1,29,30),edge=False)
    s.sym(6+b,[4,6,7,7,7,7,7,7,6,5,3],'red'); s.rows(8+b,[(5,8),(6,8),(7,8)],'red'); s.rows(8+b,[(23,26),(23,25),(23,24)],'red')
    s.rows(2+b,[(8,8),(8,9),(8,10),(9,11),(9,12)],'bone'); s.rows(2+b,[(23,23),(22,23),(21,23),(20,22),(19,22)],'bone')
    for x in(12,18): s.px(11,(x,11+b),(x+1,11+b),(x,12+b),(x+1,12+b)); s.px(INK,(x+(x<16),12+b),(x+(x<16),11+b))
    s.rows(14+b,[(12,19),(14,17)],(INK,)*4,edge=False); s.px(19,(13,14+b),(15,14+b),(18,14+b)); return s.done()
def wraith(f=0):
    s=S(); b=[0,-1,-2,-1][f]; w=[0,1,0,-1][f]
    s.rows(6+b,[(12,19),(10,21),(9,22),(8,23),(8,23),(8,23),(8,23),(8,23),(8,23),(7,24),(6,25),(5,26),(5,26),(6,25),(8,23),(8,23),(9+w,23+w),(9+w,22+w),[(10+w,13+w),(15+w,21+w)],[(11+w,12+w),(16+w,20+w)],[(17+w,19+w)],[(18+w,18+w)]],'ghost')
    s.sym(9+b,[4,5,6,6,6,5,4],(24,24,24,24)); 
    for x in(12,18): s.px(18,(x,12+b),(x+1,12+b),(x,13+b),(x+1,13+b)); s.px(19,(x,12+b))
    for x,d in((3,0),(26,0)): s.rows(17+b,[(x,x+2),(x,x+2),[(x,x),(x+2,x+2)]],'silver')
    s.px(22,(12,20+b),(12,21+b),(18,19+b),(18,20+b),(18,21+b)); return s.done()
def boar(f=0):
    s=S(); k=f%2
    for i,x in enumerate((8,12,19,22)): s.rows(24,[(x,x+2)]*(5-(2 if (i%2)==k and f else 0)),'leather')
    s.ell(16,17.5,12,8.3,'fur'); s.rows(7,[(11,14),(9,18),(8,22)],'leather'); s.rows(10,[(6,9),(6,9),(7,9)],'fur'); s.rows(10,[(22,25),(22,25),(22,24)],'fur')
    s.ell(15.5,20,6.5,4.3,(5,4,31,30)); s.rows(19,[(12,19)]*3,(4,4,29,30)); s.px(6,(13,20),(18,20))
    for x in(9,21): s.px(INK,(x,15),(x+1,15),(x,16),(x+1,16)); s.px(8,(x,15))
    s.rows(19,[(7,7),(7,8),(8,9)],'bone'); s.rows(19,[(24,24),(23,24),(22,23)],'bone'); return s.done()

def boneking(f=0):
    s=S(96,96); b=[0,-1,-2,-1][f]
    s.poly([(24,44+b),(72,44+b),(86,92),(66,90),(56,93),(40,93),(30,90),(10,92)],'violet')
    for x,t in((22,0),(33,1),(62,1),(74,0)): s.line([(x+(8 if x<48 else -8),54+b),(x-(3 if x<48 else -3),89)],(25,24,24,24),2,edge=False)
    s.poly([(36,48+b),(60,48+b),(64,92),(32,92)],(25,25,24,23)); s.rows(88,[(12,84)]*3,'gold') if 0 else 0
    s.rows(46+b,[(45,50)]*30,'bone')
    for i,w in enumerate((13,13,12,10)): s.rows(51+b+i*6,[(48-w,47+w)]*3,'bone'); s.rows(53+b+i*6,[[(48-w,47-w+2),(45+w,47+w)]]*2,'bone',edge=False)
    s.poly([(36,74+b),(60,74+b),(56,82+b),(40,82+b)],'bone'); s.rows(72+b,[(33,62)]*4,'gold'); s.ell(47.5,74+b,4,4,'red')
    # arms
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.line([c(24,48),c(32,62),c(33,73)],'bone',5); s.ell(47.5+d*32,62+b,4,4,'bone')
        s.ell(47.5+d*24,47+b,12,8,'gold'); s.ell(47.5+d*24,46+b,7,4,'violet'); s.poly([c(31,43),c(38,33),c(35,47)],'bone')
    s.rows(42+b,[(26,69)]*2+[(24,71)]*5+[(28,67)]*2,'white')
    for x in range(28,70,7): s.px(INK,(x,45+b),(x,46+b),(x+3,47+b))
    # skull
    s.ell(47.5,25+b,19,17,'bone'); s.rows(36+b,[(35,60)]*9+[(37,58)]*2,'bone')
    for x in(39,56): s.ell(x,27+b,5.6,6,(25,25,25,25)); s.ell(x,28+b,2.6,2.8,(26,7,26,29))
    s.poly([(47,33+b),(48,33+b),(51,38+b),(44,38+b)],(INK,)*4,flat=2)
    s.rows(41+b,[(37,58)],(INK,)*4,edge=False)
    for x in range(38,59,4): s.rows(40+b,[(x,x)]*5,(INK,)*4,edge=False)
    s.line([(58,14+b),(55,18+b),(58,21+b)],(5,)*4,1,edge=False); s.px(31,*[(63-i//3,24+b+i) for i in range(10)])
    # crown
    pts=[(29,16),(27,3),(35,9),(40,1),(47.5,8),(55,1),(60,9),(68,3),(66,16)]
    s.poly([(x,y+b+3) for x,y in pts],'gold'); s.rows(16+b,[(30,65)]*5,'gold'); 
    for x,c in((35,'blue'),(47.5,'red'),(60,'blue')): s.ell(x,18+b,2.4,2.4,c)
    # sword
    s.poly([(78,20+b),(81,15+b),(84,20+b),(84,68+b),(78,68+b)],'steel'); s.line([(81,22+b),(81,66+b)],(24,24,22,22),1,edge=False); s.rows(67+b,[(70,91)]*4,'gold'); s.rows(71+b,[(79,83)]*10,'leather'); s.ell(81,83+b,3.4,3.4,'red'); s.rows(73+b,[(76,85)]*2+[(76,84)]*3,'bone')
    s.rows(72+b,[(11,18)]*3+[[(11,12),(14,15),(17,18)]]*4,'bone')
    return s.done()
def golem(f=0):
    s=S(96,96); b=[0,-1,-2,-1][f]; st={0:(0,0),1:(3,0),2:(0,0),3:(0,3)}[f]
    for i,x in enumerate((26,53)): s.poly([(x,72),(x+17,72),(x+19,92-st[i]),(x-3,92-st[i])],'rock'); s.line([(x+5,76),(x+9,82),(x+7,88-st[i])],'lava',2)
    s.poly([(20,36+b),(34,28+b),(62,28+b),(76,36+b),(74,60+b),(64,77+b),(32,77+b),(22,60+b)],'rock')
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.poly([c(30,50),c(43,48),c(46,72),c(42,82),c(30,82),c(27,70)],'rock'); s.line([c(35,54),c(39,62),c(34,69),c(38,77)],'lava',2)
        s.poly([c(20,36),c(26,25),c(38,24),c(45,34),c(43,48),c(29,52),c(21,46)],'rock'); s.poly([c(28,25),c(31,14),c(36,25)],'rock'); s.line([c(27,44),c(33,38),c(32,31)],'lava',2); s.line([c(33,38),c(40,40)],'lava',2)
    s.ell(47.5,52+b,12,12,(25,7,0,9)); s.ell(47.5,52+b,8.5,8.5,'lava'); s.ell(46,50+b,3.6,3.6,(19,11,19,19),edge=False)
    for a,z in(((37,45),(28,38)),((58,45),(67,39)),((39,62),(33,71)),((56,62),(61,72))): s.line([(a[0],a[1]+b),(z[0],z[1]+b)],'lava',2)
    s.poly([(34,14+b),(42,8+b),(54,8+b),(62,14+b),(63,28+b),(57,37+b),(39,37+b),(33,28+b)],'rock'); s.rows(17+b,[(35,60)]*3,(25,25,6,6),edge=False)
    for x in(37,51): s.poly([(x,21+b),(x+8,21+b),(x+7,26+b),(x+1,26+b)] ,'lava'); s.px(19,(x+2,22+b),(x+3,22+b))
    s.rows(31+b,[(39,56)]*3,(25,9,10,11)); s.px(INK,*[(x,y+b) for x in range(42,57,4) for y in(31,32,33)])
    for x,y in((25,60),(70,58),(44,72),(30,30),(66,33),(14,60),(82,64)): s.px(4,(x,y+b),(x+1,y+b),(x,y+1+b)); s.px(6,(x+4,y+4+b),(x+5,y+4+b),(x+5,y+5+b))
    for x,h in((41,4),(47,8),(53,5)): s.poly([(x-3,9+b),(x,9-h+b),(x+3,9+b)],'lava')
    return s.done()

STEP={0:(0,0),1:(2,0),2:(0,0),3:(0,2)}
def skull(s,x,y,eye=(8,26),w=7):
    """A skull whose middle is between the columns x-1 and x."""
    s.sym(y,[w-3,w-1,w,w,w,w,w,w,w-1,w-2,w-2,w-3],'bone',cx=x)
    for a in(x-w+2,x+w-5): s.rows(y+5,[(a,a+2)]*3,(INK,)*4,edge=False); s.px(eye[0],(a+1,y+6)); s.px(eye[1],(a+1,y+6))
    s.px(INK,(x-1,y+8),(x,y+8),*[(a,b) for a in range(x-w+4,x+w-4,2) for b in(y+10,y+11)])
def legs(s,f,b,mat='bone'):
    st=STEP[f]
    for i,x in enumerate((12,18)): s.rows(24,[(x,x+1)]*(4-st[i]),mat); s.rows(28-st[i],[(x-(i==0),x+1+(i==1))]*2,mat)
def archer(f=0):
    s=S(); b=-(f%2); legs(s,f,b)
    s.sym(17+b,[6,6,5,5,5,6,6],'green'); s.rows(22+b,[(10,21)],'leather')
    for x in(8,22): s.rows(18+b,[(x,x+1)]*5,'bone')
    s.sym(2+b,[2,4,6,7,8,9,9,9,9,9,9,9,8,7,6],'green')
    s.sym(7+b,[4,5,6,6,6,6,6,5,4],(25,25,24,24))
    s.sym(8+b,[4,5,5,5,5,4,3],'bone')
    for x in(12,17): s.rows(9+b,[(x,x+2)]*3,(INK,)*4,edge=False); s.px(11,(x+1,10+b))
    s.px(INK,(14,14+b),(16,14+b)); s.px(INK,(15,12+b),(16,12+b))
    s.line([(24,9+b),(27,13+b),(28,18+b),(27,23+b),(24,27+b)],'wood',2); s.line([(24,9+b),(24,27+b)],(20,)*4,1,edge=False)
    s.rows(17+b,[(24,26)]*3,'bone'); return s.done()
def necromancer(f=0):
    s=S(); b=[0,-1,-1,0][f]
    s.sym(16+b,[6,7,7,8,8,8,9,9,9,10,10,11,11][:13-b],'violet')
    s.rows(17+b,[(14,17)]*11,'night'); s.px(28,(15,19+b),(16,21+b),(15,23+b),(16,25+b))
    s.rows(18+b,[(6,9)]*3+[(5,8)]*3,'violet'); s.rows(24+b,[(5,7)]*2,'bone'); s.rows(18+b,[(22,25)]*3+[(23,26)]*3,'violet')
    s.sym(1+b,[2,4,6,7,8,9,9,9,9,9,9,9,8,7,6],'violet')
    s.sym(6+b,[4,5,6,6,6,6,6,6,5,4],(25,25,24,24)); s.sym(7+b,[4,5,5,5,5,5,4,3],'bone')
    for x in(12,17): s.rows(9+b,[(x,x+2)]*3,(INK,)*4,edge=False); s.px(28,(x+1,10+b)); s.px(29,(x+1,9+b))
    s.px(INK,(15,12+b),(16,12+b),(14,14+b),(16,14+b))
    s.rows(9+b,[(27,28)]*21,'wood'); s.ell(27.5,7+b,3.2,3.2,'leaf'); s.px(19,(26,6+b)); s.rows(22+b,[(26,29)]*2,'bone')
    s.px(12,(27,1+b),(25,2+b)); return s.done()
def shaman(f=0):
    s=S(); b=-(f%2); st=STEP[f]
    for i,x in enumerate((11,17)): s.rows(25,[(x,x+3)]*(5-st[i]),'orc')
    s.sym(17+b,[5,6,6,7,7,7,8,8,7],'brown'); s.sym(18+b,[4,3],'bone',edge=False); s.px(8,(15,20+b),(16,20+b))
    s.rows(18+b,[(6,8)]*6,'orc'); s.rows(18+b,[(23,25)]*5,'orc')
    s.sym(6+b,[5,7,8,8,8,8,8,8,7,6,4],'orc'); s.rows(10+b,[(3,8),(4,8),(6,8)],'orc'); s.rows(10+b,[(23,28),(23,27),(23,25)],'orc')
    for d in(-1,1):
        for x,h,m in((2,1,'red'),(5,2,'gold'),(8,4,'red')): s.line([(15.5+d*x,8+b),(15.5+d*(x+2),h+b)],m,2)
    s.rows(7+b,[(8,23)]*2,'leather'); s.rows(6+b,[(14,17)]*3,'bone'); s.px(INK,(14,7+b),(17,7+b))
    for x in(11,18): s.px(11,(x,11+b),(x+1,11+b),(x,12+b),(x+1,12+b)); s.px(INK,(x+(x<16),12+b))
    s.rows(14+b,[(12,19)],(INK,)*4,edge=False); s.px(19,(13,13+b),(13,14+b),(18,13+b),(18,14+b)); s.px(19,(11,14+b)) if 0 else None
    s.rows(8+b,[(27,28)]*22,'wood'); s.ell(27.5,7+b,3,3.4,'bone'); s.px(12,(26,7+b),(28,7+b)); s.rows(21+b,[(26,29)]*2,'orc'); return s.done()
def shieldbearer(f=0):
    s=S(); b=-(f%2); legs(s,f,b)
    s.sym(17+b,[6,6,6,6,5,5,5],'iron'); s.rows(16+b,[(23,25)]*7,'bone')
    s.line([(26,4+b),(26,25+b)],'steel',2); s.rows(20+b,[(23,29)],'gold')
    skull(s,16,4+b); s.sym(2+b,[4,6,7,8,8,8],'steel'); s.rows(7+b,[(7,9),(7,9),(7,9),(8,9)],'steel'); s.rows(7+b,[(22,24),(22,24),(22,24),(22,23)],'steel'); s.rows(2+b,[(15,16)]*9,'steel')
    s.rows(15+b,[(3,17)]*7+[(4,16),(4,16),(5,15),(6,14),(7,13),(9,11)],'steel'); s.rows(17+b,[(5,15)]*4+[(6,14)]*3+[(7,13),(8,12)],'crimson')
    s.rows(17+b,[(10,10)]*8,'gold',edge=False); s.rows(19+b,[(6,14)],'gold',edge=False); return s.done()
def ember(f=0):
    s=S(); b=[0,-1,-2,-1][f]; w=[0,1,0,-1][f]
    s.poly([(5,20+b),(6,12+b),(9,14+b),(10+w,5+b),(14,10+b),(17-w,1+b),(20,10+b),(23+w,6+b),(23,14+b),(27,11+b),(27,21+b),(22,28+b),(10,28+b)],(6,8,9,9))
    s.poly([(8,21+b),(10,15+b),(12,17+b),(14+w,11+b),(17,15+b),(20-w,11+b),(21,17+b),(24,16+b),(24,22+b),(20,27+b),(12,27+b)],(9,9,10,11),edge=False)
    s.ell(16,22+b,5.5,4.5,(10,10,11,19),edge=False)
    for x in(11,18): s.rows(18+b,[(x+(x<16),x+2),(x,x+2),(x,x+2)],(INK,)*4,edge=False); s.px(8,(x+1,20+b))
    s.rows(23+b,[(13,18),(14,17)],(INK,)*4,edge=False); s.px(8,(15,24+b),(16,24+b))
    s.px(10,(4,9-b),(28,5-b)); return s.done()
def sporecap(f=0):
    s=S(); b=-(f%2); st=STEP[f]
    for i,x in enumerate((11,17)): s.rows(26,[(x,x+3)]*(4-st[i]),'bone')
    s.sym(16+b,[6,6,7,7,7,7,7,7,6,5],'bone')
    s.sym(3+b,[4,7,9,11,12,13,14,14,14,14,13,11],'crimson'); s.rows(14+b,[(7,24)],(4,)*4); 
    for x,y,r in((10,9,2.6),(20,7,2.3),(25,11,1.9),(14,5,1.4),(16,12,1.5)): s.ell(x,y+b,r+.2,r,'bone',edge=False)
    for x in(11,18): s.rows(18+b,[(x,x+1)]*3,(INK,)*4,edge=False); s.px(12,(x,18+b))
    s.rows(22+b,[(14,17)],(INK,)*4,edge=False); s.px(12,(4,21-b),(27,18-b),(6,25+b)); s.px(13,(27,24+b),(3,17+b)); return s.done()
def slimelet(f=0):
    s=S(20,20); q=[0,1,0,-1][f]; hw=[3,5,6,7,7,8,8,8,7][:9-(q>0)]+([] if q>=0 else []); y=19-len(hw)
    s.sym(y,hw,'slime',cx=10); s.px(19,(6,y+2),(7,y+2),(6,y+3))
    for x in(7,12): s.px(INK,(x,y+4),(x,y+5),(x+1,y+4),(x+1,y+5)); s.px(19,(x,y+4))
    return s.done()
def spiderling(f=0):
    s=S(24,20); k=f%2
    for d in(-1,1):
        for i,(a,h,e) in enumerate(((7,4,17),(8,8,14),(7,13,10))):
            j=(i+k)%2; s.line([(11.5+d*3,11),(11.5+d*a,h-1+j if i<2 else 14),(11.5+d*(a+3),e+2-j)],'purple',1)
    s.ell(11.5,9,5.4,4.8,'violet'); s.rows(7,[(11,12),(10,13),(11,12)],'red',edge=False); s.ell(11.5,14,3.6,2.8,'violet')
    s.px(26,(9,14),(14,14)); s.px(29,(11,13),(12,13)); return s.done()
def webspinner(f=0):
    s=S(40,40); k=f%2
    for d in(-1,1):
        for i,(a,h,e) in enumerate(((9,6,24),(13,12,31),(12,20,37),(7,28,38))):
            j=((i+k)%2)*2; s.line([(19.5+d*5,20),(19.5+d*a,h+j/2),(19.5+d*(a+5 if i<3 else a+2),e-j)],'violet',2)
    s.ell(19.5,16,10.5,9.5,'violet'); s.ell(19.5,15,6,6.5,'purple',edge=False)
    for p in(((19.5,9),(19.5,21)),((14,12),(25,18)),((25,12),(14,18))): s.line(p,(19,20,20,19),1,edge=False)
    s.ell(19.5,27,6.5,5.4,'violet')
    for x,y in((15,26),(18,28),(21,28),(23,26)): s.px(26,(x,y),(x+1,y),(x,y+1),(x+1,y+1)); s.px(29,(x,y))
    s.rows(32,[[(16,17),(22,23)],[(16,17),(22,23)],[(17,17),(22,22)]],'bone'); return s.done()
def brute(f=0):
    s=S(48,48); b=-(f%2); st=STEP[f]
    for i,x in enumerate((13,26)): s.rows(36,[(x,x+8)]*(10-st[i]*2),'hide'); s.px(12,*[(x+2+q*3,45-st[i]*2) for q in range(2)])
    s.sym(17+b,[11,14,16,16,16,16,16,16,15,15,14,14,13,13,13,12,12],'hide',cx=24); s.ell(23.5,29+b,8,6,(14,13,12,12),edge=False)
    s.sym(33+b,[13,13,13,12,11,9],'leather',cx=24); s.rows(33+b,[(21,26)]*4,'bone'); s.px(INK,(22,34+b),(25,34+b),(23,36+b))
    s.line([(12,18+b),(33,33+b)],'leather',2)
    for x,o in((2,0),(38,0)): s.rows(18+b,[(x+2,x+6)]+[(x,x+7)]*6+[(x,x+6) if x<9 else (x+1,x+7)]*8+[(x,x+7)]*5,'hide'); s.rows(29+b,[(x,x+7)]*2,'leather')
    s.poly([(41,31+b),(46,31+b),(47,8+b),(44,4+b),(39,5+b),(38,12+b)],'wood'); s.px(20,(40,8+b),(45,10+b),(41,14+b)); s.rows(30+b,[(39,46)]*4,'hide')
    s.sym(4+b,[6,9,10,10,10,11,11,11,11,11,10,9,7],'hide',cx=24); s.rows(8+b,[(9,13),(10,13),(11,13)],'hide'); s.rows(8+b,[(34,38),(34,37),(34,36)],'hide')
    s.rows(8+b,[(15,32)]*2,(14,)*4,edge=False)
    for x in(18,27): s.px(11,(x,10+b),(x+1,10+b),(x+2,10+b),(x,11+b),(x+1,11+b),(x+2,11+b)); s.px(8,(x+1,11+b),(x+1,10+b))
    s.rows(13+b,[(17,30),(18,29)],(INK,)*4,edge=False); s.rows(11+b,[(18,19)]*3,'bone'); s.rows(11+b,[(28,29)]*3,'bone'); return s.done()
def servant(f=0):
    """A raised skeleton on the party's side: blue cloth and blue eyes tell it from the enemy's."""
    s=S(); b=-(f%2); legs(s,f,b)
    s.sym(17+b,[6,6,5,5,5,6,6],'blue'); s.rows(22+b,[(10,21)],'leather')
    for x in(8,22): s.rows(18+b,[(x,x+1)]*5,'bone')
    skull(s,16,5+b,(17,18)); s.sym(4+b,[5,7],'blue'); s.rows(6+b,[(23,25),(24,26)],'blue')
    s.rows(9+b,[(25,25)]+[(24,26)]*10+[(22,28),(24,25),(24,25),(24,25)],'steel'); return s.done()
def wolf(f=0):
    """Faces right."""
    s=S(); b=-(f%2); k=f%2
    for i,(x,m) in enumerate(((7,'iron'),(19,'iron'),(10,'steel'),(22,'steel'))): o=(2 if (i in(0,3))==bool(k) else -1) if f else 0; s.rows(22,[(x,x+2)]*3+[(x+o,x+2+o)]*5,m)
    s.poly([(7,15+b),(2,10+b),(1,14+b),(4,19+b),(8,20+b)],'steel'); s.ell(14.5,18.5+b,9.5,5.4,'steel'); s.ell(21,16+b,5,6,'steel')
    s.poly([(18,8+b),(20,3+b),(22,8+b),(24,3+b),(26,9+b),(31,13+b),(30,16+b),(24,17+b),(18,15+b)],'steel'); s.rows(14+b,[(25,29),(24,28)],'white',edge=False)
    s.px(INK,(30,12+b),(31,13+b),(30,13+b),(24,10+b),(24,11+b)); s.px(18,(25,10+b)); s.ell(18,21+b,4,2,'white',edge=False); return s.done()
def bear(f=0):
    """The Shapeshifter's bear. Faces right."""
    s=S(40,32); b=-(f%2); k=f%2
    for i,(x,m) in enumerate(((7,'leather'),(23,'leather'),(12,'fur'),(28,'fur'))): o=(2 if (i in(0,3))==bool(k) else -1) if f else 0; s.rows(21,[(x,x+4)]*4+[(x+o,x+5+o)]*6,m)
    s.ell(17.5,16+b,14,9,'fur'); s.ell(4,13+b,2.5,2.5,'fur')
    s.ell(27,6+b,3,3,'fur'); s.ell(34,6+b,2.6,2.6,'fur'); s.ell(30,12+b,8,7.4,'fur'); s.ell(35.5,14.5+b,3.8,3,'brown')
    s.px(INK,(38,12+b),(37,12+b),(38,13+b),(31,10+b),(31,11+b)); s.px(12,(32,10+b)); s.rows(17+b,[(33,37)],(INK,)*4,edge=False); s.px(19,(35,18+b))
    s.line([(12,13+b),(17,10+b),(22,13+b)],'leaf',1,edge=False); return s.done()

def broodmother(f=0):
    s=S(96,96); b=[0,-1,-2,-1][f]; k=f%2
    for d in(-1,1):
        for i,(a,h,e,z) in enumerate(((22,14,46,38),(33,24,66,46),(33,42,84,45),(22,58,92,34))):
            j=((i+k)%2)*3; s.line([(47.5+d*12,46+b),(47.5+d*a,h+j),(47.5+d*z,e-j)],'violet',6 if i<3 else 5); s.line([(47.5+d*a,h+j),(47.5+d*z,e-j)],(25,27,27,28),2,edge=False); s.ell(47.5+d*a,h+j,3.6,3.6,'purple')
    s.ell(47.5,33+b,27,25,'violet'); s.ell(47.5,30+b,20,19,'purple',edge=False)
    s.poly([(39,18+b),(56,18+b),(48,31+b)],'red'); s.poly([(48,29+b),(57,43+b),(38,43+b)],'red')
    for d in(-1,1):
        for y,x in((16,18),(26,21),(38,21)): s.ell(47.5+d*x,y+b,3,2.2,(24,27,28,29),edge=False)
    s.ell(47.5,64+b,18,15,'violet')
    for x,y,r in((40,60,4.2),(55,60,4.2),(34,66,2.8),(61,66,2.8),(43,69,2.4),(52,69,2.4),(39,52,2),(56,52,2)): s.ell(x,y+b,r,r,(25,7,26,29)); s.px(19,(int(x-r/2),int(y+b-r/2)))
    for d in(-1,1): s.poly([(47.5+d*9,74+b),(47.5+d*15,77+b),(47.5+d*13,86+b),(47.5+d*6,91+b),(47.5+d*8,83+b)],'bone')
    s.rows(75+b,[(43,52),(44,51)],(INK,)*4,edge=False); s.px(12,(46,79-b),(46,80-b),(47,83-b)); return s.done()
def mirequeen(f=0):
    s=S(96,96); b=[0,-1,-2,-1][f]; w=[0,1,2,1][f]
    for d in(-1,1):
        s.ell(47.5+d*33,76,13,14,'leaf'); s.rows(87,[(int(47.5+d*33)-13,int(47.5+d*33)+13)]*5,'leaf'); s.px(24,*[(int(47.5+d*33)-7+q*7,90) for q in range(3)])
    s.ell(47.5,64+b/2,36+w,29,'leaf'); s.ell(47.5,74+b/2,24+w,18,(13,12,11,11)); 
    for y in(68,75,82): s.rows(int(y+b/2),[(30,65)],(12,)*4,edge=False)
    s.ell(47.5,42+b,33,20,'leaf')
    for d in(-1,1):
        s.ell(47.5+d*20,25+b,10,10,'leaf'); s.ell(47.5+d*20,25+b,7,7,'gold'); s.rows(20+b,[(int(47.5+d*20)-1,int(47.5+d*20)+2)]*11,(INK,)*4,edge=False); s.px(19,(int(47.5+d*20)-4,22+b),(int(47.5+d*20)-3,22+b))
        s.ell(47.5+d*30,44+b,2.6,2,(14,14,12,12),edge=False); s.ell(47.5+d*25,36+b,2,1.6,(14,14,12,12),edge=False)
        s.poly([(47.5+d*22,76),(47.5+d*30,76),(47.5+d*33,92),(47.5+d*17,92)],'leaf')
    s.rows(47+b,[(18,77),(19,76),(21,74),(24,71),(29,66),(36,59)],'crimson'); s.ell(47.5,51+b,9,3,'pink',edge=False)
    for x in(24,70): s.poly([(x-2,47+b),(x+3,47+b),(x,54+b)],'bone')
    s.px(INK,(44,38+b),(45,38+b),(50,38+b),(51,38+b))
    s.poly([(34,19+b),(31,5+b),(39,12+b),(47.5,2+b),(56,12+b),(64,5+b),(61,19+b)],'gold'); s.rows(17+b,[(34,61)]*5,'gold')
    for x,c in((39,'violet'),(47.5,'red'),(56,'violet')): s.ell(x,19+b,2.2,2.2,c)
    for x,y in((16,66),(24,60),(74,62),(80,70),(20,76)): s.ell(x,y,2.4,2,(14,14,12,12),edge=False)
    for x,y in((8,52),(88,48),(12,40)): s.px(12,(x,y+b*2),(x+1,y+b*2),(x,y+1+b*2))
    return s.done()
def palelich(f=0):
    s=S(96,96); b=[0,-2,-3,-1][f]; w=[0,1,0,-1][f]
    s.poly([(30,44+b),(65,44+b),(76,70+b),(80+w,90+b),(70+w,84+b),(62,93+b),(54+w,85+b),(47,94+b),(39+w,85+b),(31,92+b),(25+w,84+b),(15+w,90+b),(20,68+b)],'ghost')
    s.poly([(39,46+b),(57,46+b),(60,86+b),(48,92+b),(36,86+b)],'violet'); s.line([(47.5,50+b),(47.5,86+b)],(27,28,28,29),2,edge=False)
    for y in(56,66,76): s.poly([(47,y-4+b),(51,y+b),(47,y+4+b),(43,y+b)],'blue')
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.poly([c(15,44),c(27,46),c(36,64),c(37,76),c(24,72),c(17,60)],'ghost'); s.poly([c(24,70),c(38,74),c(38,78),c(25,75)],'gold'); s.line([c(32,77),c(33,82)],'bone',4)
        s.poly([c(8,42),c(26,38),c(31,48),c(20,51),c(8,49)],'gold'); s.ell(47.5+d*24,43+b,3,3,'blue')
    s.poly([(26,24+b),(33,8+b),(62,8+b),(69,24+b),(68,42+b),(58,48+b),(37,48+b),(27,42+b)],'violet'); s.ell(47.5,28+b,17,18,(25,25,25,24))
    s.ell(47.5,25+b,15,14,'bone'); s.rows(35+b,[(38,57)]*6+[(39,56),(41,54)],'bone')
    for x in(41,54): s.ell(x,27+b,4.8,5.4,(25,)*4); s.ell(x,28+b,2.6,3,(16,17,18,19)); s.px(18,(x+(4 if x>47 else -5),23+b),(x+(5 if x>47 else -6),21+b))
    s.poly([(47,32+b),(48,32+b),(50,36+b),(45,36+b)],(INK,)*4,flat=2); s.rows(39+b,[(40,55)],(INK,)*4,edge=False)
    for x in range(41,56,3): s.rows(38+b,[(x,x)]*4,(INK,)*4,edge=False)
    s.poly([(31,15+b),(29,1+b),(37,8+b),(47.5,-2+b if f==0 else 0),(58,8+b),(66,1+b),(64,15+b)],'silver'); s.rows(13+b,[(31,64)]*5,'silver')
    for x in(38,47.5,57): s.ell(x,15+b,2.4,2.4,'blue')
    s.rows(26+b,[(82,84)]*66,'wood'); s.poly([(83,24+b),(75,18+b),(74,8+b),(78,14+b),(83,16+b),(88,14+b),(92,8+b),(91,18+b)],'silver'); s.ell(83,9+b,5,6,'blue'); s.px(19,(81,7+b),(81,6+b)); s.rows(78+b,[(79,87)]*4,'bone')
    for i,(x,y) in enumerate(((8,60),(12,34),(20,18),(92,44))): s.px(18,(x,y+((f+i)%4)*2),(x,y+1+((f+i)%4)*2))
    return s.done()

def headlessrider(f=0):
    """A knight without a head on a dead horse. It holds the head up like a lantern. Seen from the front, a little from the left."""
    s=S(96,96); b=[0,-2,-3,-1][f]; k=f%2
    # cloak behind it, blown to the right
    s.poly([(38,20+b),(62,20+b),(76,34+b),(90,52+b+k*2),(84,54+b),(88,66+b-k*2),(76,60+b),(70,68+b),(56,58+b),(36,56+b)],'crimson')
    # the horse: hind legs, body, front legs
    st=[(0,0),(5,0),(0,0),(0,5)][f]
    for i,x in enumerate((60,72)): s.poly([(x,62+b),(x+8,62+b),(x+7,76+b),(x+9,90-st[i]),(x+2,90-st[i]),(x+1,76+b)],'night'); s.rows(89-st[i],[(x+1,x+10)]*4,'iron')
    s.ell(56,60+b,25,14,'night')
    for x in(58,64,70): s.line([(x,50+b),(x+3,58+b),(x+1,68+b)],(2,)*4,1,edge=False)
    for i,x in enumerate((32,46)): s.poly([(x,60+b),(x+9,60+b),(x+7,76+b),(x+6,91-st[1-i]),(x-1,91-st[1-i]),(x+1,76+b)],'night'); s.rows(90-st[1-i],[(x-2,x+7)]*4,'iron'); s.px(9,(x-3,88-st[1-i]),(x+8,87-st[1-i])); s.px(10,(x+1,89-st[1-i]),(x+4,88-st[1-i]))
    # neck and skull of the horse
    s.poly([(30,66+b),(28,48+b),(20,36+b),(32,30+b),(44,42+b),(50,60+b),(42,70+b)],'night')
    for i in range(6): s.poly([(33+i*3,30+b+i*4),(44+i*3+k*2,27+b+i*4),(38+i*3,37+b+i*4)],(6,8,9,9),edge=False)
    s.poly([(18,32+b),(30,30+b),(33,38+b),(24,48+b),(16,62+b),(8,64+b),(6,57+b),(12,44+b)],'bone')
    s.poly([(22,33+b),(20,24+b),(26,30+b)],'night'); s.poly([(29,32+b),(31,23+b),(34,32+b)],'night')
    s.ell(21,41+b,3.4,3,(25,)*4); s.px(26,(20,41+b),(21,41+b),(21,42+b)); s.ell(9.5,59+b,1.6,1.8,(25,)*4)
    s.rows(63+b,[(9,16)],(INK,)*4,edge=False); s.line([(14,48+b),(27,52+b),(40,46+b)],'leather',2)
    # the rider
    s.poly([(44,52+b),(58,52+b),(56,68+b),(50,78+b),(43,76+b),(45,64+b)],'iron'); s.rows(75+b,[(39,50)]*4,'iron')
    s.poly([(38,24+b),(64,24+b),(62,42+b),(59,56+b),(43,56+b),(40,42+b)],'iron'); s.line([(51,28+b),(51,52+b)],(25,25,23,23),1,edge=False); s.rows(49+b,[(42,60)]*4,'leather'); s.rows(49+b,[(49,53)]*4,'gold')
    s.rows(19+b,[(45,57)]*6,'crimson'); s.ell(51,20+b,5.4,2.6,(25,6,6,7)); 
    for i in range(3): s.px(12,(48+i*3,15+b-((f+i)%4)*2),(48+i*3,14+b-((f+i)%4)*2))
    # the arm that holds the head up
    s.line([(40,28+b),(28,22+b),(24,12+b)],'iron',6); s.ell(39,27+b,7,6,'iron')
    s.ell(23,11+b,10,9.5,'orange'); s.ell(22.5,12+b,8,8,'bone'); s.rows(17+b,[(17,28)]*4,'bone')
    for x in(19,26): s.ell(x,12+b,2,2.2,(25,)*4,edge=False); s.px(12,(x,12+b),(x,13+b)); s.px(11,(x,11+b))
    s.rows(18+b,[(18,27)],(INK,)*4,edge=False); s.px(INK,*[(x,19+b) for x in range(19,28,2)])
    # the arm with the axe
    s.line([(64,28+b),(74,34+b),(78,42+b)],'iron',6); s.ell(64,27+b,7,6,'iron')
    s.line([(82,8+b),(77,62+b)],'wood',3); s.poly([(82,8+b),(94,2+b),(95,26+b),(81,22+b)],'silver'); s.poly([(80,9+b),(72,12+b),(79,20+b)],'silver'); s.rows(39+b,[(76,82)]*5,'iron')
    return s.done()

def nightshrieker(f=0):
    """A bat as wide as the hall is dark. Its mouth is half of its face."""
    s=S(96,96); u=[-8,0,8,2][f]; b=[0,2,-2,-3][f]
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.poly([c(8,46),c(20,24+u*.6),c(38,16+u),c(47,26+u),c(46,50+u*.7),c(42,66+u*.5),c(36,56+u*.5),c(31,72+u*.4),c(25,60+u*.4),c(19,74),c(12,66)],'wing')
        for x,y,q in((46,50,.7),(37,62,.5),(27,66,.4)): s.line([c(20,25+u*.6),c(x-1,y+u*q)],(25,24,24,27),2,edge=False)
        s.line([c(9,46),c(20,24+u*.6),c(38,16+u),c(47,26+u)],'purple',3); s.poly([c(18,25+u*.6),c(20,15+u*.6),c(23,23+u*.6)],'bone')
        s.line([c(6,74),c(8,84)],'leather',3); s.line([c(4,88),c(8,83),c(12,88)],'bone',2)
    s.ell(47.5,60+b,14,18,'violet'); 
    for i in range(4): s.poly([(39+i*4.5,58+b),(43+i*4.5,58+b),(41+i*4.5,66+b+i%2*4)],(24,27,28,28),edge=False)
    # ears
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.poly([c(5,24),c(12,2),c(20,-1 if b>0 else 2),c(22,26),c(14,32)],'violet'); s.poly([c(10,24),c(14,8),c(18,6),c(18,25)],(24,27,28,29),edge=False)
    s.ell(47.5,36+b,20,17,'violet')
    for d in(-1,1): s.ell(47.5+d*12,29+b,4,3.4,(25,7,26,11)); s.px(19,(int(47.5+d*12)-1,28+b)); s.line([(47.5+d*18,23+b),(47.5+d*7,26+b)],(25,)*4,2,edge=False)
    s.poly([(44,27+b),(51,27+b),(53,33+b),(47.5,31+b),(42,33+b)],'purple')
    # the mouth
    s.ell(47.5,43+b,12.5,10,(25,25,6,6)); s.ell(47.5,49+b,7,3.4,(7,8,29,29),edge=False)
    for x,h in((38,6),(43,9),(52,9),(57,6)): s.poly([(x-2,35+b+(h<9)),(x+2,35+b+(h<9)),(x,35+h+b)],'bone')
    for x in(41,46,49,54): s.poly([(x-1.6,52+b),(x+1.6,52+b),(x,47+b)],'bone')
    return s.done()

def emberdrake(f=0):
    s=S(96,96); b=[0,-1,-2,-1][f]; u=[0,-3,-5,-2][f]; w=[0,2,0,-2][f]
    # wings, which have to end below the upper edge of the picture
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.poly([c(12,48),c(20,24+u),c(34,13+u),c(46,18+u),c(46,34+u),c(41,30+u),c(38,46+u),c(32,40+u),c(28,56),c(18,58)],'orange')
        for x,y in((45,33),(37,44),(28,54)): s.line([c(21,23+u),c(x,y+u*.8)],(6,7,7,0),2,edge=False)
        s.line([c(12,48),c(20,24+u),c(34,13+u),c(46,18+u)],'crimson',4); s.poly([c(31,14+u),c(35,8+u),c(37,14+u)],'bone')
    # tail
    s.line([(66,78),(80,84),(90,78+w),(88,68+w)],'crimson',7); s.poly([(82,68+w),(88,56+w),(94,68+w)],'lava')
    # hind legs and body
    for d in(-1,1): s.ell(47.5+d*20,76,11,13,'crimson'); s.rows(86,[(int(47.5+d*22)-9,int(47.5+d*22)+9)]*5,'crimson'); s.px(2,*[(int(47.5+d*22)-7+q*6,90) for q in range(3)],*[(int(47.5+d*22)-6+q*6,90) for q in range(3)])
    s.poly([(32,46+b),(63,46+b),(69,66),(64,86),(31,86),(26,66)],'crimson')
    s.poly([(39,48+b),(56,48+b),(60,68),(56,86),(39,86),(35,68)],'gold')
    for y in range(54,86,6): s.rows(y,[(37,58)],(4,)*4,edge=False)
    s.ell(47.5,62,6,8,(9,10,11,19),edge=False)
    for d in(-1,1): s.line([(47.5+d*17,56+b),(47.5+d*24,66+b),(47.5+d*18,72+b)],'crimson',5); s.px(2,(int(47.5+d*18)-2,75+b),(int(47.5+d*18),76+b),(int(47.5+d*18)+2,75+b))
    # neck and head
    s.poly([(36,34+b),(59,34+b),(62,52+b),(33,52+b)],'crimson')
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.poly([c(10,16),c(19,10),c(23,3),c(25,14),c(15,24)],'bone'); s.poly([c(15,24),c(27,24),c(18,33)],'crimson')
    s.poly([(34,14+b),(42,8+b),(53,8+b),(61,14+b),(65,26+b),(60,34+b),(58,46+b),(52,50+b),(43,50+b),(37,46+b),(35,34+b),(30,26+b)],'crimson')
    for y in(11,17,23): s.poly([(45,y+3+b),(47.5,y-3+b),(50,y+3+b)],'lava')
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.poly([c(6,27),c(15,22),c(14,28),c(8,30)],(25,10,11,19)); s.px(INK,(int(47.5+d*10.5),26+b),(int(47.5+d*10.5),27+b),(int(47.5+d*10.5),25+b)); s.line([c(4,27),c(16,20)],(25,)*4,2,edge=False)
        s.ell(47.5+d*4.5,37+b,1.6,1.4,(25,)*4,edge=False)
    s.rows(41+b,[(38,57),(39,56),(40,55)],(25,7,9,10),edge=False)
    for x in(39,44,51,56): s.poly([(x-1.6,41+b),(x+1.6,41+b),(x,46+b)],'bone')
    for i,(x,y) in enumerate(((43,34),(52,34),(41,30),(54,30))): s.px((10,9,24)[(f+i)%3],(x,y+b-((f+i)%4)*2-2))
    return s.done()

def hungrybloom(f=0):
    """A flower that eats. It walks on its roots, and its whole head is a mouth."""
    s=S(96,96); b=[0,-1,-2,-1][f]; k=f%2; w=[0,2,0,-2][f]
    # roots to walk on
    for d in(-1,1):
        for i,(x,h,e) in enumerate(((14,72,20),(26,70,35),(36,74,45))): j=((i+k)%2)*3; s.line([(47.5+d*5,74),(47.5+d*x,h-j),(47.5+d*e,92-j)],'wood',5-i)
    # vines with small mouths
    for d in(-1,1):
        s.line([(47.5+d*8,72+b),(47.5+d*28,74+b),(47.5+d*38,60+b),(47.5+d*36+w,50+b)],'leaf',4)
        x,y=47.5+d*36+w,46+b; s.ell(x,y,8.5,7.5,'leaf'); s.poly([(x-7,y-5),(x+7,y-5),(x,y+4)],'crimson',edge=False)
        for q in(-5,0,5): s.poly([(x+q-1.6,y-6),(x+q+1.6,y-6),(x+q,y-1)],'bone')
    # stem and leaves
    s.poly([(38,52+b),(57,52+b),(60,70+b),(64,84),(31,84),(35,70+b)],'leaf')
    for y in(66,73,80): s.rows(y,[(39,56)],(14,)*4,edge=False)
    for d in(-1,1): s.poly([(47.5+d*6,80),(47.5+d*20,66+b),(47.5+d*31,72+b),(47.5+d*24,82),(47.5+d*10,86)],'green'); s.line([(47.5+d*9,82),(47.5+d*26,73+b)],(12,)*4,1,edge=False)
    # petals all around the head
    for x,y,rx,ry in((47.5,8,11,9),(22,14,12,11),(73,14,12,11),(12,34,11,11),(83,34,11,11),(22,53,12,9),(73,53,12,9)): s.ell(x,y+b,rx,ry,'pink'); s.ell(47.5+(x-47.5)*.82,33+(y-33)*.82+b,rx*.5,ry*.5,(27,28,28,28),edge=False)
    # lips, throat and tongue
    s.ell(47.5,33+b,31,25,'leaf'); s.ell(47.5,34+b,25,19.5,'crimson'); s.ell(47.5,36+b,17,13,(25,25,25,6)); s.ell(47.5,45+b,11,5.5,'pink'); s.line([(47.5,42+b),(47.5,49+b)],(28,)*4,1,edge=False)
    import math
    for q in range(16):
        a=q*math.pi/8+.2; c,t=math.cos(a),math.sin(a); r=.8 if q%2 else .68
        s.poly([(47.5+25*c-2.6*t,34+b+19.5*t+2.2*c),(47.5+25*c+2.6*t,34+b+19.5*t-2.2*c),(47.5+25*r*c,34+b+19.5*r*t)],'bone')
    # eyes on the upper lip
    for x,y,r in((30,17,4.4),(47.5,12,5.2),(65,17,4.4)): s.ell(x,y+b,r,r,'gold'); s.rows(int(y+b)-2,[(int(x),int(x)+1)]*5,(INK,)*4,edge=False); s.px(19,(int(x)-2,int(y+b)-2))
    for i,(x,y) in enumerate(((34,58),(60,60),(47,57))): o=((f+i)%4)*3; s.px(12,(x,y+o),(x,y+1+o),(x+1,y+1+o))
    return s.done()

def fallenseraph(f=0):
    """An angel whose light has gone out: a cracked mask, a broken halo and wings that lose their feathers."""
    s=S(96,96); b=[0,-2,-3,-1][f]; u=[0,-3,-5,-2][f]; w=[0,1,0,-1][f]
    # halo with a piece missing
    s.ell(47.5,14+b,17,13,'gold')
    # three pairs of wings
    for d in(-1,1):
        c=lambda x,y:(47.5+d*x,y+b)
        s.poly([c(8,50),c(26,58),c(36,72-u*.4),c(33,86-u*.4),c(26,80-u*.4),c(22,86-u*.3),c(16,72)],'silver')
        s.poly([c(8,42),c(24,24+u),c(40,12+u),c(47,16+u),c(46,34+u),c(43,44+u),c(39,40+u),c(37,54+u*.7),c(32,48+u*.7),c(28,60+u*.4),c(22,54),c(14,58)],'white')
        for x,y in((45,33),(38,50),(29,57)): s.line([c(20,33+u*.8),c(x-1,y+u*.7-3)],(21,)*4,1,edge=False)
        s.line([c(8,42),c(24,24+u),c(40,12+u),c(47,16+u)],'silver',4); s.poly([c(30,43),c(37,41+u*.7),c(36,53+u*.7),c(31,47+u*.6)],(24,23,22,21),edge=False)
    # robe
    s.poly([(38,42+b),(57,42+b),(62,66+b),(69+w,92+b),(60+w,87+b),(54,94+b),(47+w,88+b),(40,94+b),(34+w,87+b),(26+w,92+b),(33,66+b)],'white')
    s.poly([(43,56+b),(52,56+b),(55,86+b),(47.5,90+b),(40,86+b)],'crimson'); s.line([(47.5,60+b),(47.5,84+b)],'gold',2,edge=False); s.rows(67+b,[(43,52)]*2,'gold',edge=False)
    # breastplate
    s.poly([(34,38+b),(61,38+b),(60,52+b),(55,60+b),(40,60+b),(35,52+b)],'gold'); s.poly([(47.5,42+b),(52,49+b),(47.5,57+b),(43,49+b)],'silver'); s.ell(47.5,49+b,2,2.6,'red'); s.line([(56,40+b),(53,46+b),(57,51+b)],(5,)*4,1,edge=False)
    for d in(-1,1): s.ell(47.5+d*16,41+b,7,6,'gold')
    # left hand held up, right hand with the spear
    s.line([(31,43+b),(22,48+b),(20,38+b)],'white',5); s.ell(20,35+b,3,3.4,'silver'); s.ell(20,26+b,4,4,(9,10,11,19)); s.px(19,(19,25+b),(20,20+b),(14,26+b),(26,26+b))
    s.line([(64,43+b),(73,50+b),(77,50+b)],'white',5); s.line([(78,12+b),(78,90+b)],'gold',3); s.poly([(78,-1 if b<-1 else 1),(84,12+b),(80,20+b),(76,20+b),(72,12+b)],'silver'); s.rows(20+b,[(72,84)]*2,'gold'); s.rows(48+b,[(75,81)]*5,'silver')
    # head: hood and mask
    s.poly([(47.5,12+b),(57,18+b),(60,30+b),(55,40+b),(40,40+b),(35,30+b),(38,18+b)],'white'); s.poly([(40,20+b),(55,20+b),(56,30+b),(51,38+b),(44,38+b),(39,30+b)],'gold')
    for d in(-1,1): s.poly([(47.5+d*2,27+b),(47.5+d*7,25+b),(47.5+d*7,28+b),(47.5+d*3,29+b)],(25,)*4,flat=2); s.px(26,(int(47.5+d*5),27+b))
    s.line([(50,20+b),(52,25+b),(49,29+b),(52,35+b)],(25,)*4,1,edge=False); s.rows(34+b,[(46,49)],(INK,)*4,edge=False); s.px(26,(43,30+b),(43,32+b))
    for i,(x,y) in enumerate(((10,66),(88,60),(26,76),(66,78))): o=((f+i)%4)*3; s.px(19,(x+o//3,y+o),(x+1+o//3,y+o)); s.px(20,(x+1+o//3,y+1+o))
    return s.done()

def gravewarden(f=0):
    """The hunter in the ruins: a hood with nothing but eyes in it, a grave lantern and a scythe."""
    s=S(72,72); b=[0,-1,-2,-1][f]; w=[0,1,0,-1][f]
    s.poly([(25,26+b),(46,26+b),(54,48+b),(57+w,68+b),(50+w,63+b),(44,70+b),(38+w,63+b),(32,70+b),(26+w,63+b),(20,69+b),(14+w,64+b),(18,46+b)],'night')
    s.poly([(31,34+b),(40,34+b),(43,62+b),(35,66+b),(28,61+b)],(25,25,25,24)); s.line([(35,36+b),(35,60+b)],(12,12,12,11),1,edge=False)
    # the arm with the lantern
    s.poly([(24,30+b),(14,38+b),(10,46+b),(17,49+b),(25,42+b)],'night'); s.rows(46+b,[(9,14)]*3,'bone')
    s.rows(49+b,[(11,12)]*3,'iron'); s.rows(52+b,[(8,15),(7,16)],'iron'); s.rows(54+b,[(8,15)]*8,(13,12,11,19)); s.rows(62+b,[(7,16),(8,15)],'iron'); s.rows(54+b,[[(8,8),(15,15)]]*8,(25,)*4,edge=False); s.ell(11.5,57.5+b,1.8,2.4,(19,)*4,edge=False)
    # the arm with the scythe
    s.line([(59,10+b),(56,68+b)],'wood',3); s.poly([(47,30+b),(57,36+b),(60,43+b),(53,46+b),(46,41+b)],'night'); s.rows(40+b,[(55,60)]*4,'bone')
    s.poly([(62,6+b),(61,13+b),(50,11+b),(38,14+b),(29,22+b),(33,11+b),(44,4+b),(55,3+b)],'silver'); s.rows(5+b,[(57,62)]*8,'iron')
    # the hood
    s.poly([(35,9+b),(45,14+b),(50,26+b),(47,36+b),(40,40+b),(30,40+b),(23,36+b),(20,26+b),(25,14+b)],'night'); s.ell(35,28+b,9.5,9.5,(25,)*4)
    for x in(31,39): s.ell(x,28+b,2.4,2,(13,12,11,11),edge=False); s.px(19,(x,28+b))
    s.rows(39+b,[(25,45)]*3,'gold')
    for i,(x,y) in enumerate(((6,60),(20,66),(63,58),(50,20))): s.px(12,(x,y-((f+i)%4)*3),(x,y+1-((f+i)%4)*3))
    return s.done()

def egg(f=0):
    """A spider's egg on a bed of web, with legs moving inside."""
    s=S(); k=(0,1,0,-1)[f]
    s.rows(25,[(6,25),(4,27),(3,28),(5,26)],'white'); s.px(20,(3,24),(28,23),(2,27),(29,28))
    s.sym(6,[3,5,6,7,8,8,9,9,10,10,10,10,10,10,10,9,9,8,7,5],'bone')
    s.ell(15.5+k,17,5,5.5,(25,24,27,28),edge=False)
    for d in(-1,1): s.line([(15.5+k+d*3,16),(15.5+k+d*7,13+k*d),(15.5+k+d*7,18)],(24,24,24,24),1,edge=False)
    s.px(26,(14+k,18),(17+k,18)); s.px(19,(11,10),(12,9),(11,11)); s.px(31,(20,11),(21,12),(19,8)); return s.done()
def soullantern(f=0):
    """A soul in a cage of iron on a post of bone."""
    s=S(); b=(0,1,0,-1)[f]
    s.rows(28,[(10,21),(9,22),(9,22)],'stone'); s.rows(22,[(15,16)]*6,'bone')
    s.sym(5,[2,4,6],'iron'); s.rows(3,[(15,16)]*2,'iron'); s.rows(8,[(9,22)]*12,(16,17,18,19)); s.rows(20,[(8,23),(10,21)],'iron')
    s.ell(15.5,14.5+b/2,3.2,3.6,(18,19,19,19),edge=False); s.px(19,(15,9-b),(16,10-b))
    for x in(9,22): s.rows(8,[(x,x)]*12,(25,24,24,23),edge=False)
    s.px(INK,(14,14),(17,14),(15,17),(16,17)); return s.done()

# The ones that wait deeper down.
FLESH=(24,22,21,20)
class Tall(S):
    """A canvas with room above and to the left, so everything drawn on it moves down and to the right."""
    def __init__(s,w,h,top,left=0): S.__init__(s,w+left,h+top); s.top,s.left=top,left
    def rows(s,y0,sp,mat,**k): S.rows(s,y0+s.top,[None if r is None else [(a+s.left,b+s.left) for a,b in (r if isinstance(r,list) else [r])] for r in sp],mat,**k)
    def ell(s,cx,cy,rx,ry,mat,**k): S.ell(s,cx+s.left,cy+s.top,rx,ry,mat,**k)
    def poly(s,pts,mat,**k): S.poly(s,[(x+s.left,y+s.top) for x,y in pts],mat,**k)
    def line(s,pts,mat,w=1,**k): S.line(s,[(x+s.left,y+s.top) for x,y in pts],mat,w,**k)
    def px(s,c,*pts): S.px(s,c,*[(x+s.left,y+s.top) for x,y in pts])
def ghoul(f=0):
    s=S(36,34); b=-(f%2); st=STEP[f]; k=[0,1,0,-1][f]
    for i,x in enumerate((12,20)): s.rows(26,[(x,x+3)]*(5-st[i]),FLESH); s.rows(31-st[i],[(x-1,x+4)],FLESH)
    s.sym(18+b,[8,9,9,8,7,7,6,6],FLESH,cx=18)
    for y in(21,23): s.rows(y+b,[(13,16),],(23,)*4,edge=False); s.rows(y+b,[(19,22)],(23,)*4,edge=False)
    s.rows(25+b,[(11,24),(11,23),[(12,15),(18,22)],[(13,14),(20,21)]],'leather')
    for d in(-1,1):
        c=lambda x,y:(17.5+d*x,y+b+d*k)
        s.line([c(9,19),c(13,24),c(12,29)],FLESH,4)
        for q in(-2,0,2): s.line([c(12+q,30),c(12.5+q,32)],'bone',1,edge=False)
    s.sym(4+b,[4,7,8,9,9,9,9,9,9,9,9,8,7,5],FLESH,cx=18)
    for d in(-1,1): c=lambda x,y:(17.5+d*x,y+b); s.poly([c(8,8),c(12,7),c(11,12),c(8,13)],FLESH)
    for x in(11,20): s.rows(8+b,[(x+1,x+3),(x,x+4),(x,x+4),(x+1,x+3)],(INK,)*4,edge=False); s.px(11,(x+2,9+b),(x+2,10+b)); s.px(10,(x+(x<18)*2+1,10+b))
    s.rows(13+b,[(11,24),(11,24),(12,23)],(6,7,7,7),edge=False)
    for x in range(11,25,2): s.px(19,(x,13+b)); s.px(2,(x+1,15+b)) if x<23 else None
    s.px(8,(13,17+b),(14,18+b),(21,17+b)); s.px(13,(15,5+b),(16,6+b),(21,6+b),(12,20+b),(23,22+b),(13,23+b),(10,12+b)); s.px(6,(17,4+b),(18,5+b),(17,6+b),(19,5+b)); return s.done()
def banshee(f=0):
    s=Tall(34,36,2); b=[0,-1,-2,-1][f]; w=[0,1,0,-1][f]; v=[0,1,2,1][f]
    s.poly([(9,12+b),(24,12+b),(30+w,27+b),(26+w,25+b),(24+w,33+b),(20+w,29+b),(16+w,35+b),(13+w,29+b),(8+w,33+b),(7+w,25+b),(2+w,27+b)],'white')
    s.poly([(12,18+b),(21,18+b),(25+w,28+b),(20+w,27+b),(16+w,33+b),(12+w,27+b),(8+w,28+b)],'teal')
    for x in(14,18): s.line([(x+.5,21+b),(x+w,29+b)],(16,)*4,1,edge=False)
    for d in(-1,1): c=lambda x,y:(16.5+d*x,y+b); s.line([c(6,19),c(11,17-v),c(13,11-v)],(16,21,20,19),3); s.line([c(12,10-v),c(11,7-v)],(20,)*4,1); s.line([c(14,10-v),c(15,7-v)],(20,)*4,1)
    s.sym(2+b,[4,7,8,9,9,9,9,9,8,8,8,8,8],'white',cx=17)
    s.sym(6+b,[4,6,6,6,6,6,6,5,5,4,3],(21,20,20,19),cx=17)
    for x in(12,18): s.rows(8+b,[(x,x+3),(x,x+3),(x+1,x+2)],(INK,)*4,edge=False); s.px(18,(x+1,9+b),(x+2,9+b))
    s.rows(12+b,[(15,18),(14,19),(14,19),(14,19),(15,18)],(INK,)*4,edge=False); s.px(7,(16,16+b),(17,16+b)); s.px(17,(12,11+b),(21,11+b),(12,13+b),(21,12+b)); return s.done()
def broodcarrier(f=0):
    s=S(44,42); k=f%2; b=-k
    for d in(-1,1):
        for i,(a,h,e) in enumerate(((10,14,27),(15,17,34),(14,24,39),(8,31,40))):
            j=((i+k)%2)*2; s.line([(21.5+d*6,24),(21.5+d*a,h+j/2),(21.5+d*(a+5 if i<3 else a+2),e-j)],'brown',2)
    s.ell(21.5,16+b,13.5,12.5,'bone')
    s.line([(9,20+b),(17,27+b),(26,27+b),(34,20+b)],(31,31,2,2),1,edge=False); s.line([(12,8+b),(20,13+b),(30,6+b)],(31,31,2,2),1,edge=False)
    # the young look out of the sac
    for i,(x,y) in enumerate(((15,13),(27,12),(21,8),(12,20),(21,19),(30,20))):
        u=((f+i)%4==0); s.ell(x,y+b,3,2.6,'violet'); s.px(26,(x-1,y+b),(x+1,y+b)); s.px(27,(x-3,y+b+2-u),(x+3,y+b+2-u))
    s.ell(21.5,30+b/2,8,6.2,'brown')
    for x,y in((16,29),(19,31),(23,31),(26,29)): s.px(8,(x,y),(x+1,y),(x,y+1),(x+1,y+1)); s.px(29,(x,y))
    s.rows(35,[[(17,18),(25,26)],[(17,18),(25,26)],[(18,18),(25,25)]],'bone'); return s.done()
def leaper(f=0):
    s=S(42,36); b=[0,-1,-2,-1][f]; w=[0,1,0,-1][f]
    # the legs it jumps with
    for d in(-1,1):
        c=lambda x,y:(20.5+d*x,y)
        s.line([c(6,22+b),c(14,8+b),c(18,31)],(4,1,3,2),3); s.ell(20.5+d*12,13+b,3.4,5,(4,1,3,2)); s.rows(31,[(int(20.5+d*18)-2,int(20.5+d*18)+2)]*2,(4,1,3,2))
        s.line([c(5,25+b),c(9,28),c(8,33)],(4,1,3,2),2)
        s.line([c(3,12+b),c(8,3+b),c(16+w*d,1+b)],(31,)*4,1)
    s.ell(20.5,18+b,8,9,(4,1,3,2))
    for y in(12,15): s.rows(y+b,[(15,26)],(1,)*4,edge=False)
    s.ell(20.5,23+b,8.5,7.5,(4,1,3,2))
    for x in(14,23): s.ell(x+2,20+b,2.6,2.8,(25,6,7,8)); s.px(29,(x+1,19+b))
    s.rows(26+b,[(15,26),(15,26),(16,25)],(6,)*4,edge=False)
    for x in range(15,27,3): s.px(19,(x,26+b),(x+1,26+b),(x,27+b))
    for d in(-1,1): s.line([(20.5+d*4,29+b),(20.5+d*6,32+b)],'bone',2)
    return s.done()
def salamander(f=0):
    s=Tall(40,36,3); b=-(f%2); st=STEP[f]; w=[0,2,0,-2][f]
    s.line([(26,27),(33,26),(35+w/2,19),(32+w,13)],'orange',4); s.poly([(28+w,14),(30+w,6),(32+w,9),(34+w,4),(36+w,13),(32+w,16)],'lava')
    for i,(x,y) in enumerate(((12,12),(18,8),(24,12))): u=((f+i)%3)*1.5; s.poly([(x-4,y+6+b),(x-3,y+b),(x,y-6-u+b),(x+2,y+b),(x+4,y+6+b)],'lava')
    for i,x in enumerate((6,24)): s.rows(26-0,[(x,x+6)]*(6-st[i]),'orange'); s.px(6,*[(x+q*3,31-st[i]) for q in range(3)])
    s.ell(18,23+b,10.5,7.5,'orange'); s.ell(18,26+b,6.5,5,(9,10,11,19),edge=False)
    s.poly([(7,15+b),(12,11+b),(24,11+b),(29,15+b),(31,20+b),(26,25+b),(10,25+b),(5,20+b)],'orange')
    for x,y in((13,13),(22,13),(18,15),(9,17),(27,17)): s.px(6,(x,y+b),(x+1,y+b),(x,y+1+b))
    for x in(9,24): s.ell(x+1.5,15.5+b,2.6,2.6,(6,10,11,19)); s.px(INK,(x+1,15+b),(x+1,16+b),(x+2,15+b),(x+2,16+b)); 
    s.rows(20+b,[(8,28),(9,27),(11,25)],(6,7,9,10),edge=False); s.px(11,*[(x,21+b) for x in range(12,25,3)]); s.px(6,(16,18+b),(20,18+b)); return s.done()
def hollowarmor(f=0):
    s=Tall(40,38,4); b=-(f%2); st=STEP[f]
    for i,x in enumerate((11,20)): s.rows(26,[(x,x+5)]*(8-st[i]),'steel'); s.rows(29-st[i]//2,[(x,x+5)],'gold',edge=False); s.rows(34-st[i],[(x-1,x+6)]*2,'iron')
    s.sym(15+b,[8,9,9,9,9,8,8,7,7,8,8],'steel',cx=19); s.rows(23+b,[(11,26)]*2,'gold'); s.rows(16+b,[(18,19)]*7,'iron',edge=False)
    for x in(13,22): s.rows(17+b,[(x,x+2)],(8,)*4,edge=False); s.rows(19+b,[(x,x+2)],(9,)*4,edge=False)
    # the mace
    s.line([(33,9+b),(33,29+b)],'wood',2); s.ell(33,8+b,4.6,4.6,'iron'); 
    for x,y in((33,1),(27,7),(39,7),(33,13)): s.px(20,(x,y+b),(x,y+b+1))
    for d in(-1,1): c=lambda x,y:(18.5+d*x,y+b); s.ell(18.5+d*11,17+b,5,4.6,'steel'); s.line([c(12,20),c(13,25)],'iron',4)
    s.ell(5,26+b,2.8,2.8,'steel'); s.ell(33,24+b,2.8,2.8,'steel')
    s.sym(2+b,[4,6,7,7,7,7,7,7,7,7,6,5],'steel',cx=19); s.rows(-0+b,[(18,19)]*5,'crimson'); s.poly([(18,2+b),(14,-1+b),(9,1+b),(12,3+b)],'crimson')
    s.rows(6+b,[(13,24),(13,24),(14,23)],(INK,)*4,edge=False); s.px(8,(14,7+b),(15,7+b),(22,7+b),(23,7+b)); s.px(10,(15,7+b),(22,7+b))
    s.rows(5+b,[(18,19)]*8,'gold',edge=False)
    for x in(14,16,21,23): s.px(INK,(x,11+b),(x,12+b)) 
    return s.done()
def armorheap(f=0):
    s=Tall(38,28,2); g=(8,9,10,9)[f]; j=(0,0,1,0)[f]
    s.line([(5,24),(24,18)],'wood',2); s.ell(5,22,4,4,'iron'); s.px(20,(1,22),(5,18))
    s.ell(28,21,6,5,'steel'); s.poly([(8,26),(10,16),(27,14),(32,26)],'steel'); s.rows(20,[(11,28)]*2,'gold'); s.rows(24,[(5,12)]*3,'iron'); s.rows(23,[(26,35)]*4,'steel')
    s.px(g,(15,18),(16,18),(23,23),(24,23),(14,24))
    s.poly([(12,6-j),(16,2-j),(23,3-j),(26,8-j),(24,15-j),(14,14-j)],'steel'); s.rows(7-j,[(13,24),(13,24),(14,24)],(INK,)*4,edge=False); s.px(g,(15,8-j),(16,8-j),(21,8-j),(22,8-j)); s.rows(6-j,[(18,19)]*7,'gold',edge=False)
    s.poly([(19,3-j),(24,0),(30,2),(26,4)],'crimson'); return s.done()
def biletoad(f=0):
    s=S(40,34); q=[0,1,0,-1][f]; b=-(q>0); t=(15,13,12,11)
    for d in(-1,1): s.ell(19.5+d*13,24,5.5,7,t); s.rows(29,[(int(19.5+d*14)-4,int(19.5+d*14)+4)]*2,t)
    s.ell(19.5,20+b,14,10.5,t)
    for x in(12,26): s.ell(x+.5,9+b,4.6,4.4,t); s.ell(x+.5,9+b,2.8,2.8,(6,10,11,19)); s.rows(9+b,[(x-1,x+2)],(INK,)*4,edge=False)
    s.ell(19.5,25+b/2,10+q*.8,6.5+q*.6,(0,10,11,19))
    s.rows(17+b,[(8,31),[(7,8),(31,32)]],(INK,)*4,edge=False); s.px(INK,(17,14+b),(22,14+b))
    for x,y in((9,20),(30,20),(19,10),(8,15),(32,16),(23,12),(15,12)): s.ell(x,y+b,1.5,1.3,'purple',edge=False)
    s.px(13,(16,22),(17,23),(22,22)); s.px(12,(13,18+b),(13,19+b),(13,20+b),(27,18+b),(27,19+b)); s.rows(30,[(11,14),],t); s.rows(30,[(25,28)],t); return s.done()
def wisp(f=0):
    s=S(32,34); b=[0,-1,-2,-1][f]; w=[0,1,0,-1][f]
    s.poly([(6,22+b),(6,15+b),(9,17+b),(10+w,7+b),(14,12+b),(17-w*2,1+b),(20,11+b),(24+w,6+b),(23,16+b),(26,14+b),(26,22+b),(21,29+b),(11,29+b)],(15,16,17,18))
    s.poly([(9,22+b),(11,16+b),(13,18+b),(16-w,9+b),(19,17+b),(21,15+b),(23,22+b),(19,27+b),(13,27+b)],(17,18,18,19),edge=False)
    s.ell(16,23+b,4.6,4,(18,19,19,19),edge=False)
    for x in(11,18): s.rows(19+b,[(x,x+2)]*3+[(x+1,x+1)],(INK,)*4,edge=False); s.px(11,(x+1,20+b))
    s.rows(25+b,[(14,17)],(INK,)*4,edge=False); s.px(INK,(13,24+b),(18,24+b))
    for i,(x,y) in enumerate(((3,20),(29,16),(4,9),(27,28))): s.px(18,(x,y-(f+i)%4)); s.px(17,(x,y+1-(f+i)%4))
    return s.done()
def gargoyle(f=0):
    s=Tall(48,36,3); u=[-4,0,3,0][f]; b=[0,-1,-2,-1][f]; m=(25,22,21,20)
    for d in(-1,1):
        c=lambda x,y:(23.5+d*x,y+b)
        s.poly([c(5,16),c(11,7+u),c(22,4+u),c(21,14+u),c(18,13+u),c(17,20+u/2),c(13,17+u/2),c(11,24),c(5,24)],(24,23,22,21)); s.line([c(5,16),c(11,7+u),c(22,4+u)],m,2)
        for x,y in((20,14+u),(16,20+u/2)): s.line([c(11,8+u),c(x,y)],(24,)*4,1,edge=False)
    for i,d in enumerate((-1,1)): c=lambda x,y:(23.5+d*x,y+b); s.line([c(4,26),c(6,30),c(5,33)],m,4); s.px(20,(int(23.5+d*4),34+b),(int(23.5+d*7),34+b))
    s.sym(15+b,[7,8,8,8,7,7,7,6,6,6,6,5],m,cx=24); s.rows(19+b,[(20,27),(20,27),(21,26)],(22,22,21,21),edge=False)
    for d in(-1,1): c=lambda x,y:(23.5+d*x,y+b); s.line([c(8,17),c(10,23),c(6,26)],m,3); s.px(20,c(5,27) and (int(23.5+d*5),27+b),(int(23.5+d*7),27+b)); s.poly([c(4,6),c(8,3),c(9,-1),c(11,5),c(7,9)],'bone')
    s.sym(5+b,[5,6,7,7,7,7,7,7,6,5,4],m,cx=24)
    s.line([(17,8+b),(22,10+b)],(25,)*4,1,edge=False); s.line([(30,8+b),(25,10+b)],(25,)*4,1,edge=False)
    for x in(18,26): s.rows(9+b,[(x+(x<20),x+3-(x>20)),(x,x+3)],(25,)*4,edge=False); s.px(8,(x+1,10+b),(x+2,10+b)); s.px(10,(x+1+(x<20),10+b))
    s.rows(13+b,[(20,27)],(25,)*4,edge=False); s.px(19,(20,12+b),(27,12+b),(20,13+b),(27,13+b)); s.px(25,(28,6+b),(27,7+b),(20,17+b),(21,18+b)); s.px(13,(18,20+b),(29,16+b)); return s.done()
def cantor(f=0):
    s=Tall(34,38,7); b=[0,-1,-1,0][f]; o=(3,4,5,4)[f]
    # a halo of rays
    for i in range(12):
        import math
        a=i*math.pi/6+(math.pi/24)*(f%2); s.line([(16.5+10*math.cos(a),11+b+10*math.sin(a)),(16.5+(13+i%2)*math.cos(a),11+b+(13+i%2)*math.sin(a))],(10,)*4,1)
    s.sym(18+b,[6,7,8,8,8,9,9,9,10,10,10,11,11,11,11,12,12,12][:18-b],'white',cx=17)
    s.rows(19+b,[(15,18)]*(17-b),'gold'); s.rows(19+b,[(16,17)]*(17-b),'crimson',edge=False)
    s.sym(5+b,[5,7,7,7,7,7,7,7,7,6,5],'bone',cx=17)
    s.poly([(9,7+b),(12,0+b),(16.5,-4+b if b==0 else -3),(21,0+b),(24,7+b)],'white'); s.rows(6+b,[(9,24)]*2,'gold'); s.rows(1+b,[(16,17)]*5,'gold',edge=False); s.rows(3+b,[(14,19)],'gold',edge=False)
    for x in(11,19): s.rows(9+b,[(x,x+3)]*3,(INK,)*4,edge=False); s.px(11,(x+1,10+b),(x+2,10+b))
    s.rows(13+b,[(15,18)]*min(o,4),(INK,)*4,edge=False); s.px(7,(16,15+b),(17,15+b))
    # an open book
    for d in(-1,1): c=lambda x,y:(16.5+d*x,y+b); s.line([c(8,20),c(12,24),c(8,28)],'white',4)
    s.poly([(6,25+b),(16,27+b),(17,27+b),(27,25+b),(27,33+b),(17,35+b),(16,35+b),(6,33+b)],'crimson'); s.poly([(8,24+b),(16,26+b),(16,33+b),(8,31+b)],(20,20,19,19)); s.poly([(17,26+b),(25,24+b),(25,31+b),(17,33+b)],(20,20,19,19))
    for y in(27,29): s.line([(10,y+b),(14,y+1+b)],(21,)*4,1,edge=False); s.line([(19,y+1+b),(23,y+b)],(21,)*4,1,edge=False)
    return s.done()

# In the order of EnemyType, BossType and CompanionType.
ENEMIES=dict(Skeleton=skeleton,Bat=bat,Archer=archer,Slime=slime,Slimelet=slimelet,Brute=brute,Spiderling=spiderling,Webspinner=webspinner,Imp=imp,
    Ember=ember,Boar=boar,Sporecap=sporecap,WitchDoctor=shaman,Shieldbearer=shieldbearer,Wraith=wraith,Necromancer=necromancer,
    Ghoul=ghoul,Banshee=banshee,BroodCarrier=broodcarrier,Leaper=leaper,Salamander=salamander,HollowArmor=hollowarmor,ArmorHeap=armorheap,
    BileToad=biletoad,Wisp=wisp,Gargoyle=gargoyle,Cantor=cantor,Gravewarden=gravewarden,Egg=egg,SoulLantern=soullantern)
# Eyes in pose 0 of everyone who can lie around a key: left, top, right and bottom, the colour of the lid and that of the line below it.
EYES=dict(Skeleton=([(11,10,13,12),(18,10,20,12)],2,INK),Bat=([(12,14,13,15),(17,14,18,15)],27,INK),Archer=([(12,9,14,11),(17,9,19,11)],2,INK),
    Slime=([(11,23,12,25),(19,23,20,25)],12,INK),Brute=([(17,10,20,13),(27,10,30,13)],13,INK),Spiderling=([(9,14,9,14),(11,13,12,13),(14,14,14,14)],INK,INK),
    Webspinner=([(15,26,16,27),(23,26,24,27),(18,28,19,29),(21,28,22,29)],27,INK),Imp=([(12,11,13,12),(18,11,19,12)],8,INK),
    Ember=([(11,18,13,20),(18,18,20,20)],10,INK),Boar=([(9,15,10,16),(21,15,22,16)],4,INK),Sporecap=([(11,18,12,20),(18,18,19,20)],2,INK),
    WitchDoctor=([(11,11,12,12),(18,11,19,12)],12,INK),Shieldbearer=([(11,9,13,11),(18,9,20,11)],24,INK),Wraith=([(12,12,13,13),(18,12,19,13)],24,21),
    Necromancer=([(12,9,14,11),(17,9,19,11)],2,INK),Ghoul=([(11,8,15,11),(20,8,24,11)],22,INK),Banshee=([(12,10,15,12),(18,10,21,12)],20,24),
    BroodCarrier=([(16,29,17,30),(19,31,20,32),(23,31,24,32),(26,29,27,30)],4,INK),Leaper=([(14,18,18,22),(23,18,27,22)],1,INK),Salamander=([(8,16,13,20),(23,16,28,20)],9,INK),
    HollowArmor=([(14,11,15,11),(22,11,23,11)],INK,INK),BileToad=([(10,7,15,10),(24,7,29,10)],12,INK),Wisp=([(11,19,13,21),(18,19,20,21)],19,16),
    Gargoyle=([(18,12,21,13),(26,12,29,13)],22,INK),Cantor=([(11,16,14,18),(19,16,22,18)],2,INK))
def asleep(name):
    s=ENEMIES[name](0); boxes,lid,line=EYES[name]
    for x0,y0,x1,y1 in boxes: s.g[y0:y1,x0:x1+1]=lid; s.g[y1,x0:x1+1]=line
    return s
BOSSES=dict(BoneKing=boneking,Broodmother=broodmother,CinderGolem=golem,MireQueen=mirequeen,PaleLich=palelich,
    HeadlessRider=headlessrider,NightShrieker=nightshrieker,EmberDrake=emberdrake,HungryBloom=hungrybloom,FallenSeraph=fallenseraph)
COMPANIONS=dict(Wolf=wolf,Skeleton=servant)
