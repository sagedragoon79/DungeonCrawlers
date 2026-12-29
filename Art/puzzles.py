"""What puzzles are made of: plates, singing stones, mirrors with their lamp and crystal, and the face that asks riddles.
Frames go from waiting to awake. They have a sheet of their own, because the big one is full."""
from canvas import *
import scenery # adds marble and other stones

def ring(s,cx,cy,rx,ry,c,t=1.6):
    y,x=np.mgrid[:s.h,:s.w]; d=((x-cx)/rx)**2+((y-cy)/ry)**2; e=((x-cx)/(rx-t))**2+((y-cy)/(ry-t))**2
    s.g[(d<=1)&(e>1)]=c
def plate(down=False):
    """A round plate that sinks a little under a hero."""
    s=S(44,42); s.ell(21.5,22.5,20,18,'stone'); s.ell(21.5,22,17.5,15.5,(INK,)*4,edge=False)
    y=22 if down else 19
    if not down: s.ell(21.5,22,16,14,(24,)*4,edge=False)
    s.ell(21.5,y,16,13.5,'gold' if down else 'steel')
    ring(s,21.5,y,12,10,19 if down else 24)
    c=19 if down else 24
    # Two footprints.
    for x in(17,25): s.g[y-5:y+1,x-1:x+3]=c; s.g[y+2:y+5,x:x+2]=c
    return s.done()
def slab(awake=False):
    """Where the party listens."""
    s=S(60,52); s.ell(29.5,27,28,23,'stone'); s.ell(29.5,25,25,20,'marble' if awake else 'steel')
    c=18 if awake else 24; ring(s,29.5,25,21,16.5,c); ring(s,29.5,25,17.5,13.5,c,1.2)
    note(s,29,25,16 if awake else 25); return s.done()
def note(s,x,y,c):
    s.g[y-9:y+6,x+3:x+5]=c; s.g[y-9:y-5,x+5:x+8]=c; s.g[y-6:y-2,x+7:x+9]=c; s.ell(x+1,y+6,4.2,3.2,(c,)*4,edge=False)
# One colour and one sign for each stone, so nobody needs to tell colours apart.
SONG=[('crimson',29,8),('orange',11,9),('green',11,12),('blue',19,17),('purple',30,28)]
def song(i,lit=False):
    mat,bright,mid=SONG[i]; s=S(52,48); s.ell(25.5,26,24.5,20.5,'stone')
    s.ell(25.5,23,22,17.5,mat if lit else 'steel'); c=19 if lit else mid; m=lambda *p:s.poly(p,(c,)*4,edge=False)
    cx,cy=25,22
    if lit: ring(s,25.5,23,19.5,15,bright)
    if i==0: m((cx,cy-9),(cx+10,cy+8),(cx-10,cy+8))
    if i==1: s.ell(cx+.5,cy+.5,9,8.5,(c,)*4,edge=False)
    if i==2: m((cx-8,cy-7),(cx+8,cy-7),(cx+8,cy+7),(cx-8,cy+7))
    if i==3: m((cx,cy-10),(cx+7,cy),(cx,cy+10),(cx-7,cy))
    if i==4: s.g[cy-3:cy+4,cx-9:cx+10]=c; s.g[cy-9:cy+10,cx-3:cx+4]=c
    return s.done()
def mirror(rising=False):
    """Polished silver on a foot, seen from above. It leans like the slash or the backslash that throws the light back."""
    s=S(52,52); s.ell(25.5,28,17,14,'stone'); s.ell(25.5,26,13,10.5,'gold')
    f=(lambda x:x) if rising else (lambda x:51-x)
    a,b=(f(7),43),(f(43),7)
    s.line([a,b],'gold',11); s.line([a,b],'blue',7,edge=False); s.line([(f(9),41),(f(41),9)],(18,)*4,3,edge=False); s.line([(f(14),36),(f(24),26)],(19,)*4,2,edge=False)
    for x,y in(a,b): s.ell(x,y,4,4,'gold')
    return s.done()
def lamp():
    """A lantern that never goes out."""
    s=S(44,56); s.ell(21.5,46,17,8,'stone'); s.sym(34,[5,5,4,4,4,5,6,8],'gold',cx=22); s.rows(12,[(10,33)]*22,'gold'); s.rows(15,[(13,30)]*16,(10,10,11,19),edge=False)
    s.ell(21.5,23,6,6,(19,)*4,edge=False); s.rows(5,[(18,25),(15,28),(13,30),(11,32),(9,34),(8,35),(8,35)],'gold')
    for x in(12,31): s.g[14:32,x]=5
    return s.done()
