"""Everything a hero can wear, as it lies on the floor and in the bag."""
import numpy as np
from canvas import M,S

def sword():
    s=S(); s.poly([(11,17),(24,4),(29,2),(27,7),(14,20)],'silver'); s.line([(14,17),(25,6)],(21,)*4,1,edge=False)
    s.line([(4,27),(10,21)],'leather',3); s.line([(8,15),(16,23)],'gold',3); s.ell(4,27,2.3,2.3,'gold'); s.px(8,(12,19)); return s.done()
def axe():
    s=S(); s.line([(6,29),(21,6)],'wood',3); s.poly([(17,4),(26,2),(30,9),(28,18),(24,14),(17,12)],'steel'); s.line([(27,3),(30,9),(28,17)],(19,)*4,1,edge=False)
    s.poly([(16,5),(11,3),(13,10)],'steel'); s.line([(16,14),(18,10)],'gold',4); s.line([(6,29),(9,25)],'leather',3); return s.done()
def spear():
    s=S(); s.line([(3,29),(21,10)],'wood',2); s.poly([(19,8),(24,4),(30,1),(28,8),(23,13)],'silver'); s.line([(21,11),(28,4)],(21,)*4,1,edge=False)
    s.line([(18,8),(24,14)],'gold',2); s.poly([(17,13),(20,15),(17,21),(15,18),(12,20),(14,15)],'red'); return s.done()
def mace():
    s=S(); s.line([(5,28),(17,15)],'wood',3); s.line([(4,29),(8,25)],'leather',4); s.ell(21,10,6.4,6.4,'steel')
    for x,y in((21,3),(28,10),(26,5),(16,5),(26,15)): s.ell(x,y,1.7,1.7,'silver')
    s.line([(14,14),(18,18)],'gold',3); s.px(19,(18,7),(19,6)); return s.done()
def dagger():
    s=S(); s.poly([(13,16),(21,7),(27,4),(25,11),(17,20)],'silver'); s.line([(16,17),(24,8)],(21,)*4,1,edge=False)
    s.line([(6,26),(12,20)],'violet',4); s.line([(9,15),(17,23)],'gold',3); s.ell(6,26,2.4,2.4,'red'); return s.done()
def bow():
    s=S(); s.line([(8,3),(8,28)],(20,)*4,1); s.line([(8,3),(15,4),(21,9),(23,16),(21,22),(15,27),(8,28)],'wood',3); s.line([(22,12),(23,16),(22,19)],'leather',4)
    s.line([(3,16),(26,16)],'bone',1); s.poly([(26,13),(31,16),(26,19)],'silver'); s.poly([(2,13),(6,16),(2,19)],'red'); return s.done()
def crossbow():
    s=S(); s.line([(4,28),(22,10)],'wood',4); s.line([(9,5),(26,22)],(20,)*4,1); s.line([(9,5),(18,4),(26,6),(28,14),(26,22)],'steel',3)
    s.line([(13,19),(27,5)],'bone',1); s.poly([(25,3),(30,2),(28,7)],'silver'); s.line([(9,26),(14,28)],'gold',2); return s.done()
def staff():
    s=S(); s.line([(6,30),(19,12)],'wood',3); s.line([(18,13),(15,7),(18,3)],'wood',3); s.line([(19,13),(25,13),(28,8)],'wood',3); s.ell(22.5,6.5,4.4,4.4,'blue'); s.px(19,(20,5),(21,4),(20,4))
    s.line([(12,21),(15,18)],'gold',4); return s.done()
def wand():
    s=S(); s.line([(6,27),(19,13)],'violet',3); s.line([(5,28),(9,23)],'gold',4); s.poly([(23,2),(25,7),(30,9),(25,11),(23,16),(21,11),(16,9),(21,7)],'gold'); s.px(19,(23,8),(22,8),(23,7))
    s.px(18,(28,3),(15,4),(29,15)); return s.done()
