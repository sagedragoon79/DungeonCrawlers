"""Rune stones and trinkets, as they look at the blacksmith and beside a hero's health."""
from canvas import M,OUT,S
M['slab']=(24,23,22,21); OUT['slab']=24

def rune(mat,glyph):
    """A standing stone with a glowing sign. 'glyph' lists lines through a 32x32 picture."""
    s=S(); s.poly([(7,29),(5,13),(9,5),(16,2),(23,5),(26,13),(24,29)],'slab')
    s.px(20,(9,8),(10,7),(8,11),(8,12)); s.px(25,(22,24),(21,25),(9,25),(10,26),(23,10))
    for pts in glyph: s.line(pts,(25,)*4,4,edge=False)
    for pts in glyph: s.line(pts,mat,2,edge=False)
    return s.done()
def bone(): return rune((21,20,2,19),[[(16,8),(16,24)],[(11,11),(20,11)],[(11,16),(20,16)],[(12,21),(19,21)]])
def webs(): return rune((21,20,19,19),[[(11,9),(21,23)],[(21,9),(11,23)],[(10,16),(22,16)]])
def embers(): return rune((8,9,10,11),[[(16,7),(11,16),(12,22),(19,22),(21,16),(17,14),(16,7)]])
def leeches(): return rune((7,8,29,30),[[(16,8),(11,17),(12,22),(19,22),(21,17),(16,8)],[(16,17),(16,19)]])
def echoes(): return rune((16,17,18,19),[[(11,9),(16,16),(11,23)],[(17,9),(22,16),(17,23)]])
def reaping(): return rune((14,13,12,11),[[(20,24),(12,9)],[(12,9),(18,8),(22,14)]])

def banner():
    s=S(); s.line([(7,3),(7,30)],'wood',2); s.rows(5,[(9,28)]*11+[(9,26),(9,24),(9,26),(9,28)],'blue')
    s.rows(5,[(9,28)]*2,'gold',edge=False); s.poly([(13,9),(20,9),(20,13),(16.5,17),(13,13)],'silver'); s.ell(7,3,2.2,2.2,'gold'); return s.done()
def gauntlet():
    s=S(); s.rows(20,[(9,22)]*3+[(8,23)]*3+[(7,24)]*4,'steel'); s.rows(20,[(9,22)]*2,'gold',edge=False)
    s.rows(9,[(8,23)]*10+[(10,22)],'steel')
    for x in(8,12,16,20): s.rows(4,[(x+1,x+2)]+[(x,x+3)]*7,'silver')
    s.rows(12,[(22,26)]*2+[(22,27)]*4+[(22,25)],'silver'); s.px(8,(15,25),(16,25),(15,26),(16,26)); return s.done()
def spurs():
    s=S(); s.line([(6,4),(5,12),(9,18),(17,19)],'gold',3); s.line([(20,4),(21,10),(17,19)],'gold',3); s.line([(16,19),(20,22)],'gold',3)
    s.poly([(22,14),(24,20),(30,20),(26,24),(28,30),(22,27),(17,30),(18,24),(14,21),(20,20)],'silver'); s.ell(22.5,23,1.6,1.6,'red'); s.rows(3,[[(4,8),(18,22)]]*2,'leather'); return s.done()
def satchel():
    s=S(); s.line([(6,14),(10,4),(21,4),(25,14)],'leather',2); s.rows(12,[(4,27)]*15+[(5,26),(6,25)],'brown'); s.rows(12,[(4,27)]*6+[(5,26),(7,24)],'leather')
    s.poly([(20,15),(20,20),(16,25),(12,24),(12,20),(15,17)],'leaf'); s.line([(10,26),(18,17)],(15,)*4,1,edge=False); return s.done()
def lantern():
    s=S(); s.line([(11,6),(12,2),(19,2),(20,6)],'gold',2); s.rows(6,[(12,19),(10,21),(9,22)],'gold'); s.rows(9,[(10,21)]*15,'blue'); s.ell(15.5,17,3.5,5.5,(17,18,19,19),edge=False)
    s.rows(9,[[(9,10),(21,22)]]*15,'gold'); s.rows(24,[(9,22),(8,23),(7,24)],'gold'); return s.done()
def cloak():
    s=S(); s.poly([(11,4),(20,4),(25,12),(28,29),(20,27),(15.5,30),(10,27),(3,29),(6,12)],'violet'); s.poly([(15,9),(17,9),(19,27),(15.5,29),(12,27)],'night',edge=False)
    s.ell(15.5,8,5.5,5.5,'violet'); s.ell(15.5,9,3,3.6,(25,)*4,edge=False); s.rows(14,[(14,17)]*3,'gold'); s.px(8,(15,15),(16,15)); return s.done()
def anklet():
    s=S(); s.line([(5,14),(8,19),(15.5,21),(23,19),(26,14)],'gold',4); s.line([(6,12),(10,9),(15.5,8),(21,9),(25,12)],'gold',3)
    s.poly([(16,13),(21,19),(22,24),(19,29),(13,29),(10,24),(11,20),(13,22),(14,17)],(8,9,10,11)); s.poly([(16,21),(18,24),(18,27),(16,28.5),(14,27),(14,24)],(11,)*4,edge=False); return s.done()

# Named as in RuneKind and TrinketKind.
RUNES=dict(Bone=bone,Webs=webs,Embers=embers,Leeches=leeches,Echoes=echoes,Reaping=reaping)
TRINKETS=dict(VanguardBanner=banner,DuelistGauntlet=gauntlet,FlankerSpurs=spurs,FieldSatchel=satchel,SageLantern=lantern,RearguardCloak=cloak,FirewalkerAnklet=anklet)
