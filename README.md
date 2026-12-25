# DungeonCrawlers

A fantasy survivor game for phones and handhelds. You build a party of four heroes and steer them together through a dungeon while they fight on their own.

This is milestone 1: one room, four heroes, one enemy type and endless waves. All art is placeholder.

## Play it

1. Install Unity 6000.7.1f1 with Android Build Support.
2. Open this folder as a project and open `Assets/DungeonCrawlers/Scenes/Combat.unity`.
3. Press Play. `Dungeon Crawlers > Build Android` and `Build Windows` in the menu bar write to `Builds/`.

| | Touch | Gamepad | Keyboard |
| --- | --- | --- | --- |
| Steer | Drag on the left half of the screen | Left stick or D-pad | WASD or arrows |
| Change formation | Formation button | Right shoulder | Tab |
| Play again | Button | A or Start | Enter or Space |
| Stress test (200 enemies) | Top right button | Select | F |

When a hero falls, hold the party beside them for three seconds to revive them.

## Code

- `Assets/DungeonCrawlers/Sim`: the combat rules in plain C#, with no Unity code. Every tunable number is in `SimConfig.cs`.
- `Assets/DungeonCrawlers/Game`: input, drawing and the on-screen controls.
- `Assets/DungeonCrawlers/Editor`: project setup and build menu.
- `Tests/Sim.Tests`: tests of the rules, including bots that play whole runs to check difficulty.

The tests need the .NET 10 SDK but not Unity:

```
dotnet test Tests/Sim.Tests
```