def crystal(lit=False):
    s=S(48,60); s.ell(23.5,49,20,9,'stone'); s.ell(23.5,47,14,6,'steel')
    mat='white' if lit else 'violet'
    for x,y,w,h in((12,46,6,20),(35,46,6,24),(23,50,9,44)): s.poly([(x-w,y-h*.3),(x-w*.4,y-h),(x+w*.4,y-h),(x+w,y-h*.3),(x+w*.6,y),(x-w*.6,y)],mat)
    if lit:
        s.line([(20,14),(20,40)],(18,)*4,2,edge=False); s.line([(27,12),(29,40)],(11,)*4,2,edge=False)
    else: s.line([(20,14),(18,36)],(29,)*4,1,edge=False)
    return s.done()
def face(mood=0):
    """Waiting, asking, and silent for good."""
    s=S(80,84); s.ell(39.5,73,36,10,'rock'); m='stone' if mood==2 else 'steel'
    s.poly([(12,72),(8,34),(16,12),(30,4),(49,4),(63,12),(71,34),(67,72)],m)
    s.poly([(12,28),(16,22),(34,28),(34,33),(28,33)],m); s.poly([(67,28),(63,22),(45,28),(45,33),(51,33)],m) # brows
    s.poly([(36,30),(43,30),(48,48),(31,48)],m)
    glow=18 if mood==1 else None
    for x in(24,55):
        s.ell(x,36,7,5,(INK,)*4,edge=False)
        if glow: s.ell(x,36,5,3.6,(glow,)*4,edge=False); s.ell(x,36,2,2,(19,)*4,edge=False)
        elif mood==0: s.g[36:38,x-5:x+6]=24
    if mood==1: s.ell(39.5,59,14,7.5,(INK,)*4,edge=False); s.ell(39.5,60,10,4,(16,)*4,edge=False); s.rows(52,[(31,36),(31,36),(32,36)],'steel',edge=False); s.rows(52,[(42,47),(42,47),(42,46)],'steel',edge=False)
    else: s.g[57:60,26:54]=INK; s.g[60,28:52]=21 if mood==0 else 23
    # Moss, and lines of age.
    for x,y in((14,60),(16,63),(62,16),(65,20),(60,13),(13,56)): s.px(13,(x,y),(x+1,y),(x,y+1)); s.px(12,(x+1,y-1))
    for pts in[(20,45),(18,52)],[(60,45),(62,52)],[(33,14),(47,14)],[(30,18),(50,18)]: s.line(pts,(23 if mood<2 else 24,)*4,1,edge=False)
    if mood==2: s.line([(44,5),(38,16),(46,26),(37,40),(43,52),(34,71)],(INK,)*4,3,edge=False)
    return s.done()
def mark():
    """For pointers and news."""
    s=S(32,32); s.ell(15.5,15.5,14.5,14.5,'purple'); s.ell(15.5,15.5,11,11,'violet',edge=False)
    w=(19,)*4
    s.rows(7,[(12,19),(11,20),[(10,13),(18,21)],[(10,13),(18,21)],(18,21),(17,20),(16,19),(14,17),(14,17),(14,17),None,(14,17),(14,17),(14,17)],w,edge=False)
    return s.done()
PUZZLES=dict(Plate=[plate(),plate(True)],Slab=[slab(),slab(True)],Mirror=[mirror(),mirror(True)],Lamp=[lamp()],Crystal=[crystal(),crystal(True)],
 Face=[face(0),face(1),face(2)],PuzzleMark=[mark()],**{f'Song/{i}':[song(i),song(i,True)] for i in range(5)})
# Light runs through the middle of lamp and crystal, and the face stands on its foot.
FEET=dict(Lamp=(22,33),Crystal=(24,30),Face=(40,14))
if __name__=='__main__':
    x=0; fr=[f for v in PUZZLES.values() for f in v]; im=Image.new('RGB',(sum(f.w+6 for f in fr[:12]),200),(58,68,102)); y=0
    for i,f in enumerate(fr):
        if i==12: x,y=0,100
        im.paste(f.img(),(x,y),f.img()); x+=f.w+6
    im.resize((im.width*2,im.height*2),0).save('/tmp/puzzles.png')
