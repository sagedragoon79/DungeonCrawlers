"""Weapons, armour and charms, as they lie on the floor and in the bag."""
import numpy as np
from canvas import S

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
def amulet():
    s=S(); s.line([(7,2),(5,9),(9,15),(15,18)],'gold',2); s.line([(24,2),(26,9),(22,15),(16,18)],'gold',2); s.ell(15.5,22,6.6,6.6,'gold'); s.ell(15.5,22,4.2,4.2,'green'); s.px(19,(13,20),(14,19),(13,19)); return s.done()
def talisman():
    s=S(); s.line([(10,2),(15.5,10),(21,2)],'leather',2); s.poly([(9,9),(22,9),(25,15),(22,24),(15.5,29),(9,24),(6,15)],'bone'); s.ell(15.5,17,4.6,4.6,(5,)*4,edge=False); s.ell(15.5,17,3,3,'teal',edge=False)
    s.line([(9,25),(6,30)],'red',2); s.line([(22,25),(25,30)],'red',2); return s.done()

# Named as in ItemBase.
ITEMS=dict(sword=sword,axe=axe,spear=spear,mace=mace,dagger=dagger,bow=bow,crossbow=crossbow,staff=staff,wand=wand,sickle=sickle,lute=lute,
 plate=plate,leather=leather,robe=robe,ring=ring,amulet=amulet,talisman=talisman)
