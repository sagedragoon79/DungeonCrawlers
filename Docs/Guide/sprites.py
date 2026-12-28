"""Copies the sprites the game guide shows into one small sheet, sprites.png, with sprites.json to find them."""
import json
from pathlib import Path

from PIL import Image

GUIDE = Path(__file__).parent
ART = GUIDE.parent.parent / "Assets/DungeonCrawlers/Resources/Art"
WIDTH = 512

wanted = ("Hero/", "Enemy/", "Boss/", "Blessing/", "Pickup/", "Rule/", "Rune/", "Trinket/", "Companion/", "Town", "Item/", "Trap/")
extra = {"Altar", "Bear", "Brazier", "Cage", "Chest", "CrackedWall", "Floor/Crypt", "Gate", "GateBars", "GoldenChest", "Hoard", "Idol", "Key", "Sleep",
         "Soul", "Spring", "Torch", "Totem", "WakingEye", "Wall/Crypt"}

guide = json.loads((GUIDE / "guide.json").read_text())
classic = {f"Hero/{c['name']}/{c['race']}" for c in guide["classes"]} | {f"Hero/Fighter/{r['Id']}" for r in guide["races"]}

sheet = Image.open(ART / "sprites.png").convert("RGBA")
pictures = {}
for line in (ART / "sprites.txt").read_text().splitlines():
    parts = line.split()
    if len(parts) < 8:
        continue
    name = parts[0]
    if name not in extra and not name.startswith(wanted) or name.startswith("Hero/") and name not in classic:
        continue
    x, y, width, height = (int(float(p)) for p in parts[1:5])
    pictures[name] = sheet.crop((x, y, x + width, y + height))

places, x, y, row = {}, 0, 0, 0
for name, picture in sorted(pictures.items(), key=lambda item: (-item[1].height, item[0])):
    if x + picture.width > WIDTH:
        x, y, row = 0, y + row + 1, 0
    places[name] = [x, y, picture.width, picture.height]
    x, row = x + picture.width + 1, max(row, picture.height)

result = Image.new("RGBA", (WIDTH, y + row))
for name, (left, top, _, _) in places.items():
    result.paste(pictures[name], (left, top))
result.save(GUIDE / "sprites.png")
(GUIDE / "sprites.json").write_text(json.dumps({"width": WIDTH, "height": y + row, "at": places}, separators=(",", ":")) + "\n")