def sickle():
    s=S(); s.line([(7,29),(13,20)],'wood',4); s.poly([(12,20),(8,12),(11,5),(19,2),(27,5),(30,12),(24,8),(18,8),(15,12),(17,18)],'silver'); s.line([(10,12),(13,6),(19,4),(26,6)],(19,)*4,1,edge=False)
    s.line([(10,19),(17,21)],'gold',3); s.px(12,(9,25),(10,24)); return s.done()
def lute():
    s=S(); s.line([(18,14),(27,4)],'wood',3); s.line([(25,2),(30,7)],'leather',3); s.ell(12,20,8.4,8.4,'orange'); s.ell(17,15,4,4,'orange',edge=False); s.ell(14,18,2.7,2.7,'night')
    s.line([(8,24),(26,5)],'bone',1,edge=False); s.line([(6,22),(11,27)],'leather',2); return s.done()

def plate():
    s=S(); s.poly([(8,6),(12,4),(15.5,8),(19,4),(23,6),(23,20),(21,28),(10,28),(8,20)],'silver'); s.ell(6,9,4.4,4.4,'steel'); s.ell(25,9,4.4,4.4,'steel')
    s.line([(15.5,9),(15.5,21)],(21,)*4,1,edge=False); s.line([(9,16),(15,18),(22,16)],(21,)*4,1,edge=False); s.rows(22,[(9,22)]*2,'gold'); s.ell(15.5,23,2,2,'blue'); return s.done()
def leather():
    s=S(); s.poly([(9,5),(13,4),(15.5,9),(18,4),(22,5),(28,11),(25,16),(22,14),(23,28),(8,28),(9,14),(6,16),(3,11)],'brown'); s.line([(15.5,10),(15.5,27)],(6,)*4,1,edge=False)
    for y in(12,15,18): s.px(2,(14,y),(17,y)); s.px(3,(15,y),(16,y))
    s.rows(21,[(9,22)]*3,'leather'); s.rows(21,[(14,17)]*3,'gold'); s.line([(10,6),(20,19)],'leather',2); return s.done()
def robe():
    s=S(); s.poly([(10,4),(21,4),(25,9),(30,20),(25,22),(23,17),(26,29),(5,29),(8,17),(6,22),(1,20),(6,9)],'violet'); s.poly([(14,5),(17,5),(19,29),(12,29)],'purple',edge=False)
    s.rows(27,[(6,25),(5,26),(5,26)],'gold',edge=False); s.line([(11,4),(15.5,11),(20,4)],'gold',2); s.rows(16,[(9,22)]*2,'gold'); return s.done()

def ring():
    s=S(); y,x=np.mgrid[:32,:32]; d=((x-15.5)/9.5)**2+((y-19)/9.5)**2; s.paint((d<=1)&(d>=.42),'gold'); s.poly([(11,3),(20,3),(23,7),(15.5,14),(8,7)],'red'); s.px(19,(12,5),(13,5),(12,6)); s.line([(11,8),(15.5,13),(20,8)],(6,)*4,1,edge=False); return s.done()
def unoloop():
    s=S(); y,x=np.mgrid[:32,:32]; d=((x-15.5)/11)**2+((y-16)/11)**2; s.paint((d<=1)&(d>=.46),'gold'); s.line([(8,12),(11,8),(15,6)],(19,)*4,1,edge=False)
    for p in((8,20),(11,23),(15,24),(19,23),(22,21)): s.px(8,p)
    return s.done()
def amulet():
    s=S(); s.line([(7,2),(5,9),(9,15),(15,18)],'gold',2); s.line([(24,2),(26,9),(22,15),(16,18)],'gold',2); s.ell(15.5,22,6.6,6.6,'gold'); s.ell(15.5,22,4.2,4.2,'green'); s.px(19,(13,20),(14,19),(13,19)); return s.done()
def talisman():
    s=S(); s.line([(10,2),(15.5,10),(21,2)],'leather',2); s.poly([(9,9),(22,9),(25,15),(22,24),(15.5,29),(9,24),(6,15)],'bone'); s.ell(15.5,17,4.6,4.6,(5,)*4,edge=False); s.ell(15.5,17,3,3,'teal',edge=False)
    s.line([(9,25),(6,30)],'red',2); s.line([(22,25),(25,30)],'red',2); return s.done()

