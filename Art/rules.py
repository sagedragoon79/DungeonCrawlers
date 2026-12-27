"""Omens as fortune cards, gods as idols of light and oaths as wax seals. Also the two places in town that hand them out."""
from canvas import M,OUT,S
from math import cos,pi,sin
M['card']=(25,24,23,22); OUT['card']=25

def omen(draw):
    """A card of the fortune teller with a golden edge."""
    s=S(); s.rows(1,[(6,25)]+[(5,26)]*28+[(6,25)],'gold',flat=2); s.rows(3,[(7,24)]*26,'card',edge=False); s.px(11,(6,2),(25,2),(6,29),(25,29)); s.px(1,(26,28),(5,3))
    draw(s); return s.done()
def star(s,cx,cy,r,mat,n=4,inner=.36,**k):
    s.poly([(cx+cos(i*pi/n-pi/2)*(r if i%2==0 else r*inner),cy+sin(i*pi/n-pi/2)*(r if i%2==0 else r*inner)) for i in range(2*n)],mat,**k)
def moon(s): s.ell(15.5,14,7,7,'red'); s.px(7,(13,12),(14,12),(18,16),(17,11),(13,17)); s.rows(23,[(15,16),(14,17),(14,17),(15,16)],'crimson')
def stars(s):
    s.line([(22,5),(14,17)],(8,9,10,11),3,edge=False); s.line([(23,13),(18,22)],(8,9,10,11),1,edge=False); s.line([(11,4),(8,11)],(8,9,10,11),1,edge=False)
    star(s,13,19,6.5,'gold'); star(s,18,24,3,'gold'); star(s,9,12,2.5,'gold')
def skull(s,x,y): s.rows(y,[(x+1,x+5)]+[(x,x+6)]*3+[(x+1,x+5),(x+2,x+4)],'bone'); s.px(25,(x+1,y+2),(x+2,y+2),(x+4,y+2),(x+5,y+2),(x+3,y+4))
def swarm(s):
    for x,y in((8,5),(17,5),(12,12),(8,20),(17,20)): skull(s,x,y)
def giants(s):
    s.rows(20,[(9,22)]*8,'red'); s.ell(15.5,14.5,6.5,6.5,'orc'); s.poly([(9,12),(8,4),(12,8)],'bone'); s.poly([(22,12),(23,4),(19,8)],'bone')
    s.px(8,(12,13),(13,13),(18,13),(19,13)); s.rows(18,[(12,19)],(25,)*4,edge=False); s.px(19,(12,17),(19,17),(12,18),(19,18))
def eclipse(s):
    for i in range(12): a=i*pi/6; s.line([(15.5+cos(a)*7,15.5+sin(a)*7),(15.5+cos(a)*(10 if i%2 else 8.5),15.5+sin(a)*(12 if i%3==0 else 9.5))],(1,10,11,11),1,edge=False)
    s.ell(15.5,15.5,7.5,7.5,'gold'); s.ell(15.5,15.5,6,6,(25,25,25,24))
def comet(s):
    s.poly([(24,4),(24,8),(17,23),(9,17)],'lava'); s.poly([(24,4),(17,18),(13,15)],(10,10,11,11),edge=False); s.ell(12.5,20.5,5,5,'lava'); s.ell(12,20,2.6,2.6,(11,11,19,19),edge=False)
def night(s):
    s.ell(15.5,14,7.5,7.5,'white'); s.ell(19,12,6.2,6.2,(24,)*4,edge=False); star(s,20,11,2.5,'gold'); s.rows(23,[(7,24)]*3,'night'); s.px(10,(10,24),(14,24),(19,24))
def graves(s):
    s.rows(8,[(13,18),(12,19)]+[(11,20)]*14,'stone'); s.rows(11,[(15,16)]+[(13,18)]+[(15,16)]*4,(24,)*4,edge=False); s.rows(23,[(9,22),(8,23),(7,24)],'leather')
    s.rows(18,[[(8,9)],[(8,10)],[(8,10)],[(9,10)],[(9,10)]],'slime'); s.px(12,(7,17),(9,16),(10,17))

def god(draw,mat):
    s=S(); s.ell(15.5,15.5,15,15,'gold'); s.ell(15.5,15.5,12.6,12.6,mat); draw(s); return s.done()
def war(s):
    for a,b in((1,1),(-1,-1)):
        x=lambda v:15.5+(v-15.5)*a
        s.line([(x(8),24),(x(21),9)],'wood',2); s.poly([(x(17),7),(x(24),4),(x(27),11),(x(22),14)],'silver')
def trickster(s):
    s.rows(9,[(6,25)]*3+[(6,25)]*4+[(7,24),(7,24),(8,23),(9,22),(10,21),(12,19),(14,17)],'white'); s.rows(9,[(16,25)]*7+[(16,24)]*2+[(16,23),(16,22),(16,21),(16,19),(16,17)],'purple',edge=False)
    s.rows(12,[[(9,12),(19,22)],[(10,12),(19,21)]],(25,)*4,edge=False); s.line([(11,18),(15,20),(20,17)],(25,)*4,1,edge=False); s.px(10,(6,8),(15,8),(16,8),(25,8),(6,7),(25,7)); s.px(11,(6,6),(25,6),(15,7),(16,7))
