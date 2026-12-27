"""Heroes in the style of Sean's PixelLab Ranger. The hooded heads and the Ranger's pixels are Sean's;
bodies, weapons and the other headgear are painted to match. Letters are colours, or materials that a class or race fills in."""
import numpy as np
from PIL import Image
from PIL import ImageSequence
from canvas import PAL,DIRS,CLASSES,RACES
LUT={tuple(int(z) for z in PAL[i]):i for i in range(32)}
fr=[f.convert('RGBA') for f in ImageSequence.Iterator(Image.open('ranger.gif'))] # Sean's drawings, in the order of DIRS
BASE=dict(q=29,k=25,D=15,d=14,g=13,G=12,Y=11,y=10,o=1,B=6,b=5,n=4,r=0,t=3,s=30,S=31,c=2,w=19,W=20,m=21,M=22,N=23,K=24,u=16,U=17,C=18,x=7,X=8,p=27,P=28,e=6,H=6,h=5,i=4)
HEAD={'S':(7,2,"""......DDDDD.....
....DDgggggD....
...DdgggggggD...
..DddgggggggdD..
..DdggggggggdDD.
..DggDDDDgggdD..
.DggDHHHHHdgddD.
.DgDHHhhHhHdgdD.
DdDHHiHhiHhDgdD.
DdDhHHSHSHHHHgdD
DdDhWettttеWHgdD
DdDSwessssewhddD
.DdDtsssssstDdD.
..dDStttttSDdDD.
..DdDDDDDDDdDD..""".replace('е','e')),'SE':(8,2,"""...DDDDDD......
.DDdgggggDD....
DddddggggggD...
DdddddggggggD..
.DDddgggggggD..
.DdddggDDDDdD..
DddgggDHHHHDdD.
DddggDHhHhhHdD.
DdggDHhHiHHhDdD
DggdHHHSSHhHDdD
DggDtWesseWSDdD
DddDSwessewSDd.
DddDHtcssstHDD.
DDddDhtttttDD..
DDDddDDDDDDD..."""),'E':(7,3,""".....DDDDD......
..DDggggggDD....
.DggggggggggD...
DggggggggggggD..
DggdddggggggggD.
.DDdgggggggdDDD.
..ddggggggdHhHH.
.DdggggggdHHhhH.
.DdgggggdHiiHHH.
.DddggggDHeSsH..
.DdddggDSWessk..
.DdddddDtwesssk.
..DddddDSssssB..
...DddddDtskB..."""),'NE':(8,3,""".....DDDDD......
...DDgggggDD....
..DgggggggggD...
.DgggggggggggD..
DgggggggggggggD.
DggggddgggggggD.
.DDDdgggggggggD.
.DdddggggggggdD.
DdddggggggggdD..
DddddgggggggdH..
DddddggggggdtH..
.DddddddgggdtH..
..DdddddddDSH...
...DDDDDDDDD...."""),'N':(8,3,""".....DDDDD......
...DDgggggDD....
..DggggggggdD...
..DgggggggggD...
.DggdgggggdggD..
.DggddgggddggD..
.DgggdDDDdgggD..
DdggggdddggggdD.
DdggggggggggddD.
DddggggggggdddD.
DdddddggggddddD.
.DdddddddddddD..
..DddddddddDD...
..DDDDdddDDDD...""")}
BODY={'tunic':{'S':"""..DDddddddddDD..
.DdgdDdggdDdgdD.
.DgdBbBggBbBdgD.
DBbnBBnbbnBBnbBD
BbbBDBbnnbBDBbbB
BnbBDdggggdDBbnB
BssBDdggggdDBssB
BSsBBBBBBBBBBsSB
.BB.BnnyynnB.BB.
...DDddggddDD...
...kbbB..Bbbk...
...kkkk..kkkk...""",'N':"""..DDddddddddDD..
.DdddggggggdddD.
.DdDgggggggdDdD.
DBdDdggggggdDdBD
BbBDdgggggddDBbB
BnBDdggdggddDBnB
BsBDdggdgdddDBsB
BSBDdggdgdddDBSB
.BBDdgddgdddDBB.
...DDddddddDD...
...kbbB..Bbbk...
...kkkk..kkkk...""",'E':"""...DDddddddD....
..DddgdDDdgdD...
..DdggDbbDdgD...
..DdgdBnbBgdD...
..DdgdBbbBBbB...
..DddgDBbnbBD...
..DddgdDBbssB...
...DdBBBBBSsB...
...BnnnnnnBB....
...DDdddddD.....
.....kbbbB......
.....kkkkkk....."""},'robe':{'S':"""..DDddddddddDD..
.DdgdDdggdDdgdD.
.DggdDdggdDdggD.
DdggdBBbbBBdggdD
DdgdDDnbbnDDdgdD
DddDDdgnbgdDDddD
DssDDdgBBgdDDssD
DSsDdggBBggdDsSD
.DDDdggBBggdDDD.
..DdggdBBdggdD..
..DddddBBddddD..
..DDBbBDDBbBDD..""",'N':"""..DDddddddddDD..
.DddggggggggddD.
.DdDgggggggdDdD.
DdgDdggggggdDgdD
DdgDdggdgggdDgdD
DddDdggdgggdDddD
DsDDdggdggddDDsD
DSDdgggdgggddDSD
.DDdggddggggdDD.
..DdggdggggddD..
..DddddddddddD..
..DDBbBDDBbBDD..""",'E':"""...DDddddddD....
..DddgdDDdgdD...
..DdggDggDdgD...
..DdgdDggdDdD...
..DdggDdggDdD...
..DdgggDdgdDD...
..DdgggdDdssD...
.DddgggdDDSsD...
.DdgggdggdDD....
.DdggddggddD....
.DdddddddddD....
..DDDBbbBDD....."""},'armor':{'S':""".1122155551 2211
1234355775534321
1343256776523431
1232156886512321
1221156776511221
1231156776511321
1331BnnyynnB1331
1221B567765B1221
.11.55677655.11.
...1225665221...
...1232..2321...
...1111..1111...""".replace('.1122155551 2211','.11221555512211.'),'N':""".11221111112211.
1234356776534321
1343256776523431
1232156776512321
1221156666511221
1231156776511321
1331BnnnnnnB1331
1221B566765B1221
.11.55667655.11.
...1225665221...
...1232..2321...
...1111..1111...""",'E':"""...11233211.....
..1512334321....
..1561344315....
..1566123315....
..1566112215....
..15661123115...
..1BnnB11331....
...BBBBB1221....
...567765511....
...55666655.....
.....12321......
.....111111....."""},'bare':{'S':"""..BbnbnbbnbnbB..
.BnbnBbnnbBnbnB.
BtssBtssssStBssB
BsctBtsSSstSBtcB
BtstBSttttSSBtsB
BttBBnnyynnBBttB
BssBBbnbbnbBBssB
BStBbnbbnbbbBtSB
.BB.BbBbbBbB.BB.
....BtSBBStB....
...BnbB..BbnB...
...BBBB..BBBB...""",'N':"""..BbnbnbbnbnbB..
.BnbnbbnnbbnbnB.
BtsBBnbnnbnbBstB
BsBttBbbbbBttBsB
BtBSttStttttSBtB
BtBBnnnnnnnbBBtB
BsBBbnbbnbbbBBsB
BSBBbnbbnbbbBBSB
.BB.BbBbbBbB.BB.
....BtSBBStB....
...BnbB..BbnB...
...BBBB..BBBB...""",'E':"""..BbnbnbnbbB....
.BnbnbBbnbnbB...
..BtsBtsstBsB...
..BtsBtscsBsB...
..BttBBtssBtB...
..BbnnBBtssBB...
..BbnbnbBtssB...
..BbbnbbbBStB...
...BbBbbBbBB....
.....BtSSB......
.....BnnbB......
.....BBBBBB....."""}}
SHAFT=lambda top,n,shaft="..BnB..":"\n".join(top+[shaft]*n)
ITEM=dict(
 sword="...N...\n..NwN..\n.NwWmN.\n.NwWmN.\n.NwWmN.\n.NwWmN.\n.NwWmN.\n.NwWmN.\n.NwWmN.\n.NWWmN.\n.NNmNN.\nByyyooB\n.BBbBB.\n..BbB..\n..ByB..\n...B...",
 dagger="..N.\n.NwN\n.NWN\n.NWN\n.NmN\nBooB\n.bb.",
 spear=SHAFT(["...N...","..NwN..","..NwN..",".NwWmN.",".NwWmN.",".NwWmN.","..NmN..","..BoB..",".XxXxX.","..xBx.."],17),
 orbstaff=SHAFT([".BuuuB.","BuCCUuB","BuCUUuB","BuUUuuB",".BuuuB.",".BnBnB."],17),
 sunstaff=SHAFT(["..BoB..",".ByYyB.","ByYwYyB","oYwBwYo","ByYwYoB",".ByyoB.","..BoB.."],15,"..BoB.."),
 axe="..N...N..\n.NWNBNWN.\nNwWWnWWmN\nNWWmnmWmN\nNWmNnNmmN\nNmN.n.NmN\n.N.BnB.N.\n"+"\n".join(["...BnB..."]*9)+"\n...BBB...",
 branch=SHAFT([".BB....","BnB.dd.",".BnBgGd","..BngGd",".dBnBd.","dGgBnB.",".ddBnB."],14,"...BnB."),
 kite=".NNNNNNN.\nNwWWyWWmN\nNWUUyUumN\nNWyyyyomN\nNWUUyUumN\nNmUUyuumN\n.NmUyumN.\n..NmymN..\n...NNN...",
 kiteback=".NNNNNNN.\nNbbbbbbbN\nNbnnnnnbN\nNbnBBBnbN\nNbnnnnnbN\nNbbnnnbbN\n.NbbnbbN.\n..NbbbN..\n...NNN...",
 round="..BBBBB..\n.BoooooB.\nBooNNNorB\nBoNwWmNrB\nBoNWmmNrB\nBorNNNrrB\n.BrrrrrB.\n..BBBBB..",
 roundback="..BBBBB..\n.BbbbbbB.\nBbnnnnnbB\nBbnBBBnbB\nBbnnnnnbB\nBbbnnnbbB\n.BbbbbbB.\n..BBBBB..",
 orb="G...G.\n..G...\n.DDDD.\nDGYGgD\nDGGggD\nDGggdD\n.DDDD.",
 book="KKKKKKK\nKpPPPpK\nKpPGPpK\nKpGYGpK\nKpPGPpK\nKpPPPpK\nKWWWWWK\nKKKKKKK",
 lute="..........BB.\n.........BbbB\n........BnBB.\n.......BnB...\n.BBBB.BnB....\nBnnonBnB.....\nBnonnnB......\nBnnkknnB.....\nBnnkknbB.....\nBbnnnbbB.....\n.BbbbbB......\n..BBBB.......",
 lutefar="..BB\n.BbB\n.BnB\n.BnB\n.BnB",
 totemstaff=SHAFT([".BBBBB.","BuUUUuB","BwkUwkB","BwkUwkB","BuyyyuB",".BuoUB.",".BBBBB.","xXBnBXx","xXBnBXx",".xBnBx."],15,"..BnB.."),
 wizhat="..............DDDD.......\n............DDgggdD......\n..........DDggggdDD......\n.........DggggddD........\n........DgggggddD........\n.......DgggggggddD.......\n.......BoyyyyyyooB.......\n..DDDDDgggggggggddDDDD...\n.DggggggggggggggggddddD..\n..DDDDddddddddddddDDDD...",
 bardhat=".......DDDDDDDD..........\n......DgggggggdD.........\n......DgggggdddD.........\n......BoyyyyyyoB.........\n..DDDDgggggggggddDDDDD...\n.DgggggggggggggggdddddD..\n..DDDDDDDDDDDDDDDDDDDD...",
 feather="...xx\n.xXXx\n.xXxx\nxXXx.\nxXx..\n.xx..",
)
CLOTH=dict(Paladin=(23,21,20,19),Ranger=(15,14,13,12),Wizard=(24,16,17,18),Cleric=(23,20,19,19),Rogue=(25,6,5,4),Druid=(6,5,4,1),Warlock=(25,6,7,8),Barbarian=(6,0,1,9),Fighter=(24,22,21,20),Bard=(24,27,28,29),Shaman=(6,5,4,3))
SKIN=dict(Human=(3,30,31,2),Elf=(30,2,3,19),Dwarf=(31,3,4,30),Halfling=(4,3,31,2),Orc=(13,12,13,11),Gnome=(31,3,4,2),Dragonkin=(16,17,16,18),Fiendkin=(7,8,7,29)) # t s S c
HAIR=dict(Human=(6,5,4),Elf=(1,10,11),Dwarf=(7,0,1),Halfling=(5,4,31),Orc=(25,24,23),Gnome=(21,20,19),Dragonkin=(16,17,18),Fiendkin=(25,24,23))
# leather armour: padded shoulders, laced jerkin, bracers, belt and split skirt over a cloth shirt
BODY['leather']=dict(S="""..BBDDddddDDBB..
.BnnBDdggdDBnnB.
BnomnBDddDBnmonB
BbnnbBnnnnBbnnbB
DBBBBnonnonBBBBD
DgdBbnnyynnbBdgD
BnbBbnnyynnbBbnB
BnbBkkkyykkkBbnB
BssBbnBnnBnbBssB
.BBBbnBnnBnbBBB.
...kbbB..Bbbk...
...kkkk..kkkk...""",N="""..BBDDddddDDBB..
.BnnBddggddBnnB.
BnomnBddddBnmonB
BbnnbBnnnnBbnnbB
DBBBBnnnnnnBBBBD
DgdBbnnbnnnbBdgD
BnbBbnnbnnnbBbnB
BnbBkkkkkkkkBbnB
BssBbnnbbnnbBssB
.BBBbnnbbnnbBBB.
...kbbB..Bbbk...
...kkkk..kkkk...""",E="""...DDddddddD....
...BnnnnnBdD....
..BnoonnbBnB....
..BnonnbbBnnB...
..BbnnbbBnonB...
..BbBBdgDbnnB...
..BbnnBbnbBnB...
..BkkkkBBBBkB...
..BbnnnBnnBB....
..BbnnBnnnB.....
.....kbbbB......
.....kkkkkk.....""")
# plain steel breastplate with a ridge down the middle, belt and short plate skirt
BODY['plate']=dict(S='''.11221111112211.
1234122222214321
1343134423313431
1232134W24312321
1221134W24311221
1231112222111321
1331BnnyynnB1331
1221134323311221
.11.13312331.11.
...1221..1221...
...1232..2321...
...1111..1111...''',N='''.11221111112211.
1234122222214321
1343133333313431
1232134333312321
1221133333211221
1231123332211321
1331BnnnnnnB1331
1221133333211221
.11.13313321.11.
...1221..1221...
...1232..2321...
...1111..1111...''',E=BODY['armor']['E'].translate(str.maketrans('567','233')))
KIND=dict(Paladin='armor',Ranger='tunic',Wizard='robe',Cleric='robe',Rogue='leather',Druid='robe',Warlock='robe',Barbarian='bare',Fighter='armor',Bard='tunic',Shaman='tunic')
FLIP={'W':'E','SW':'SE','NW':'NE'}
def rows(t): return t.split('\n')

