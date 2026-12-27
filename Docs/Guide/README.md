# Game guide

A web page with everything about the game: classes and their prestige classes side by side, techniques, dungeons, items and quests. `index.html` draws it from these files:

- `guide.json`: numbers and descriptions, written by `Export` straight from the combat rules. Never edit it by hand.
- `bots.json`: how often bots win with every prestige class, also written by `Export`.
- `sprites.png` and `sprites.json`: the pictures, copied from the game's sheet by `sprites.py`.
- `notes.json`: everything written by hand, such as the version line, planned changes and open choices.

After the rules or the art change, run this from the top folder of the repository, with the .NET 10 SDK and Python with Pillow:

```
dotnet run -c Release --project Docs/Guide/Export -- . Docs/Guide
python3 Docs/Guide/sprites.py
```

To play the bots again, which takes about a minute and a half:

```
dotnet run -c Release --project Docs/Guide/Export -- . Docs/Guide --bots
```

Then update the version line and the planned changes in `notes.json`, and publish the page and its five data files to the same artifact. A new attack, ability or bonus also needs a line in `attack`, `button` or `always` in `index.html`.

To see the page locally: `python3 -m http.server --directory Docs/Guide`.