def greatsword():
    s=S(); s.poly([(9,16),(22,3),(29,1),(28,8),(15,22)],'silver'); s.line([(13,18),(27,3)],(21,)*4,1,edge=False); s.line([(2,29),(10,21)],'red',3)
    s.line([(5,14),(17,26)],'gold',4); s.ell(3,28,2.6,2.6,'gold'); s.ell(11,20,1.8,1.8,'blue',edge=False); return s.done()
def greataxe():
    s=S(); s.line([(5,30),(20,5)],'wood',3); s.poly([(18,6),(26,1),(31,8),(29,17),(23,12),(17,11)],'steel'); s.poly([(14,4),(6,1),(2,9),(5,17),(9,11),(14,12)],'steel')
    s.line([(28,3),(30,8),(29,16)],(19,)*4,1,edge=False); s.line([(5,3),(3,9),(5,16)],(19,)*4,1,edge=False); s.line([(14,12),(17,6)],'gold',4); s.line([(5,30),(8,25)],'leather',3); return s.done()
def warhammer():
    s=S(); s.line([(4,29),(20,11)],'wood',3); s.line([(3,30),(8,25)],'leather',4); s.poly([(17,1),(30,14),(24,20),(11,7)],'steel')
    for x,y in((14,4),(27,17)): s.line([(x+3,y-4),(x-4,y+3)],'silver',4)
    s.line([(17,3),(28,14)],(21,)*4,1,edge=False); s.line([(24,7),(17,14)],'gold',3); return s.done()
def handcrossbow():
    s=S(); s.poly([(5,17),(24,13),(25,17),(12,20),(10,28),(5,28)],'wood'); s.line([(17,5),(23,8),(25,14),(23,21),(17,25)],'steel',3); s.line([(17,5),(12,15),(17,25)],(20,)*4,1)
    s.line([(10,16),(28,14)],'bone',1); s.poly([(27,11),(31,14),(27,17)],'silver'); s.ell(8,25,1.6,1.6,'gold'); return s.done()
def shield():
    s=S(); s.poly([(5,5),(15.5,2),(26,5),(26,16),(22,24),(15.5,30),(9,24),(5,16)],'silver'); s.poly([(8,8),(15.5,5),(23,8),(23,16),(20,22),(15.5,26),(11,22),(8,16)],'blue')
    s.rows(12,[(9,22)]*3,'gold',edge=False); s.rows(6,[(14,16)]*19,'gold',edge=False); s.ell(15,13,2.6,2.6,'red'); return s.done()
def tome():
    s=S(); s.poly([(5,7),(21,3),(27,8),(27,25),(11,30),(5,25)],'violet'); s.poly([(11,12),(26,8),(26,24),(11,29)],'purple'); s.line([(6,8),(11,12),(26,8)],'bone',1,edge=False); s.line([(7,7),(12,10),(24,7)],'bone',1,edge=False)
    s.ell(18.5,18,4,4,'gold'); s.ell(18.5,18,2,2,'teal',edge=False); s.line([(13,13),(13,16)],'gold',2); s.line([(24,22),(24,24)],'gold',2); return s.done()

def greathelm():
    s=S(); s.poly([(7,11),(10,5),(15.5,3),(21,5),(24,11),(24,26),(19,29),(12,29),(7,26)],'silver'); s.rows(13,[(9,22)]*2,(25,)*4,edge=False); s.rows(5,[(15,16)]*23,'gold',edge=False)
    for y in(19,22,25): s.px(24,(11,y),(13,y),(18,y),(20,y))
    s.poly([(15,4),(11,1),(20,0),(25,3),(20,4)],'red'); return s.done()
def hood():
    s=S(); s.poly([(15,2),(22,5),(26,13),(27,24),(22,29),(9,29),(4,24),(5,13),(9,5)],'green'); s.poly([(15.5,8),(21,13),(22,21),(18,26),(13,26),(9,21),(10,13)],'night'); s.line([(9,29),(15,25),(22,29)],'leather',2); s.ell(15.5,27,1.8,1.8,'gold'); return s.done()