def ranger_frames():
    """Sean's eight drawings, with the bow always in the left hand and the quiver over the right shoulder."""
    R={}
    for i,d in enumerate(DIRS):
        a=np.array(fr[i]); g=np.full((32,32),-1,np.int16)
        for y,x in zip(*np.nonzero(a[...,3])): g[y,x]=LUT[tuple(int(z) for z in a[y,x,:3])]
        R[d]=g
    def eyes(g,y,l,r):
        g[y,l]=20;g[y,l+1]=6;g[y+1,l]=19;g[y+1,l+1]=5; g[y,r]=6;g[y,r+1]=20;g[y+1,r]=5;g[y+1,r+1]=19
    R['S']=R['S'][:,::-1].copy()
    eyes(R['SE'],12,13,17)
    # down-left: Sean's head for that view on the body that holds the bow in the left hand
    head=R['SW'].copy(); eyes(head,12,12,16)
    body=np.roll(R['S'],-1,axis=1); new=body.copy(); new[:17,8:24]=np.where(new[:17,8:24]>=0,-1,new[:17,8:24])
    m=np.zeros((32,32),bool); m[2:17,8:23]=1; m[10:17,22]=0
    head[(head>=20)&(head<=23)&(np.arange(32)[None,:]<11)]=-1; new[m]=head[m]; keep=(body>=0)&(new<0); keep[:,8:23]=0; g17=np.isin(body,(13,14,15)); g17[17:]=0; keep&=~g17; new[keep]=body[keep]; R['SW']=new
    # up-right: the back view's quiver and bow, under Sean's up-right hood
    n=R['N'].copy(); h=R['NE']; new=n.copy(); new[:14]=-1; new[3:14,8:23]=h[3:14,8:23]
    for y in range(11,14):
        for x in range(8,22):
            if h[y,x] in(6,2,4,5,25) and x<20: new[y,x]=13
    new[10][new[10]==25]=13; q=np.zeros((32,32),bool); q[11:14,18:24]=1; q&=(n>=0)&np.isin(n,(6,2,24)); new[q]=n[q]; R['NE']=new
    R['E'][15,4]=6; R['NW'][25,18]=1
    return R
