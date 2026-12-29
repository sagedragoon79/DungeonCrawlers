"""Makes the fonts of the interface from the Jersey family, a set of pixel fonts whose digits stay easy to tell apart.
The painted main menu has smooth letters, from Roboto.

    npm pack @fontsource/jersey-10@6.0.0 @fontsource/jersey-25@6.0.0 @fontsource/roboto@6.0.1   (unpack all into one folder)
    pip install fonttools brotli
    cd Art && python3 fonts.py that_folder

Jersey is small for its size. Both fonts are enlarged here until a line takes as much room as in Arial, so sizes in the code
mean what they always did. The license, which allows this, is in Fonts/OFL.txt."""
import glob,os,sys
from fontTools.ttLib import TTFont
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../Assets/DungeonCrawlers/Resources/Fonts')
LINE=1.15 # line height of Arial
os.makedirs(OUT,exist_ok=True)
for name,cut,grow in (('Title','jersey-10-latin-400',1.33),('Body','jersey-25-latin-400',1.2),('Painted','roboto-latin-700',1)):
    t=TTFont(glob.glob(f'{sys.argv[1]}/**/{cut}-normal.woff2',recursive=True)[0]); t.flavor=None
    upem=round(t['head'].unitsPerEm/grow); t['head'].unitsPerEm=upem
    up=t['OS/2'].sCapHeight; down=round((LINE*upem-up)/2); top=round(LINE*upem)-down
    # Capitals stand in the middle of the line, so text sits in the middle of its button.
    t['hhea'].ascent,t['hhea'].descent,t['hhea'].lineGap=top,-down,0
    o=t['OS/2']; o.sTypoAscender,o.sTypoDescender,o.sTypoLineGap,o.usWinAscent,o.usWinDescent=top,-down,0,top,down
    t.save(os.path.join(OUT,name+'.ttf')); print(name,upem,top,down)