def circlet():
    s=S(); s.line([(3,14),(9,21),(15.5,23),(22,21),(28,14)],'gold',4); s.poly([(5,13),(4,6),(10,13)],'gold'); s.poly([(26,13),(27,6),(21,13)],'gold'); s.poly([(11,15),(15.5,5),(20,15),(15.5,21)],'gold'); s.ell(15.5,14.5,3,3.6,'purple'); s.px(19,(14,13))
    return s.done()
def greaves():
    s=S(); s.rows(3,[(8,23)]*3,'leather')
    for x in(7,17): s.poly([(x,6),(x+7,6),(x+7,17),(x+6,29),(x+1,29),(x,17)],'silver'); s.ell(x+3.5,16,3.6,3.2,'steel'); s.line([(x+3,20),(x+3,28)],(21,)*4,1,edge=False)
    s.ell(15.5,4,2,2,'gold'); return s.done()
def breeches():
    s=S(); s.poly([(7,4),(24,4),(26,28),(18,29),(15.5,13),(13,29),(5,28)],'brown'); s.rows(4,[(7,24)]*3,'leather'); s.ell(15.5,5,2,2,'gold'); s.rows(24,[[(5,12),(18,25)]]*2,'leather',edge=False); s.px(2,(9,11),(9,13),(21,11),(21,13)); return s.done()
def skirts():
    s=S(); s.poly([(10,4),(21,4),(27,28),(20,30),(11,30),(4,28)],'violet'); s.poly([(14,7),(17,7),(20,30),(11,30)],'purple',edge=False); s.line([(4,27),(11,29),(20,29),(27,27)],'gold',2,edge=False); s.rows(4,[(10,21)]*3,'gold'); return s.done()

def glove(s,mat,cuff,dx=0):
    s.poly([(8+dx,14),(10+dx,5),(13+dx,5),(13+dx,3),(17+dx,3),(17+dx,5),(20+dx,5),(21+dx,14),(26+dx,11),(28+dx,14),(22+dx,22),(9+dx,22)],mat); s.rows(22,[(8+dx,23+dx)]*2+[(7+dx,24+dx)]*4,cuff)
    s.line([(13+dx,6),(13+dx,12)],(M[mat][0],)*4,1,edge=False); s.line([(17+dx,6),(17+dx,12)],(M[mat][0],)*4,1,edge=False)
def gloves(): s=S(); glove(s,'brown','leather',-2); s.ell(13,24.5,1.8,1.8,'gold'); return s.done()
def handwraps():
    s=S(); glove(s,'human','bone',-2)
    for y in(13,16,19): s.line([(7,y+1),(19,y-1)],'bone',2,edge=False)
    s.line([(20,25),(26,30)],'bone',2); return s.done()
def gauntlets():
    s=S(); glove(s,'silver','steel',-2)
    for x in(9,13,17): s.poly([(x-1,13),(x+2,13),(x,9)],'steel')
    s.rows(21,[(6,21)]*2,'gold'); return s.done()

def boot(s,mat,sole,trim=None):
    s.poly([(9,3),(19,3),(19,16),(27,20),(29,25),(9,25)],mat); s.rows(25,[(8,29)]*3,sole)
    if trim: s.rows(3,[(8,20)]*4,trim)
def sandals():
    s=S(); s.poly([(6,22),(14,20),(28,23),(28,26),(6,26)],'leather'); s.line([(10,21),(12,8),(18,8),(19,21)],'gold',2); s.line([(11,14),(19,14)],'gold',2); s.line([(18,21),(24,18),(27,22)],'gold',2)
    s.poly([(11,15),(2,13),(0,6),(6,8),(4,2),(12,8)],'white'); return s.done()
def boots(): s=S(); boot(s,'brown','leather','green'); s.line([(14,9),(18,12)],'bone',1,edge=False); s.line([(14,12),(18,15)],'bone',1,edge=False); return s.done()
def cleats():
    s=S(); boot(s,'leather','steel','fur')
    for x in(9,14,19,24): s.poly([(x,28),(x+3,28),(x+1,31)],'silver')
    return s.done()