RANGER=ranger_frames()

def paste(g,art,x,y,look,flip=False,behind=False):
    R_=rows(art); w=max(map(len,R_))
    for j,r in enumerate(R_):
        r=r.ljust(w,'.'); r=r[::-1] if flip else r
        for i,ch in enumerate(r):
            if ch=='.' : continue
            X,Y=x+i,y+j
            if 0<=X<32 and 0<=Y<32 and not(behind and g[Y,X]>=0): g[Y,X]=look[ch]

EDGES=[] # for the check: how many root rows of each ear really sit on the head
# Left ear, frill or horn of each race: the drawing, its top row, and the rows that grow out of the head.
EAR=dict(
    Elf=("BB....\nBcsBB.\n.BcssB\n..BSss\n...BSs\n....BB",9,(3,4)),
    Halfling=(".BB..\nBcsBB\nBssss\n.BSss\n..BBB",10,(2,3)),
    Orc=("BB...\nBcsBB\n.Bsss\n.BSss\n..BBB",10,(2,3)),
    Gnome=("BB....\nBcsBBB\n.BSsss\n..BSss\n...BBB",10,(2,3)),
    Dragonkin=("yBB..\nBoyBB\n.Boyy\nyyooy\n.Boyy\nByBBB",9,(2,3,4)),
    Fiendkin=(".W....\nBWB...\nBWWB..\nBWWmBB\n.BWWmm\n..BBmm\n....BB",3,(4,5)))

