# DungeonCrawlers

A fantasy survivor game for phones and handhelds. You build a party of four heroes and steer them together through a dungeon while they fight on their own.

This is milestone 2: a full run in one room. Pick a party, level up, and beat the boss that arrives after three minutes. All art is placeholder.

## Play it

1. Install Unity 6000.7.1f1 with Android Build Support.
2. Open this folder as a project and open `Assets/DungeonCrawlers/Scenes/Combat.unity`.
3. Press Play. `Dungeon Crawlers > Build Android` and `Build Windows` in the menu bar write to `Builds/`.

| | Touch | Gamepad | Keyboard |
| --- | --- | --- | --- |
| Steer | Drag on the left half of the screen | Left stick or D-pad | WASD or arrows |
| Change formation | Formation button | Right shoulder | Tab |
| Signature abilities | Four round buttons | A, B, X, Y | 1, 2, 3, 4 |
| Auto-cast on or off | Auto-cast button | Left shoulder | C |
| Menus and upgrade cards | Tap | D-pad and A | Arrows and Enter |
| Stress test (200 enemies) | Top right button | Select | F |

The four abilities work together:

- **Knight, Taunt:** enemies rush the Knight, who takes much less damage. Knight hits shatter frozen enemies.
- **Ranger, Volley:** arrows rain on the thickest crowd and mark enemies to take 30% more damage.
- **Wizard, Frost Nova:** freezes the biggest group in range. Firebolts set enemies burning.
- **Cleric, Sanctuary:** heals heroes who stay inside. Burning enemies that die inside heal the party too.

A round button pulses white when its ability would do the most good. Auto-cast starts switched on and uses the same rule.

When a hero falls, hold the party beside them for three seconds to revive them.

## Code

- `Assets/DungeonCrawlers/Sim`: the combat rules in plain C#, with no Unity code. Every tunable number is in `SimConfig.cs`, and the upgrades are in `Upgrade.cs`.
- `Assets/DungeonCrawlers/Game`: input, drawing and the on-screen controls.
- `Assets/DungeonCrawlers/Editor`: project setup and build menu.
- `Tests/Sim.Tests`: tests of the rules, including bots that play whole runs to check difficulty.

The tests need the .NET 10 SDK but not Unity:

```
dotnet test Tests/Sim.Tests
```