def waders(): s=S(); s.poly([(8,1),(20,1),(20,17),(27,20),(29,25),(8,25)],'teal'); s.rows(25,[(7,29)]*3,'night'); s.rows(1,[(7,21)]*3,'gold'); s.line([(11,6),(11,20)],(18,)*4,1,edge=False); return s.done()
def sabatons():
    s=S(); boot(s,'silver','iron','gold')
    for x in(15,19,23): s.line([(x,19),(x+1,24)],(23,)*4,1,edge=False)
    s.line([(9,20),(3,17)],'steel',2); s.ell(3,17,2,2,'gold'); return s.done()
def belt():
    s=S(); s.poly([(1,12),(8,10),(24,10),(30,12),(30,20),(24,22),(8,22),(1,20)],'leather'); s.line([(3,13),(28,13)],(4,)*4,1,edge=False); s.poly([(10,7),(21,7),(21,25),(10,25)],'gold'); s.poly([(13,11),(18,11),(18,21),(13,21)],'night'); s.line([(12,16),(20,16)],'gold',2)
    s.poly([(24,20),(29,20),(30,28),(23,28)],'brown'); return s.done()

def cloak(mat,lining,clasp,trim=None):
    s=S(); s.poly([(10,3),(21,3),(25,8),(29,27),(23,29),(19,27),(15.5,30),(11,27),(8,29),(2,27),(6,8)],mat); s.poly([(13,8),(18,8),(20,26),(15.5,29),(11,26)],lining,edge=False)
    if trim: s.poly([(8,3),(23,3),(26,8),(20,10),(15.5,8),(11,10),(5,8)],trim)
    s.ell(15.5,7,2.3,2.3,clasp); return s
def warcloak(): s=cloak('red','crimson','gold','steel'); return s.done()
def firecloak(): s=cloak('orange','lava','red'); s.poly([(6,28),(9,21),(12,28)],'gold',edge=False); s.poly([(20,28),(23,20),(26,28)],'gold',edge=False); return s.done()
def frostcloak(): s=cloak('blue','night','silver','white'); return s.done()
def poisoncloak(): s=cloak('slime','green','bone'); s.px(12,(8,16),(23,18),(9,22)); return s.done()
def holycloak(): s=cloak('violet','night','silver'); s.poly([(15.5,12),(19,17),(15.5,22),(12,17)],'night',edge=False); s.ell(15.5,17,1.2,1.2,'red',edge=False); return s.done()
def shadowcloak(): s=cloak('bone','brown','gold'); s.ell(15.5,17,2.6,2.6,'gold',edge=False); return s.done()

def torc(): s=S(); y,x=np.mgrid[:32,:32]; d=((x-15.5)/12)**2+((y-14)/11)**2; s.paint((d<=1)&(d>=.55)&~((y>20)&(abs(x-15.5)<5)),'gold'); s.ell(10,24.5,3.4,3.4,'red'); s.ell(21,24.5,3.4,3.4,'red'); return s.done()
def locket():
    s=S(); s.line([(6,2),(6,9),(15,16)],'silver',2); s.line([(25,2),(25,9),(16,16)],'silver',2); s.poly([(15.5,29),(7,20),(8,15),(12,14),(15.5,17),(19,14),(23,15),(24,20)],'gold'); s.poly([(15.5,25),(11,20),(12,17),(15.5,20),(19,17),(20,20)],'red',edge=False); return s.done()
def pendant():
    s=S(); s.line([(6,2),(8,10),(15,15)],'leather',2); s.line([(25,2),(23,10),(16,15)],'leather',2); s.poly([(15.5,12),(21,17),(20,25),(15.5,30),(11,25),(10,17)],'teal'); s.line([(15,14),(13,18),(14,25)],(19,)*4,1,edge=False); s.line([(11,15),(20,15)],'gold',3); return s.done()

