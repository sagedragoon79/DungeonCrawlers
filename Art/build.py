"""Draws every sprite, checks it against the palette and packs the sheet the game loads.

    pip install numpy pillow
    cd Art && python3 build.py

Writes sprites.png and sprites.txt, and the same pair for effects, puzzles, special rooms, the looks further down, bosses, the interface and the attacks of enemies. Each line of the text file is one row of animation frames:
name, x and y of the first frame from the top left, width, height, pivot x and y from the bottom left, number of frames.
Frames stand next to each other with two empty pixels between them."""
import os
import numpy as np
from PIL import Image
import attacks
import depths
import effects
import heroes
from canvas import CLASSES,DIRS,PAL,RACES
from equipment import RUNES,TRINKETS
from items import ITEMS,hopping
from monsters import BOSSES,COMPANIONS,ENEMIES,EYES,asleep,bear
from passages import PASSAGES,TRAPS,spring,walltop
from puzzles import FEET,PUZZLES
import devices
import rooms
from rules import PLACES,RULES,STAR,STAR_PIVOT
from scenery import BLESSINGS,KINDS,PICKUPS,PILLAR_RADII,THINGS,floor,mimic,pillar,totem,wall
from surprises import SURPRISES,crackedwall,goblin
from ui import TILED,UI
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../Assets/DungeonCrawlers/Resources/Art')
SIZE=2048; EFFECT_ROWS=1024; PUZZLE_SIZE=512; ROOM_ROWS=512; ROOM_SIZE=1024; PLACE_SIZE=1024; UI_SIZE=512; ITEM_ROWS=256; ATTACK_SIZE=1024; BOSS_ROWS=512; BOSS_SIZE=1024; GAP=2; WALK=(0,1,3) # poses 0 and 2 look the same

def image(g):
    a=np.zeros(g.shape+(4,),np.uint8); f=g>=0; a[f,:3]=PAL[g[f]]; a[f,3]=255; return a
strips=[] # name, frames, pivot, whether the edge repeats
def add(name,frames,pivot=None,tiled=False):
    h,w=frames[0].shape; strips.append((name,frames,pivot or (w/2,h/2),tiled))
for c in CLASSES:
    for r in RACES: add(f'Hero/{c}/{r.lower()}',[heroes.hero(c,r,f,d) for d in DIRS for f in WALK])
for group,things in(('Enemy',ENEMIES),('Companion',COMPANIONS)):
    for n,fn in things.items(): add(f'{group}/{n}',[fn(f).g for f in range(4)])
for n in EYES: add(f'Asleep/{n}',[asleep(n).g])
add('Bear',[bear(f).g for f in range(4)])
for k in KINDS:
    add(f'Floor/{k}',[floor(k).g],tiled=True); add(f'Wall/{k}',[wall(k).g],tiled=True); add(f'WallTop/{k}',[walltop(k).g],tiled=True)
    for r in PILLAR_RADII: g=pillar(k,r).g; add(f'Pillar/{k}/{r}',[g],(g.shape[1]/2,r+1))
for n,fn in PICKUPS.items(): add(f'Pickup/{n}',[fn().g])
for n,fn in BLESSINGS.items(): add(f'Blessing/{n}',[fn().g])
for n,fn in RUNES.items(): add(f'Rune/{n}',[fn().g])
for n,fn in TRINKETS.items(): add(f'Trinket/{n}',[fn().g])
for n,s in RULES.items(): add(f'Rule/{n}',[s.g])
add('FallingStar',[STAR().g],STAR_PIVOT)
for n,fn in TRAPS.items(): add(f'Trap/{n}',[fn().g,fn(True).g])
for n,fn in {**THINGS,**PLACES,**SURPRISES,**PASSAGES}.items(): add(n,[fn().g],tiled=n=='DoorLeaf' or n.startswith('Gate'))
add('Spring',[spring().g,spring(True).g])
add('Totem',[totem().g],(16,4)); add('Enemy/Goblin',[goblin(f).g for f in range(4)]); add('Enemy/Mimic',[mimic(f).g for f in range(4)]); add('GoblinLoot',[goblin(f,True).g for f in range(4)],(16,16)); add('CrackedWall',[crackedwall().g],(16,80))

loose=[e for e in heroes.EDGES if e[4]<e[5]]; assert not loose,f'ears that do not touch the head: {loose}'
def pack(file,strips,rows,size=SIZE):
    sheet=np.zeros((rows,size,4),np.uint8); lines=[]; x=y=row=0
    for name,frames,(px,py),tiled in sorted(strips,key=lambda s:-s[1][0].shape[0]):
        h,w=frames[0].shape[:2]; width=(w+GAP)*len(frames)
        if x+width>size: x=0; y+=row; row=0
        assert y+h+GAP<=rows,'the sheet is full'
        row=max(row,h+GAP); lines.append(f'{name} {x+1} {y+1} {w} {h} {px:g} {py:g} {len(frames)}')
        for g in frames:
            # Floors repeat their edge into the gap, or thin lines would show where two tiles meet.
            a=image(np.pad(g,1,mode='edge') if tiled else np.pad(g,1,constant_values=-1)) if g.ndim==2 else np.pad(g,((1,1),(1,1),(0,0)),mode='edge' if tiled else 'constant')
            sheet[y:y+h+2,x:x+w+2]=a; x+=w+GAP
    os.makedirs(OUT,exist_ok=True)
    Image.fromarray(sheet).save(os.path.join(OUT,file+'.png'))
    open(os.path.join(OUT,file+'.txt'),'w',newline='\n').write('\n'.join(sorted(lines))+'\n')
    print(file,len(lines),'rows of frames,',sum(len(s[1]) for s in strips),'sprites, sheet filled down to',y+row)
pack('sprites',strips,SIZE)
pack('bosses',[(n,[fn(f).g for f in range(4)],(48,48),False) for n,fn in BOSSES.items()],BOSS_ROWS,BOSS_SIZE)
pack('effects',[(n,f,p or (f[0].shape[1]/2,f[0].shape[0]/2),n=='Bolt' or n.startswith(('Ray/','Streak/'))) for n,f,p in effects.all_effects()],EFFECT_ROWS)
pack('puzzles',[(n,[s.g for s in f],FEET.get(n) or (f[0].w/2,f[0].h/2),False) for n,f in PUZZLES.items()],PUZZLE_SIZE,PUZZLE_SIZE)
pack('rooms',[(n,[s.g for s in f],rooms.foot(n,f[0]),False) for n,f in rooms.ROOMS.items()]+[('Use/'+n,[s.g for s in f],devices.foot(n,f[0]),n in devices.TILES) for n,f in devices.DEVICES.items()],ROOM_ROWS,ROOM_SIZE)
pack('places',list(depths.all_depths()),PLACE_SIZE,PLACE_SIZE)
pack('items',[(n,[fn().g],(16,16),False) for n,fn in ITEMS.items()]+[('Frog',[hopping(f).g for f in range(4)],(12,12),False)],ITEM_ROWS,512)
pack('ui',[(n,[s.g for s in f],(f[0].w/2,f[0].h/2),n in TILED) for n,f in UI.items()],UI_SIZE,UI_SIZE)
pack('attacks',[(n,f,p or (f[0].shape[1]/2,f[0].shape[0]/2),n.endswith('Lane')) for n,f,p in attacks.all_attacks()],ATTACK_SIZE,ATTACK_SIZE)