def grave(s):
    s.rows(7,[(12,19),(10,21),(9,22)]+[(8,23)]*6+[(9,22),(10,21)]+[(11,20)]*4,'bone'); s.rows(12,[[(10,13),(18,21)]]*3+[[(11,12),(19,20)]],(25,)*4,edge=False); s.px(12,(12,13),(19,13)); s.px(13,(11,13),(20,13)); s.px(25,(15,17),(16,17),(13,21),(13,22),(13,20),(18,21),(18,22),(18,20),(15,21),(16,21),(15,22),(16,22))

def oath(draw):
    """A seal of red wax on two ribbons."""
    s=S(); s.poly([(8,18),(14,20),(11,31),(8,28),(4,30)],'bone'); s.poly([(23,18),(17,20),(20,31),(23,28),(27,30)],'bone')
    s.poly([(15.5+cos(i*pi/12)*(13.5 if i%2 else 12),13.5+sin(i*pi/12)*(13.5 if i%2 else 12)) for i in range(24)],'crimson'); s.ell(15.5,13.5,9.5,9.5,'red'); draw(s); return s.done()
def silence(s): s.rows(9,[[(9,13),(18,22)],(8,23),(8,23),(9,22),(10,21),(12,19)],'bone'); s.line([(9,12),(22,12)],(25,)*4,1,edge=False); [s.line([(x,8),(x,16)],(25,)*4,1,edge=False) for x in(11,15,19)]
def poverty(s): s.ell(15.5,13.5,6,6,'gold'); s.line([(9,20),(22,7)],(25,)*4,3,edge=False); s.line([(9,20),(22,7)],(19,)*4,1,edge=False)
def road(s): s.line([(12,20),(19,18),(12,14),(19,10),(16,6)],'slime',3); s.ell(15.5,6.5,2.4,2,'slime'); s.px(25,(15,6)); s.px(8,(12,5),(11,5))
def fasting(s): s.rows(14,[(8,23)]*2+[(9,22),(10,21),(12,19)],'wood'); s.rows(20,[(12,19)],'wood'); s.line([(12,6),(13,8),(12,10)],(19,)*4,1,edge=False); s.line([(18,6),(19,8),(18,10)],(19,)*4,1,edge=False)
def valor(s): s.poly([(14,16),(14,6),(15.5,3),(17,6),(17,16)],'silver'); s.rows(16,[(11,20)]*2,'gold'); s.rows(18,[(15,16)]*4,'leather')
def sacrifice(s): s.rows(9,[[(10,13),(18,21)],(9,22),(9,22),(9,22),(10,21),(11,20),(12,19),(13,18),(14,17),(15,16)],'pink'); s.line([(16,8),(14,12),(17,14),(15,19)],(25,)*4,1,edge=False)

def fortune():
    s=S(); s.poly([(6,30),(9,22),(22,22),(25,30)],'wood'); s.rows(20,[(8,23)]*3,'gold'); s.ell(15.5,12,10.5,10.5,'violet'); s.ell(14.5,13,6.5,6,(27,28,29,30),edge=False); star(s,14,13,4.5,'gold',edge=False); s.px(19,(10,5),(11,5),(9,6),(9,7),(10,6)); s.px(11,(20,8),(19,17),(9,14)); return s.done()
def fallingstar():
    """Comes from the upper right. Its middle is the point that lands."""
    s=S(32,48); s.poly([(30,1),(31,5),(20,36),(9,30)],'lava'); s.poly([(30,1),(17,33),(13,30)],(10,10,11,11),edge=False); star(s,12,35,11,'gold',5,.5); s.ell(11.5,34.5,3,3,(11,11,19,19),edge=False); return s.done()
def temple():
    s=S(); s.poly([(1,10),(15,1),(16,1),(30,10)],'white'); s.rows(10,[(2,29)]*2,'gold')
    s.rows(12,[(5,26)]*14,'night')
    for x in(4,11,18,25): s.rows(12,[(x-1,x+3)]+[(x,x+2)]*12+[(x-1,x+3)],'white')
    s.rows(26,[(3,28)]*2+[(1,30)]*3,'silver'); star(s,15.5,6.5,3,'gold'); return s.done()

# Named by the ids in RunRule.
RULES={'blood-moon':omen(moon),'falling-stars':omen(stars),'swarm':omen(swarm),'giants':omen(giants),'eclipse':omen(eclipse),'comet':omen(comet),'long-night':omen(night),'open-graves':omen(graves),
    'war':god(war,'crimson'),'trickster':god(trickster,'blue'),'grave':god(grave,'green'),
    'silence':oath(silence),'poverty':oath(poverty),'long-road':oath(road),'fasting':oath(fasting),'valor':oath(valor),'sacrifice':oath(sacrifice)}
PLACES=dict(TownFortune=fortune,TownTemple=temple)
# Drawn around the middle of the star, not of the picture.
STAR=fallingstar; STAR_PIVOT=(12,13)