def die():
    s=S(); s.poly([(15.5,2),(28,9),(28,23),(15.5,30),(3,23),(3,9)],'bone'); s.poly([(15.5,2),(28,9),(15.5,16),(3,9)],'white',edge=False); s.line([(3,9),(15.5,16),(28,9)],(31,)*4,1,edge=False); s.line([(15,16),(15,29)],(31,)*4,1,edge=False)
    for x,y in((15,9),(7,16),(11,24),(19,20),(23,18),(19,26),(23,24)): s.ell(x,y,1.7,1.7,'red',edge=False)
    return s.done()
def ghost():
    s=S(); s.poly([(16,3),(23,6),(26,13),(26,28),(22,25),(19,29),(15.5,25),(12,29),(9,25),(5,28),(5,13),(9,6)],'white'); s.ell(12,13,2,3,'night',edge=False); s.ell(20,13,2,3,'night',edge=False); s.ell(16,19,2,2,'night',edge=False); s.line([(13,3),(16,0),(19,3)],'gold',2); return s.done()
def frog():
    s=S(); s.poly([(8,28),(8,31),(23,31),(23,28)],'wood'); s.ell(16,20,11,8.4,'leaf'); s.ell(9,10,4.4,4.4,'leaf'); s.ell(22,10,4.4,4.4,'leaf'); s.ell(9,10,2.2,2.2,'gold',edge=False); s.ell(22,10,2.2,2.2,'gold',edge=False); s.px(25,(9,10),(22,10),(9,9),(22,9)); s.line([(8,20),(16,23),(23,20)],(15,)*4,1,edge=False); return s.done()
def mimic():
    s=S(); s.poly([(4,11),(8,4),(23,4),(27,11)],'wood'); s.rows(20,[(4,27)]*9,'wood'); s.rows(11,[(4,27)]*9,'night')
    for x in(6,11,16,21): s.poly([(x,11),(x+4,11),(x+2,15)],'bone',edge=False); s.poly([(x,20),(x+4,20),(x+2,16)],'bone',edge=False)
    s.poly([(14,18),(20,18),(23,26),(18,28),(16,22)],'red'); s.rows(4,[(14,16)]*6,'gold',edge=False); s.px(11,(10,8),(21,8)); s.line([(4,11),(27,11)],'gold',1,edge=False); return s.done()
def coin():
    s=S(); s.ell(15.5,16,13,13,'gold'); s.ell(15.5,16,10,10,'orange',edge=False); s.ell(11,13,2.2,2.4,'night',edge=False); s.ell(20,13,2.2,2.4,'night',edge=False); s.poly([(8,18),(23,18),(20,24),(11,24)],'night',edge=False); s.line([(9,18),(22,18)],'bone',2,edge=False); s.px(11,(11,12),(20,12)); return s.done()
def string():
    s=S(); s.ell(12,18,9.4,9.4,'red')
    for a in range(-6,8,4): s.line([(4,16+a),(12,10+a),(20,14+a)],(7,)*4,1,edge=False)
    s.line([(19,22),(24,26),(29,23),(28,17),(23,13),(24,6),(29,3)],'red',2); s.poly([(26,1),(31,1),(31,6),(26,6)],'gold'); return s.done()
def shell():
    s=S(); s.poly([(3,22),(5,11),(13,4),(22,4),(28,11),(29,20),(22,28),(10,28)],'pink'); s.ell(15,14,7,6.4,'white',edge=False); s.ell(16,14,3.6,3.2,'pink',edge=False); s.poly([(8,25),(16,20),(27,20),(21,27),(11,27)],'night',edge=False)
    for x in(9,13,17): s.line([(x,22),(x-1,26)],(29,)*4,1,edge=False)
    return s.done()
