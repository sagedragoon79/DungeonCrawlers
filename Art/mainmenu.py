"""Splits Sean's main menu pictures into the scene and the parts that the game places itself: its name and the buttons.

    pip install numpy opencv-contrib-python-headless
    cd Art && python3 mainmenu.py

Opens the closed chest first (chest.py). Reads mainmenu.jpeg and mainmenu-buttons.jpeg (the same picture with buttons).
Writes mainmenu.png, and mainmenu-parts with a text file like that of the other sheets. The stone behind the letters is
filled in with stones from around them.
Takes about 20 seconds, so build.py leaves it out; run it only for a new picture."""
import os
import cv2
import chest
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'../Assets/DungeonCrawlers/Resources/Art')
SMALL=2048             # the wall is filled in at this width
WALL=(26,552,164,846)  # top, bottom, left, right: only stones and letters, no torches
LETTERS=(56,486,200,722)
GAP=2
# left, top, right, bottom of each painted button without its golden rim, and where its words are
BUTTONS=dict(Play=((307,782,979,930),(608,820,750,900)),Sound=((307,966,979,1114),(585,1004,775,1070)),Quit=((307,1147,979,1295),(530,1185,830,1265)))
RIM=(301,775,985,936); PAD=24 # the rim shines this far

def ellipse(n): return cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(n,n))
def soft(x,s): return cv2.GaussianBlur(x.astype(np.float32),(0,0),s)

def letters(im):
    """The gold of the letters, without specks of torchlight."""
    b,_,r=[im[...,i].astype(int) for i in range(3)]; y0,y1,x0,x1=LETTERS
    gold=np.zeros(im.shape[:2],np.uint8); gold[y0:y1,x0:x1]=((r-b>60)&(r>105))[y0:y1,x0:x1]
    gold=cv2.morphologyEx(gold,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8))
    n,label,stats,_=cv2.connectedComponentsWithStats(gold)
    for i in range(1,n):
        if stats[i,cv2.CC_STAT_AREA]<120: gold[label==i]=0
    return gold

def light(x,known,s):
    k=known.astype(np.float32); near=soft(k,s)
    fine=soft(x*k[...,None],s)/np.maximum(near,1e-4)[...,None]
    wide=soft(x*k[...,None],s*3)/np.maximum(soft(k,s*3),1e-4)[...,None]
    c=np.clip(near*3,0,1)[...,None]; return fine*c+wide*(1-c)

def fill(im,hole,area):
    """Fills the hole with what is around it in an evenly lit picture, then puts the light back."""
    y0,y1,x0,x1=area; lab=cv2.cvtColor(im[y0:y1,x0:x1],cv2.COLOR_BGR2Lab).astype(np.float32); known=1-hole[y0:y1,x0:x1]
    lit=light(lab,known,45); gain=90/np.maximum(lit[...,:1],8)
    even=np.dstack([lab[...,:1]*gain,lab[...,1:]-lit[...,1:]+128]).clip(0,255).astype(np.uint8); filled=np.zeros_like(even)
    cv2.xphoto.inpaint(even,known*255,filled,cv2.xphoto.INPAINT_SHIFTMAP)
    f=filled.astype(np.float32); f=np.dstack([f[...,:1]/gain,(f[...,1:]-128)*.4+lit[...,1:]]).clip(0,255).astype(np.uint8)
    f=cv2.cvtColor(f,cv2.COLOR_Lab2BGR); edge=np.maximum(soft(cv2.dilate(hole,np.ones((7,7),np.uint8)),2),hole)[y0:y1,x0:x1,None]
    out=im.astype(np.float32); out[y0:y1,x0:x1]=out[y0:y1,x0:x1]*(1-edge)+f*edge; return out.round().astype(np.uint8)

def split(im):
    """The scene without the name, and the name with nothing behind it."""
    h,w=im.shape[:2]; small=cv2.resize(im,(SMALL,round(SMALL*h/w)),interpolation=cv2.INTER_AREA)
    gold=letters(small); hole=cv2.dilate(gold,ellipse(35)); up=lambda x:cv2.resize(x,(w,h),interpolation=cv2.INTER_CUBIC)
    behind=up(fill(small,hole,WALL)); edge=np.clip(up(soft(cv2.dilate(hole,ellipse(9)),2)),0,1)[...,None]
    scene=(im*(1-edge)+behind*edge).round().astype(np.uint8)
    # The letters keep their dark edge, which fades into nothing.
    alpha=np.clip(up(np.maximum(soft(cv2.dilate(gold,ellipse(17)),2.5),soft(cv2.dilate(gold,ellipse(9)),1))),0,1); alpha[alpha<.01]=0
    ys,xs=np.nonzero(alpha); y,x=ys.min(),xs.min(); print('name at',x,y)
    return scene,np.dstack([im,(alpha*255).round().astype(np.uint8)])[y:ys.max()+1,x:xs.max()+1]

