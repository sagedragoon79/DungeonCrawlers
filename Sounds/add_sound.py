"""Puts a recording into the game in place of a made sound: python3 add_sound.py Chest chest.wav [chest2.wav ...]

The name is one from SoundKind.cs. Several files take turns. Each is cut at its silent ends and made as loud as the
others. To go back to the made sound, run make_sounds.py with its name. Needs numpy, scipy and ffmpeg.
"""
import re
import sys

import files

if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    name, paths = sys.argv[1], sys.argv[2:]
    kinds = re.findall(r"^\s+(\w+),?$", files.KINDS.read_text(), re.MULTILINE)
    if name not in kinds[1:]:
        sys.exit(f"The game has no sound called {name}. It has: {', '.join(kinds[1:])}")
    files.save(name, [files.load(path) for path in paths])
    files.remember_replaced(name)
    files.finish()