def features(g,C,R,v,look,dy,H,shift=0):
    _p=lambda g,art,x,y,l,flip=False,behind=False: paste(g,art,x+shift,y,l,flip,behind)
    side=v=='E'; back=v in('N','NE'); face={'S':15,'SE':16,'E':19}.get(v)
    put=lambda x,y,c: g.__setitem__((y+dy,x+shift),c) if 0<=x+shift<32 and 0<=y+dy<32 else None
    # --- race features sit on the sides of the head
    P=lambda art,x,y,fl=False,bh=False: _p(g,art,x,y+dy,look,flip=fl,behind=bh)
    if R in EAR and C is not None:
        art,ey,base=EAR[R]; art=rows(art); w=max(map(len,art)); ll=dict(look)
        if R=='Fiendkin': ll.update(W=2,m=3); look.update(W=20,m=21); ey+=2 if C in('Wizard','Bard') else 0
        if side: paste(g,'\n'.join(art),15-w+shift,ey+dy,ll)
        else:
            for sgn in(-1,1):
                # the root covers the head's outline and one more pixel inside it, on every root row
                edge=[]
                for r in base:
                    y=ey+r+dy; x=15+shift
                    while 0<=x+sgn<32 and g[y,x+sgn]>=0: x+=sgn
                    if C=='Ranger':
                        while g[y,x] not in(13,14,15): x-=sgn
                        x=min(x,10+shift) if sgn<0 else max(x,20+shift) # the raised hand and quiver touch the hood
                    edge.append(x)
                x=max(edge) if sgn<0 else min(edge)
                EDGES.append((C,R,v,sgn,sum(g[ey+r+dy,x]>=0 and g[ey+r+dy,x-sgn]>=0 for r in base),len(base)))
                paste(g,'\n'.join(art),x+2-w if sgn<0 else x-1,ey+dy,ll,flip=sgn>0)
    if face:
        if R=='Dwarf':
            b={'S':"HiiHHHiiH\nHiiiiiiiH\nHhiiiiihH\n.HiihiiH.\n..HhihH..\n...HHH...",'SE':"HiiHHHiH\nHiiiiiiH\nHhiiiihH\n.HiihiH.\n..HhhH..\n...HH...",'E':"HiiHH\nHiiiiH\nHhiiiH\n.HiiH.\n.HhH..\n..H..."}[v]
            _p(g,b,{'S':11,'SE':12,'E':16}[v],14+dy,H if C!='Barbarian' else H)
        if R=='Gnome': _p(g,{'S':".iiiii.\niihiihi\n.ihihi.\n..iii..",'SE':"iiiiii\nihiihi\n.ihii.\n..ii..",'E':"iiiii\nihiih\n.iii."}[v],{'S':12,'SE':13,'E':17}[v],15+dy,look)
        if R=='Gnome': 
            for x in {'S':(15,),'SE':(16,),'E':(22,)}[v]: put(x,14,29); put(x,13,29) if v!='E' else 0
        if R=='Orc':
            for x in {'S':(13,17),'SE':(14,17),'E':(20,)}[v]: put(x,14,19); put(x,15,20)
        if R=='Dragonkin' and v!='E': _p(g,{'S':"ttttt\ntSsSt\n.ttt.",'SE':".tttt\n.tSsSt\n..ttt",'E':"tttt\nttsSt\n.ttt."}[v].replace('S','k').replace('t','c').replace('s','c') if 0 else {'S':"scccs\nskskS\n.SSS.",'SE':"scccs\n.skss\n.SSS.",'E':"scccs.\nssssks\n.SSSS."}[v],{'S':13,'SE':14,'E':19}[v],14+dy,look)
        if R=='Dragonkin' and v=='E': # a short deep muzzle: sloped bridge, nostril, mouth line, lower jaw
            m="sssB..\nsccssB\nssssKB\nSKKKKB\nSssSB.\n.BBB.."
            _p(g,m,18,12+dy,{**look,'K':24,'B':25})
        if C=='Barbarian' and R not in('Dwarf','Gnome','Dragonkin'): _p(g,{'S':"HHHHHHH\n.HhihH.",'SE':"HHHHHH\n.HhiH.",'E':"HHHH.\n.HhH."}[v],{'S':12,'SE':13,'E':17}[v],15+dy,H)

