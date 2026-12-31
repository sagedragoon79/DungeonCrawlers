"""Opens the chest that the Cleric carries in Sean's menu picture: its lid was closed, with the gold lying on top of it.

mend(picture) gives the picture with the inside of a raised lid, and the coins and gems heaped in the chest. All of it is
made of pieces of the picture itself. Points are in pixels three times as fine, counted from AT."""
import cv2
import numpy as np
AT=(1490,840); BOX=(60,220,310,350); S=3 # corner of the points; left, top, right, bottom of the chest from there

def spline(p,n=20):
    p=np.array(p,float);q=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]);o=[]
    for i in range(1,len(q)-2):
        for t in np.linspace(0,1,n,endpoint=False):
            a,b,c,d=q[i-1:i+3];o.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return np.array(o+[p[-1]])
def fix(I,M=0):
    """Paints on I, three times as large as the picture, where the points start M pixels in."""
    src=I.copy();h,w=I.shape[:2]
    def mask(pts,soft=1.5):
        m=np.zeros((h,w),np.uint8);cv2.fillPoly(m,[np.round(np.array(pts)*16+M*16).astype(int)],255,cv2.LINE_AA,4);return (cv2.GaussianBlur(m,(0,0),soft)/255.)[...,None]
    def put(m,c):I[:]=np.clip(I*(1-m)+np.asarray(c,float)*m,0,255).astype(np.uint8)
    def line(p,c,t):cv2.polylines(I,[np.round(np.array(p)*16+M*16).astype(int)],False,c,t,cv2.LINE_AA,4)
    L=[(300,742),(268,795),(247,865),(234,935),(226,1000)];R=[(866,960),(858,900),(838,820),(812,748),(782,689)]
    top=spline([(300,742),(430,712),(600,698),(782,689)])
    room=mask(np.vstack([top,spline(R[::-1]),spline(L[::-1])]))
    yy,xx=np.mgrid[:h,:w];d=np.clip((yy-M-715)/190,0,1)[...,None]
    inside=np.array([34,58,98])*(1-d)+np.array([14,18,34])*d            # BGR, darker towards the bottom
    keep=I.copy();put(room,inside)
    for k in(62,104,146):line(spline([(300-k*.35,742+k),(430,712+k),(600,698+k),(770+k*.3,690+k)]),(20,28,48),5)
    # metal edge of the raised lid
    rim=np.vstack([top,(top+[0,34])[::-1]]);put(mask(rim),(128,118,112))
    line(top+[0,9],(176,166,158),6);line(top+[0,27],(92,82,78),8);line(top+[0,36],(22,16,26),8);line(top,(22,16,26),9)
    for x,y in((365,743),(535,719),(700,711)):
        c=(x+M,y+M);cv2.circle(I,c,8,(60,50,50),-1,cv2.LINE_AA);cv2.circle(I,(c[0]-2,c[1]-2),4,(190,182,175),-1,cv2.LINE_AA)
    edges=I.copy();I[:]=np.where(room>0.02,I,keep)
    # heap
    heap=spline([(228,975),(300,880),(400,822),(540,792),(680,806),(780,850),(858,905)])
    put(mask(np.vstack([heap,[(866,960),(226,1010)]]))*room,(16,72,128))
    def coin(s,x,y,f=1,rot=0):
        cx,cy,rx,ry=s;A=cv2.getRotationMatrix2D((cx+M,cy+M),rot,f);A[:,2]+=[x-cx,y-cy]
        m=np.zeros((h,w),np.uint8);cv2.ellipse(m,(cx+M,cy+M),(rx,ry),-6,0,360,255,-1,cv2.LINE_AA)
        m=cv2.GaussianBlur(m,(0,0),1);t=cv2.warpAffine(src,A,(w,h),flags=cv2.INTER_CUBIC);m=cv2.warpAffine(m,A,(w,h))
        o=cv2.GaussianBlur(cv2.dilate(m,np.ones((9,9))),(0,0),1.2)
        put(o[...,None]/255.*(room>.5),(18,38,70));put(m[...,None]/255.*(room>.5),t)
    A_,C_,G_,F_=(353,854,47,36),(396,945,48,33),(711,905,48,34),(756,842,45,28)
    H=[(A_,400,850,.9,8),(G_,480,822,.9,0),(F_,570,816,.95,4),(A_,660,828,.88,-6),(G_,745,852,.9,6),
          (C_,335,885,.95,0),(F_,430,878,1,0),(A_,520,868,.95,0),(G_,610,862,1,-4),(F_,700,880,1,4),(C_,790,890,.85,8),
          (G_,285,930,1,4),(A_,375,925,1,0),(C_,470,915,1,4),(G_,565,908,1,0),(A_,655,905,1,6),(F_,745,908,1.05,0),(G_,825,912,.85,0),
          (C_,262,972,1,0),(G_,345,965,1,0),(A_,440,955,1,-4),(C_,535,948,1,0),(F_,625,938,1,0),(C_,710,932,1,0),(G_,800,925,.9,0)]
    for s,x,y,f,r in H:coin(s,x,y,f,r)
    def gem(p,dx,dy):
        m=mask(p,1.2);A=np.float32([[1,0,dx],[0,1,dy]]);t=cv2.warpAffine(src,A,(w,h));mm=cv2.warpAffine(m[...,0].astype(np.float32),A,(w,h))[...,None]
        o=cv2.GaussianBlur(cv2.dilate(mm[...,0],np.ones((9,9))),(0,0),1.2)[...,None];put(o,(22,16,26));put(mm,t)
    gem([(507,731),(586,812),(530,900),(451,818)],-22,8);gem([(682,706),(744,746),(711,814),(650,795),(640,741)],4,52)
    for side in(L,R):line(spline(side),(22,16,26),10)
    # front edge of the chest and everything below it goes back on top
    fr=mask([(150,1003),(228,990),(460,960),(615,943),(892,900),(892,1500),(150,1500)],1);I[:]=(I*(1-fr)+src*fr).astype(np.uint8)

def mend(im):
    l,t,r,b=[v+AT[i%2] for i,v in enumerate(BOX)]; p=30; old=im[t-p:b+p,l-p:r+p]
    big=cv2.resize(old,None,fx=S,fy=S,interpolation=cv2.INTER_CUBIC); new=big.copy()
    pad=cv2.copyMakeBorder(new,(BOX[1]-p)*S,600,(BOX[0]-p)*S,300,cv2.BORDER_REPLICATE); fix(pad)
    y,x=(BOX[1]-p)*S,(BOX[0]-p)*S; new=pad[y:y+new.shape[0],x:x+new.shape[1]]
    small=lambda v:cv2.resize(v,old.shape[1::-1],interpolation=cv2.INTER_AREA)
    changed=(np.abs(new.astype(int)-big).max(2)>0).astype(np.uint8)
    a=small(cv2.dilate(changed,np.ones((3,3),np.uint8)).astype(np.float32))[...,None]
    out=im.copy(); out[t-p:b+p,l-p:r+p]=(old*(1-a)+small(new)*a).round().astype(np.uint8); return out
