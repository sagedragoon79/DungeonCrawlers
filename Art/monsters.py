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

# In the order of EnemyType, BossType and CompanionType.
ENEMIES=dict(Skeleton=skeleton,Bat=bat,Archer=archer,Slime=slime,Slimelet=slimelet,Brute=brute,Spiderling=spiderling,Webspinner=webspinner,Imp=imp,
    Ember=ember,Boar=boar,Sporecap=sporecap,WitchDoctor=shaman,Shieldbearer=shieldbearer,Wraith=wraith,Necromancer=necromancer,Gravewarden=gravewarden,Egg=egg,SoulLantern=soullantern)
# Eyes in pose 0 of everyone who can lie around a key: left, top, right and bottom, the colour of the lid and that of the line below it.
EYES=dict(Skeleton=([(11,10,13,12),(18,10,20,12)],2,INK),Bat=([(12,14,13,15),(17,14,18,15)],27,INK),Archer=([(12,9,14,11),(17,9,19,11)],2,INK),
    Slime=([(11,23,12,25),(19,23,20,25)],12,INK),Brute=([(17,10,20,13),(27,10,30,13)],13,INK),Spiderling=([(9,14,9,14),(11,13,12,13),(14,14,14,14)],INK,INK),
    Webspinner=([(15,26,16,27),(23,26,24,27),(18,28,19,29),(21,28,22,29)],27,INK),Imp=([(12,11,13,12),(18,11,19,12)],8,INK),
    Ember=([(11,18,13,20),(18,18,20,20)],10,INK),Boar=([(9,15,10,16),(21,15,22,16)],4,INK),Sporecap=([(11,18,12,20),(18,18,19,20)],2,INK),
    WitchDoctor=([(11,11,12,12),(18,11,19,12)],12,INK),Shieldbearer=([(11,9,13,11),(18,9,20,11)],24,INK),Wraith=([(12,12,13,13),(18,12,19,13)],24,21),
    Necromancer=([(12,9,14,11),(17,9,19,11)],2,INK))
def asleep(name):
    s=ENEMIES[name](0); boxes,lid,line=EYES[name]
    for x0,y0,x1,y1 in boxes: s.g[y0:y1,x0:x1+1]=lid; s.g[y1,x0:x1+1]=line
    return s
BOSSES=dict(BoneKing=boneking,Broodmother=broodmother,CinderGolem=golem,MireQueen=mirequeen,PaleLich=palelich)
COMPANIONS=dict(Wolf=wolf,Skeleton=servant)