def cut(box,corner,shape,grow=0):
    """A rectangle without its corners, with smooth edges."""
    l,t,r,b=box; l-=grow;t-=grow;r+=grow;b+=grow; k=8; m=np.zeros((shape[0]*k,shape[1]*k),np.uint8); c=corner
    p=[(l+c,t),(r-c,t),(r,t+c),(r,b-c),(r-c,b),(l+c,b),(l,b-c),(l,t+c)]; cv2.fillPoly(m,[np.array(p)*k],255)
    return cv2.resize(m,shape[::-1],interpolation=cv2.INTER_AREA).astype(np.float32)[...,None]/255

def over(low,color,alpha):
    """Puts a color with an alpha on a picture that has one."""
    a=alpha+low[...,3:]*(1-alpha); rgb=(color*alpha+low[...,:3]*low[...,3:]*(1-alpha))/np.maximum(a,1e-4); return np.dstack([rgb,a])

def button(im,name):
    """The usual look, with the shining rim of the painted Play button, and pressed in."""
    box,words=BUTTONS[name]; l,t,r,b=box; w,h=r-l,b-t; size=(h+2*PAD,w+2*PAD); hole=np.zeros(im.shape[:2],np.uint8)
    hole[words[1]:words[3],words[0]:words[2]]=1; area=(t+22,b-22,l+110,r-24)
    take=lambda src,box:src[box[1]-PAD:box[1]-PAD+size[0],box[0]-PAD:box[0]-PAD+size[1]].astype(np.float32)
    stone=take(fill(im,hole,area),box); here=(PAD,PAD,PAD+w,PAD+h); inside=cut(here,13,size)
    plain=over(np.zeros(size+(4,),np.float32),np.zeros(3,np.float32),soft(cut((PAD,PAD+4,PAD+w,PAD+h+4),13,size),4)[...,None]*.5)
    usual=over(plain,stone,inside)
    p=BUTTONS['Play'][0]; ring=cut([RIM[i]-p[i%2]+PAD for i in range(4)],16,size)
    glow=np.clip(soft(cut(here,16,size,5),9)[...,None]*.8+soft(cut(here,16,size,5),4)[...,None]*.35,0,1)
    fade=np.ones(size,np.float32); e=np.minimum.outer(np.minimum(np.arange(size[0]),np.arange(size[0])[::-1]),np.full(size[1],99)); f=np.minimum(np.arange(size[1]),np.arange(size[1])[::-1]); fade=np.clip(np.minimum(e,f)/10,0,1)[...,None]
    lit=over(np.zeros(size+(4,),np.float32),np.array([40,160,255],np.float32),glow*fade); lit=over(lit,take(im,p),ring)
    bright=over(lit,np.clip(stone*1.1+6,0,255),inside); pressed=over(lit,stone*.72,inside)
    return [np.dstack([x[...,:3],x[...,3:]*255]).clip(0,255).round().astype(np.uint8) for x in (usual,bright,pressed)]

def main():
    scene,name=split(chest.mend(cv2.imread(f'{HERE}/mainmenu.jpeg'))); cv2.imwrite(f'{OUT}/mainmenu.png',scene)
    painted=cv2.imread(f'{HERE}/mainmenu-buttons.jpeg'); rows={k:button(painted,k) for k in BUTTONS}
    g=np.clip(1-np.hypot(*np.mgrid[-63.5:64,-63.5:64])/63,0,1)**2; glow=np.dstack([np.full((128,128,3),255,np.uint8),(g*255).round().astype(np.uint8)])
    width=max(len(f)*(f[0].shape[1]+GAP) for f in rows.values())+GAP; places=[]; x=y=GAP
    for n,f in rows.items(): places.append((n,GAP,y,f)); y+=f[0].shape[0]+GAP
    places+=[('Name',GAP,y,[name]),('Glow',GAP+name.shape[1]+GAP,y,[glow])]; y+=name.shape[0]+GAP
    sheet=np.zeros(((y+3)//4*4,(width+3)//4*4,4),np.uint8)
    with open(f'{OUT}/mainmenu-parts.txt','w') as t:
        for n,x,y,f in places:
            h,w=f[0].shape[:2]; t.write(f'{n} {x} {y} {w} {h} {w/2:g} {h/2:g} {len(f)}\n')
            for i,p in enumerate(f): sheet[y:y+h,x+i*(w+GAP):x+i*(w+GAP)+w]=p
    cv2.imwrite(f'{OUT}/mainmenu-parts.png',sheet); print(sheet.shape)
if __name__=='__main__': main()