def tail(g,R,v,look,dy,shift=0):
    _p=lambda g,art,x,y,l,flip=False,behind=False: paste(g,art,x+shift,y,l,flip,behind)
    side=v=='E'
    if R in('Dragonkin','Fiendkin') and v!='S':
        t="..BB\n.BsB\nBsB.\nBsSB\n.BSs" if R=='Fiendkin' else "yB..\nBsB.\nBssB\n.BSs\n..BB"
        if side: _p(g,t,7,20+dy,look,behind=True)
        elif v=='SE': _p(g,t,4,21+dy,look,behind=True)
        else: _p(g,"BsB....\nBssB...\n.BssBBy\n..BSssB\n...BBB.",13,20+dy,look)
def ranger_hero(R,frame,view,look,short):
    """The Ranger is Sean's own drawing. A race recolours the face and hands and adds its features."""
    g=RANGER[view].copy(); flip=view in FLIP; v=FLIP.get(view,view)
    if flip: g=g[:,::-1].copy()
    if R!='Human':
        m={3:look['t'],30:look['s'],31:look['S'],2:look['c']}
        for y in range(19,27):
            for x in range(32):
                if g[y,x] in m: g[y,x]=m[g[y,x]]
        if v in HEAD and v not in('N','NE'):
            hx,hy,h=HEAD[v]; h=[''.join(c if c in 'HhitsScWwe' else '.' for c in r) for r in rows(h)]
            s=1 if view in('S','SW') else 0
            paste(g,'\n'.join(r.ljust(16,'.') for r in h),hx+(2 if view=='S' else s),hy,look,flip=view=='S')
        if v=='E':
            for y in range(9,17):
                for x in range(14,24):
                    if g[y,x] in(3,4,30,31) and R in('Orc','Dragonkin','Fiendkin'): g[y,x]=look['S']
        features(g,'Ranger',R,v,look,0,look,shift=1 if view in('S','SW') else 0); tail(g,R,v,look,0,1 if view=='SW' else 0)
    if flip: g=g[:,::-1].copy()
    if short: g[2+short:22]=g[2:20].copy(); g[:2+short]=-1 if R!='Fiendkin' else g[:2+short]
    if frame%2:
        n=g.copy(); n[:26]=g[1:27]; n[26]=g[26]; h=slice(0,15) if frame==1 else slice(16,32); n[27,h]=g[28,h]; n[28,h]=-1; g=n
    return g