def doll():
    s=S(); s.ell(15.5,9,6.6,6.6,'bone'); s.poly([(11,15),(20,15),(28,18),(27,22),(20,21),(22,30),(17,30),(15.5,25),(14,30),(9,30),(11,21),(4,22),(3,18)],'bone'); s.line([(11,7),(14,10)],(25,)*4,1,edge=False); s.line([(14,7),(11,10)],(25,)*4,1,edge=False); s.ell(19,8.5,1.7,1.7,'red',edge=False)
    s.line([(12,13),(19,13)],(25,)*4,1,edge=False); s.poly([(14,18),(17,18),(17,20),(15,22),(13,20)],'red',edge=False); s.line([(17,19),(27,10)],'silver',1); s.ell(27,9,2,2,'violet'); return s.done()
def tornmap():
    s=S(); s.poly([(3,6),(11,4),(19,7),(28,4),(27,12),(29,18),(26,27),(18,29),(11,26),(4,28),(5,20),(2,14)],'bone'); s.line([(11,4),(11,26)],(3,)*4,1,edge=False); s.line([(19,7),(19,28)],(3,)*4,1,edge=False)
    for x,y in((7,21),(9,18),(12,17),(15,15),(18,14)): s.px(6,(x,y),(x+1,y))
    s.line([(21,10),(25,14)],(8,)*4,2,edge=False); s.line([(25,10),(21,14)],(8,)*4,2,edge=False); return s.done()
def popper():
    s=S(); s.poly([(4,30),(2,27),(12,11),(21,20)],'purple'); s.line([(5,22),(10,27)],'gold',2,edge=False); s.line([(9,16),(16,23)],'gold',2,edge=False); s.ell(17,15,6,3.4,'night')
    for c,x,y in(('red',14,5),('gold',21,3),('blue',27,8),('leaf',20,9),('gold',28,15),('red',26,21),('blue',9,7)): s.ell(x,y,1.9,1.9,c)
    s.line([(18,13),(21,8),(25,3)],'pink',1); s.line([(20,15),(25,13),(30,11)],'teal',1); return s.done()

def hopping(f):
    """An enemy under the spell of a frog totem, in four frames of a hop."""
    s=S(24,24); y=(0,-1,-4,-2)[f]; long=(0,1,3,1)[f]
    s.poly([(4,19+y),(2,22+y+long//2),(8,22+y+long//2),(9,18+y)],'leaf'); s.poly([(19,19+y),(21,22+y+long//2),(15,22+y+long//2),(14,18+y)],'leaf')
    s.ell(11.5,15+y,8,6,'leaf'); s.ell(6.5,8+y,3,3,'leaf'); s.ell(16.5,8+y,3,3,'leaf'); s.ell(6.5,8+y,1.5,1.5,'gold',edge=False); s.ell(16.5,8+y,1.5,1.5,'gold',edge=False); s.px(25,(7,8+y),(17,8+y))
    s.line([(6,15+y),(11,17+y),(17,15+y)],(15,)*4,1,edge=False); return s.done()

# Named as in ItemBase. A charm is named after what it does.
ITEMS=dict(sword=sword,axe=axe,mace=mace,dagger=dagger,handcrossbow=handcrossbow,wand=wand,sickle=sickle,greatsword=greatsword,greataxe=greataxe,spear=spear,warhammer=warhammer,
 bow=bow,crossbow=crossbow,staff=staff,lute=lute,shield=shield,talisman=talisman,tome=tome,greathelm=greathelm,plate=plate,greaves=greaves,hood=hood,leather=leather,breeches=breeches,
 circlet=circlet,robe=robe,skirts=skirts,gloves=gloves,handwraps=handwraps,gauntlets=gauntlets,sandals=sandals,boots=boots,cleats=cleats,waders=waders,sabatons=sabatons,belt=belt,
 warcloak=warcloak,firecloak=firecloak,frostcloak=frostcloak,poisoncloak=poisoncloak,shadowcloak=shadowcloak,holycloak=holycloak,torc=torc,amulet=amulet,locket=locket,pendant=pendant,ring=ring,
 **{'uno-loop':unoloop,'loaded-die':die,'pocket-ghost':ghost,'frog-totem':frog,'tame-mimic':mimic,'greedy-coin':coin,'red-string':string,'copycat-shell':shell,'cursed-doll':doll,'torn-map':tornmap,'party-popper':popper})