def hero(cls,race,frame=0,view='S'):
    flip=view in FLIP; v=FLIP.get(view,view); C,R=cls,race
    short=2 if R in('Dwarf','Halfling','Gnome') else 0
    bob=-1 if frame%2 else 0
    cl=CLOTH[C]
    if C=='Wizard' and R=='Dragonkin': cl=(24,22,21,20) # a silver robe, or blue scales vanish into it
    look=dict(BASE); look.update(zip('DdgG',cl)); look.update(zip('tsSc',SKIN[R])); look.update(zip('Hhi',HAIR[R]))
    armor={'Paladin':(23,21,20,19),'Fighter':(24,22,21,20)}.get(C,cl); look.update(zip('1234',armor))
    look.update(zip('5678',{'Paladin':(24,16,17,18),'Fighter':(6,0,9,10)}.get(C,cl)))
    trim={'Druid':(15,14,13,12),'Cleric':(5,1,10,11),'Wizard':(24,27,28,29),'Rogue':(6,5,4,1),'Shaman':(24,16,17,18)}.get(C,(6,5,4,1))
    blook=dict(look); blook.update(zip('Bbno',trim)); 
    if C=='Bard': blook['y']=10
    g=np.full((32,32),-1,np.int16)
    # --- one stance, mirrored only for the body; what each hand holds is added afterwards by hand, not by side of the picture
    side=v=='E'; back=v in('N','NE'); kind=KIND[C]
    bv={'SE':'S','NE':'N'}.get(v,v); body=[r.ljust(16,'.') for r in rows(BODY['plate' if C=='Fighter' else kind][bv])]
    if v=='SE': body=[r[:5]+r[5]+r[5:12]+r[13:] for r in body]
    if v=='NE': body=[r[:2]+r[3:10]+r[10]+r[10:] for r in body]
    feet=body[-2:]; body=body[:-2]
    if short: del body[5]; del body[2]
    top=27-len(body)
    if frame%2:
        L=frame==1
        if side: feet=(['...kbbB.Bbk.....','...kkkk..kk.....'] if L else ['.....BbbBbk.....','....kkk.kkk.....']) if kind!='robe' else [feet[0],'..DBbbB..Bb.....' if L else '....BbbB.BB.....']; feet=[f.ljust(16,'.') for f in feet]; feet=[f if L else f for f in feet]
        else:
            h=slice(0,8) if L else slice(8,16)
            a,b=list(feet[0]),list(feet[1])
            if kind!='robe': a[h]=b[h]; b[h]='.'*8
            else: b[h]=''.join('.' for _ in range(8))
            feet=[''.join(a),''.join(b)]
        if side and kind in('armor','bare'): feet=[f.replace('b','2' if kind=='armor' else 'b').replace('k','1' if kind=='armor' else 'B').replace('B','1' if kind=='armor' else 'B') for f in feet]
    if C=='Ranger': return ranger_hero(R,frame,view,look,short)
    paste(g,'\n'.join(body),8,top+bob,blook)
    if C=='Wizard' and R=='Dragonkin': # gold collar and hem, so head, robe and floor stay apart
        for x in range(32):
            if g[26,x]>=0 and g[26,x] not in SKIN[R]+(25,): g[26,x]=1 if g[26,x] in(24,22) else 10
    if bob: g[26]=g[25]
    paste(g,'\n'.join(feet),8,27,blook)
    # --- head, on its own layer
    tail(g,R,v,look,short+bob); trunk=g; g=np.full((32,32),-1,np.int16)
    hx,hy,ht=HEAD[v]; dy=short+bob; H=dict(look)
    hood=C in('Ranger','Cleric','Rogue','Druid','Warlock')
    if C=='Shaman': H.update(zip('DdgG',(24,22,21,20))) # the pelt of a grey wolf
    if C=='Barbarian': H.update(zip('Hhi',(6,0,1))); H.update(zip('DdgG',(6,0,1,9)))
    if C=='Barbarian' and R=='Dragonkin': H.update(zip('Hhi',HAIR[R])); H.update(zip('DdgG',(24,16,17,18)))
    if C in('Wizard','Bard'): a,b,c=HAIR[R]; H.update(D={16:24,5:6,7:6,21:22,25:25,1:5,0:6,6:25}.get(a,a),d=a,g=b,G=c)
    if C=='Wizard' and R=='Dragonkin': H.update(D=24,d=16,g=17,G=18,H=17,h=17,i=18) # brighter scales against the hat and robe
    if C=='Warlock': H['e']=13; H['W']=12; H['w']=11
    ht=[r.ljust(16,'.') for r in rows(ht)]
    if C=='Druid': H.update(zip('12',(13,14)))
    if C in('Cleric','Paladin','Druid') : # a gold (Druid: leaf green) edge where the hood meets the face
        F=set('HhitsSWwe'); q=[list(r) for r in ht]
        for j,r in enumerate(ht):
            for i,ch in enumerate(r):
                if ch=='D' and any(0<=j+b<len(ht) and 0<=i+a<16 and ht[j+b][i+a] in F for a,b in((1,0),(-1,0),(0,1))) : q[j][i]=('1' if j<9 else '2') if C=='Druid' else 'y' if j<9 else 'o'
        ht=[''.join(r) for r in q]
    if C in('Barbarian','Wizard','Bard'): ht=[r[:3]+r[3:12].replace('DDDDD','dgddg').replace('DDDD','dgdg')+r[12:] if j in(5,4) else r for j,r in enumerate(ht)]
    paste(g,'\n'.join(ht),hx,hy+dy,H)
    if R=='Dragonkin' and C in('Wizard','Bard','Barbarian'):
        for y in range(4,18):
            for x in range(1,31):
                if g[y,x]==17 and (y%2==0 and (x+y)%4==0): g[y,x]=16; g[y-1,x]=18 if g[y-1,x]==17 else g[y-1,x]
    cx={'S':15,'SE':15,'E':14,'NE':15,'N':15}[v]; face={'S':15,'SE':16,'E':19}.get(v)
    put=lambda x,y,c: g.__setitem__((y+dy,x),c) if 0<=x<32 and 0<=y+dy<32 else None
    if C in('Paladin','Fighter'):
        band=cl[1]; 
        for x in range(32):
            for y in(7,):
                if g[y+dy,x]in cl[1:]: g[y+dy,x]=10 if C=='Paladin' else cl[0]
        if C=='Fighter':
            pl={'S':"....xxx.\n..xxXXXx\n.xXXXXxx\n.xXXxx..",'SE':"..xxxx..\n.xXXXXx.\nxXXXXXx.\nxXXxxx..",'E':".xxxxxx...\nxXXXXXXx..\nxXXxxXXXx.\nxXx..xxxx.",'NE':"...xxxx.\n..xXXXXx\n.xXXXXXx\n.xXXXxx.",'N':"..xxx...\n.xXXXxx.\n.xXXXXx.\n.xXXXx.."}[v]
            paste(g,pl,cx-3-(v=='E')*2,dy,H)
        else:
            if side:
                for x in range(9,20): put(x,3 if 10<x<18 else 4,10); 
                for x in range(11,18): put(x,2,1)
            else:
                k=cx+(1 if v=='SE' else -1 if v=='NE' else 0)
                for y in range(2,7): put(k,y,10); put(k+1,y,1)
    if C=='Wizard': g[:7+(-1 if short==0 else dy)]=-1
    if C=='Bard': g[:5+dy]=-1
    if C=='Wizard': paste(g,ITEM['wizhat'],cx-12,(-1 if short==0 else 0)+max(0,dy-0)+(1 if 0 else 0),look,flip=v in('E','SE'))
    if C=='Shaman': # the wolf's ears and brow stand up from the hood
        ear='B....\nBgB..\nBgxB.\nBdxgB\n.ddgg'; k={'S':cx,'SE':cx+1,'E':cx-1,'N':cx,'NE':cx-1}[v]
        if side: paste(g,ear,k-3,max(0,dy),{**H,'B':24,'x':29})
        else:
            e=ear if not back else ear.replace('x','d')
            paste(g,e,k-7,max(0,dy),{**H,'B':24,'x':29}); paste(g,e,k+3,max(0,dy),{**H,'B':24,'x':29},flip=True)
    if C=='Bard':
        paste(g,ITEM['bardhat'],cx-11,1+dy,look)
    features(g,C,R,v,look,dy,H)
    if C=='Barbarian':
        sp={'S':"..D...D..D...\n.DgD.DgDDgD..\nDggDDggggggD.\nDgGggGgggggdD",'SE':"D...D..D.....\nDgDDgDDgD....\nDgggggggggDD.\n.DgGgGggggdD.",'E':"..D..DD..D...\nD.DgDggDDgD..\nDgDgggggggdD.\n.DggGgGggggdD",'N':"...D..D...D..\n..DgDDgD.DgD.\n.DggggggDggD.\nDgGgGggggggdD",'NE':"...D..D..D...\n..DgDDgDDgD.D\n.DgggggggggDgD\nDgGgGgggggggD."}[v]
        if R=='Dragonkin': # a fin along the middle of the head, no mane
            sp={'S':"..B..\n.ByB.\n.BYB.\n.ByB.\n.BoB.",'SE':"..B..\n.BYB.\n.ByyB\n.BoyB\n..BoB",'E':"...B...B...B.\n..BYB.BYB.BYB\n.ByyoByyoByyB\nByooBooBBooB.\nByB..........\nBYyB.........\n.BoB.........",'N':"..B..\n.BYB.\n.ByB.\n.BoB.\n.BYB.\n.ByB.\n.BoB.\n.ByB.\n..B..",'NE':"..B..\n.BYB.\n.ByB.\nBYoB.\nByB..\nBoB..\nByB..\n.B..."}[v]
            paste(g,sp,{'S':13,'SE':12,'E':6,'N':13,'NE':12}[v],1+dy,look); sp='.'
        crest=H
        paste(g,sp,{'S':9,'SE':8,'E':7,'N':9,'NE':9}[v],2+dy if R!='Dragonkin' else 1+dy,crest if R=='Dragonkin' else H)
        for x,y in () if R=='Dragonkin' else {'S':((7,14),(8,16),(22,15),(21,17)),'SE':((7,13),(7,15),(8,17),(22,16)),'E':((7,13),(7,15),(8,17)),'N':((10,17),(13,18),(17,18),(20,17)),'NE':((8,15),(10,17),(14,18),(18,17))}[v]: put(x,y,H['d']); put(x,y+1,H['D']); put(x-1,y,H['D']) if x<14 else put(x+1,y,H['D'])
    # --- the head goes over the middle of the shoulders
    n=g.copy()
    if back: n[:,16:]=g[:,15:-1]
    else: n[:,1:]=g[:,:-1]; n[:,0]=-1
    g=np.where(n>=0,n,trunk)
    # --- hands. mirror=True means the picture is turned over, so the hero's own left is on the other side
    if flip: g=g[:,::-1].copy()
    a=DIRS.index(view); near={'S':0,'N':0,'SE':-1,'E':-1,'NE':-1,'SW':1,'W':1,'NW':1}[view]  # +1 is the hero's left hand
    toLeft={0:1,1:1,2:0,3:-1,4:-1,5:-1,6:0,7:1}[a]   # which way the hero's left lies on screen
    hand=23+short*0+bob
    def held(sd,art,grip,off=0,behind=None,fl=None,alt=None):
        """sd: +1 left hand, -1 right hand. grip: which row and column of the item the hand holds."""
        if toLeft: x=15.5+sd*toLeft*(9.5-off); 
        else: x=15.5+(1 if view=='E' else -1)*((7.5 if sd==near else 10)-off*.5)
        if view in('E','W'): bh=sd!=near
        elif a in(3,4,5): bh=sd!=near
        else: bh=False
        o=1 if x>15.5 else -1; gy,gx=grip; w=max(map(len,rows(art))); fl=(o<0) if fl is None else fl
        x0=int(round(x))-(w-1-gx if fl else gx); x0=max(0 if w<9 else -1,min(32-w+(w>=9),x0))
        paste(g,art,x0,hand-gy,blook2,flip=fl,behind=bh)
        if not bh and grip[0]<90 and C not in('Warlock',) and art not in(ITEM['kite'],ITEM['round'],ITEM['kiteback'],ITEM['roundback']):
            hx_=int(round(x)); ar={'armor':(armor[0],armor[2]),'bare':(6,SKIN[R][1])}.get(kind,(cl[0],cl[2]))
            if view in('E','W'):
                for q in range(18,hx_ if o>0 else 31-hx_): qq=q if o>0 else 31-q; g[hand-1,qq]=ar[1]; g[hand,qq]=ar[1]; g[hand+1,qq]=ar[0]; g[hand-2,qq]=ar[0]
            G=armor[1:3] if C in('Paladin','Fighter') else SKIN[R][1:3]
            for i,c in((0,G[1]),(1,G[0])): 
                for j in(0,1): g[hand-j,min(31,max(0,hx_-1+i))]=c if j else G[0]
    blook2=dict(BASE); blook2.update(o=1); I=ITEM
    inside=a in(3,4,5)
    if C=='Paladin': held(-1,I['sword'],(12,3)); held(1,I['kiteback'] if inside else I['kite'],(4,4),off=1)
    if C=='Fighter': held(-1,I['spear'],(21,3))
    if C=='Rogue': held(-1,I['dagger'],(6,1),off=1); held(1,I['dagger'],(6,1),off=1)
    if C=='Wizard': held(-1,I['orbstaff'].translate(str.maketrans('uUC','pPq')),(17,3)) # a purple orb, so it stands out from the blue hat
    if C=='Cleric': held(-1,I['sunstaff'],(16,3))
    if C=='Barbarian': held(-1,I['axe'],(12,4),off=.5)
    if C=='Druid': held(-1,I['branch'],(16,3))
    if C=='Shaman': held(-1,I['totemstaff'],(16,3))
    if C=='Warlock': held(1,I['orb'],(8-(frame%2),3)); held(-1,I['book'],(6,3))
    if C=='Bard':
        if a in(0,1,7): paste(g,I['lute'],{0:8,1:8,7:9}[a],14+short+bob,blook2); 
        elif view in('E','W'): paste(g,I['lute'],14 if view=='E' else 5,14+short+bob,blook2,flip=view=='W',behind=False)
        else: paste(g,I['lutefar'],{3:6,4:6,5:6}[a],15+short+bob,blook2,behind=True)
        x={0:20,1:19,2:9,3:6,4:7,5:9,6:17,7:19}[a]; paste(g,I['feather'],x,0+dy,blook2,flip=x<14)
    return g

