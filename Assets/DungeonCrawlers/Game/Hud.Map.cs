using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The small map in the corner, and news about doors, gates, the key, the spring and traps.
    public sealed partial class Hud
    {
        /// <summary>The free space between the text at the top right and the buttons below.</summary>
        private static readonly Vector2 MiniMapSize = new Vector2(180f, 140f);
        private const float MiniMapSeconds = 0.1f;

        private static readonly Color32 Unknown = new Color32(0, 0, 0, 0);
        private static readonly Color32 Blocked = new Color32(0x3a, 0x44, 0x66, 0xff);
        private static readonly Color32 Seen = new Color32(0x5a, 0x69, 0x88, 0xff);
        private static readonly Color32 InSight = new Color32(0x8b, 0x9b, 0xb4, 0xff);
        private static readonly Color32 PartyDot = new Color32(0x63, 0xc7, 0x4d, 0xff);
        private static readonly Color32 BossDot = new Color32(0xff, 0x00, 0x44, 0xff);
        private static readonly Color32 TreasureDot = new Color32(0xfe, 0xe7, 0x61, 0xff);
        private static readonly Color32 ShrineDot = new Color32(0x2c, 0xe8, 0xf5, 0xff);
        private static readonly Color32 CaptiveDot = new Color32(0xf6, 0x75, 0x7a, 0xff);
        private static readonly Color32 DoorDot = new Color32(0xf7, 0x76, 0x22, 0xff);
        private static readonly Color32 SpringDot = new Color32(0x00, 0x99, 0xdb, 0xff);
        private static readonly Color32 PuzzleDot = new Color32(0xb5, 0x50, 0x88, 0xff);
        private static readonly Color32 LightDot = new Color32(0xfe, 0xae, 0x34, 0xff);
        private static readonly Color32 BarsDot = new Color32(0x3a, 0x44, 0x66, 0xff);
        private static readonly Color32 GateDot = new Color32(0xff, 0xff, 0xff, 0xff);

        private Image _miniMapBack;
        private RawImage _miniMap;
        private Texture2D _miniMapTexture;
        private Color32[] _miniMapPixels;
        private DungeonMap _miniMapOf;
        private float _nextMiniMap;

        private void BuildMiniMap()
        {
            _miniMapBack = _kit.Frame(_fight.transform, "Small map", _kit.Ui.Panel);
            _covers.Add(_miniMapBack);
            var child = new GameObject("Map", typeof(RectTransform));
            child.transform.SetParent(_miniMapBack.transform, false);
            _miniMap = child.AddComponent<RawImage>();
            _miniMap.raycastTarget = false;
        }

        private void DrawMiniMap(CombatSim sim)
        {
            DungeonMap map = sim.Map;
            _miniMapBack.gameObject.SetActive(map != null);
            if (map == null) return;
            if (map != _miniMapOf) FitMiniMap(map);
            else if (Time.unscaledTime < _nextMiniMap) return;
            _nextMiniMap = Time.unscaledTime + MiniMapSeconds;

            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                _miniMapPixels[y * map.Width + x] = !map.IsFloor(x, y) ? Unknown
                    : map.FurnitureAt(x, y) != Furniture.None && map.IsExplored(x, y) ? Blocked
                    : map.IsVisible(x, y) ? InSight : map.IsExplored(x, y) ? Seen : Unknown;

            foreach (MapDoor door in map.Doors)
                if (!door.IsOpen && door.IsFound) Fill(map, door.Cells, DoorDot);

            // A path that is about to sink blinks.
            foreach (Causeway causeway in map.Causeways)
                if (causeway.IsSinking && !causeway.IsGone && sim.Time % 1f < 0.5f)
                    foreach (System.Numerics.Vector2 stone in map.StonesOf(causeway)) Mark(map, stone, SpringDot, 0);
            foreach (Tomb tomb in sim.Tombs)
                if (!tomb.IsOpen && map.IsExploredAt(tomb.Position)) Mark(map, tomb.Position, TreasureDot, 0);
            foreach (Device device in sim.Devices)
                if (!device.IsOpen && map.IsExploredAt(device.Position)) Mark(map, device.Position, DotOf(device.Kind), 1);
            for (int i = 0; i < map.Portals.Count; i++)
                if (map.IsExploredAt(map.Portals[i])) Mark(map, map.Portals[i], MapInfo.PortalColor(i), 1);
            foreach (MapGate gate in map.Gates)
                if (gate.IsShut) Fill(map, gate.Cells, BarsDot);
            if (sim.SpringIsFound && !sim.SpringIsDry) Mark(map, sim.SpringPosition.Value, SpringDot, 1);
            if (sim.Puzzle != null && sim.Puzzle.IsFound && !sim.Puzzle.IsOver)
            {
                if (sim.Puzzle is MirrorPuzzle mirrors) DrawLight(map, mirrors);
                else Mark(map, sim.Puzzle.Position, PuzzleDot, 1);
            }

            foreach (Trap trap in sim.Traps)
                if (trap.IsFound && !trap.IsDisarmed) Mark(map, trap.Position, BossDot, 0);
            foreach (Shrine shrine in sim.Shrines)
                if (!shrine.IsOpen) Mark(map, shrine.Position, ShrineDot, 1);
            foreach (Chest chest in sim.Chests)
                if (!chest.IsOpen && !chest.IsStolen) Mark(map, chest.Position, TreasureDot, 1);
            if (sim.KeyIsHere && sim.KeyIsFound) Mark(map, sim.KeyPosition, TreasureDot, 0);
            if (sim.CageIsHere && !sim.Cage.IsOpen) Mark(map, sim.Cage.Position, CaptiveDot, 1);
            if (sim.IsEscaping) Mark(map, sim.GatePosition, GateDot, 1);
            foreach (Enemy enemy in sim.Enemies)
                if (enemy.Type == EnemyType.Boss || enemy.Type == EnemyType.Gravewarden) Mark(map, enemy.Position, BossDot, 1);
            Mark(map, sim.PartyPosition, PartyDot, 1);
            _miniMapTexture.SetPixels32(_miniMapPixels);
            _miniMapTexture.Apply(false);
        }

        private static Color32 DotOf(DeviceKind kind) =>
            kind == DeviceKind.Crystal ? ShrineDot : kind == DeviceKind.Sluice ? SpringDot : kind == DeviceKind.Brazier ? LightDot
            : kind == DeviceKind.Lever ? DoorDot : PuzzleDot;

        /// <summary>The light shows on the map even where nobody has been, because it is the way to follow.</summary>
        private void DrawLight(DungeonMap map, MirrorPuzzle puzzle)
        {
            for (int i = 1; i < puzzle.Light.Count; i++)
            {
                System.Numerics.Vector2 from = puzzle.Light[i - 1], way = puzzle.Light[i] - from;
                int steps = Mathf.CeilToInt(way.Length());
                for (int k = 0; k <= steps; k++) Mark(map, from + way * (k / (float)steps), LightDot, 0);
            }

            foreach (Mirror mirror in puzzle.Mirrors)
                if (map.IsExploredAt(mirror.Position)) Mark(map, mirror.Position, PuzzleDot, 1);
            if (map.IsExploredAt(puzzle.Crystal)) Mark(map, puzzle.Crystal, ShrineDot, 1);
        }

        /// <summary>Every dungeon has its own shape.</summary>
        private void FitMiniMap(DungeonMap map)
        {
            _miniMapOf = map;
            if (_miniMapTexture != null) Destroy(_miniMapTexture);
            _miniMapTexture = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Small map"
            };
            _miniMapPixels = new Color32[map.Width * map.Height];
            _miniMap.texture = _miniMapTexture;
            float scale = Mathf.Min(MiniMapSize.x / map.Width, MiniMapSize.y / map.Height);
            Vector2 size = new Vector2(map.Width, map.Height) * scale;
            UiKit.Place(_miniMapBack.rectTransform, Vector2.one, new Vector2(-20f, -142f), size + Vector2.one * 20f);
            UiKit.Place(_miniMap.rectTransform, Vector2.one * 0.5f, Vector2.zero, size);
        }

        private void Fill(DungeonMap map, CellRect cells, Color32 color)
        {
            for (int y = cells.Y; y < cells.Top; y++)
            for (int x = cells.X; x < cells.Right; x++)
                _miniMapPixels[y * map.Width + x] = color;
        }

        private void Mark(DungeonMap map, System.Numerics.Vector2 position, Color32 color, int reach)
        {
            System.Numerics.Vector2 cell = position - map.Corner;
            for (int y = Mathf.Max(0, (int)cell.Y - reach); y <= Mathf.Min(map.Height - 1, (int)cell.Y + reach); y++)
            for (int x = Mathf.Max(0, (int)cell.X - reach); x <= Mathf.Min(map.Width - 1, (int)cell.X + reach); x++)
                _miniMapPixels[y * map.Width + x] = color;
        }

        /// <returns>False if the event is about something else.</returns>
        private bool ReadMapEvent(CombatSim sim, in SimEvent simEvent)
        {
            int scout = MapInfo.ScoutOf(sim);
            switch (simEvent.Type)
            {
                // The banner has room for about 46 letters.
                case SimEventType.RoomFound:
                    ShowBanner(_kit.Art.PuzzleMark, UiKit.Gold, sim.Map.Rooms[simEvent.Subject].Special.Name);
                    return true;
                case SimEventType.DesignedMapEntered:
                    DesignedMap design = sim.Map.Design;
                    ShowBanner(_kit.Art.PuzzleMark, UiKit.Gold, $"{design.Name}: {design.Hint}");
                    return true;
                case SimEventType.TombOpened:
                    Call("The dead wake!", MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.TombCalled:
                    Call("A tomb breaks open", MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.WebCut:
                    Call("The way is free", MapInfo.Secret, simEvent);
                    return true;
                case SimEventType.CausewaySinks:
                    ShowBanner(_kit.Art.PuzzleMark, MapInfo.Spring, sim.Map.Design.Water == WaterKind.Tide ? "The tide comes in! A path will close." : "The water rises! A path will close.");
                    return true;
                case SimEventType.BossWeakened:
                    ShowBanner(_kit.Art.PuzzleMark, UiKit.Gold, "The light burns the master of this place!");
                    return true;
                case SimEventType.DeviceUsed:
                    CallDevice(sim, simEvent);
                    return true;
                case SimEventType.ClutchHatched:
                    Call("The eggs hatch!", MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.CausewayRose:
                    Call("A path rises", MapInfo.Spring, simEvent);
                    return true;
                case SimEventType.PortalTaken:
                case SimEventType.FireWarned:
                case SimEventType.FireStarted:
                case SimEventType.CausewayGone:
                    return true;
                case SimEventType.KeyFound:
                    ShowBanner(_kit.Art.Key, UiKit.Gold, "A key! It must fit a locked door somewhere.");
                    return true;
                case SimEventType.KeyTaken:
                    ShowBanner(_kit.Art.Key, UiKit.Gold, "You have the key to the treasury!");
                    return true;
                case SimEventType.DoorFound:
                    ShowBanner(_kit.Art.Padlock, UiKit.Gold,
                        sim.HasKey ? "A locked door, and you have the key!" : "A locked door! Pick it, or find the key.");
                    return true;
                case SimEventType.SecretFound:
                    ShowBanner(_kit.Art.Rubble, MapInfo.Secret, "You found a secret passage!");
                    if (scout >= 0) ShowNews(scout, "Look, here!");
                    return true;
                case SimEventType.DoorOpened:
                    if (!sim.Map.Doors[simEvent.Subject].IsSecret) ShowBanner(_kit.Art.GoldenChest, UiKit.Gold, "The treasury is open!");
                    return true;
                case SimEventType.GateFell:
                    Call("The gate falls!", UiKit.Gold, simEvent);
                    return true;
                case SimEventType.GateBroken:
                    Call("The gate breaks!", MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.GateRose:
                    return true;
                case SimEventType.SpringFound:
                    Call("A healing spring", MapInfo.Spring, simEvent);
                    return true;
                case SimEventType.SpringUsed:
                    Call("Healed! The spring runs dry", MapInfo.Spring, simEvent);
                    return true;
                case SimEventType.SleepersFound:
                    if (scout >= 0) ShowNews(scout, "Shh, they sleep");
                    return true;
                case SimEventType.SleepersWoke:
                    Call("They are awake!", MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.TrapFound:
                    if (scout >= 0) ShowNews(scout, "Watch out!");
                    Call("A trap!", MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.TrapDisarmed:
                    bool isRebuilt = sim.Traps[simEvent.Subject].Charges > 0;
                    if (isRebuilt) ShowNews(scout, "Ready for them");
                    Call(isRebuilt ? "Now it catches monsters" : "Trap disarmed", MapInfo.Rebuilt, simEvent);
                    return true;
                case SimEventType.TrapTriggered:
                case SimEventType.TrapSprung:
                    return true;
                default:
                    return false;
            }
        }

        private void CallDevice(CombatSim sim, in SimEvent simEvent)
        {
            switch (sim.Devices[simEvent.Subject].Kind)
            {
                case DeviceKind.Seal:
                    int left = 0;
                    foreach (Device device in sim.Devices)
                        if (device.Kind == DeviceKind.Seal && !device.IsOpen) left++;
                    string rest = left == 0 ? "All seals are broken!" : left == 1 ? "One seal is left." : $"{left} seals are left.";
                    ShowBanner(_kit.Art.PuzzleMark, UiKit.Gold, "The king grows weaker! " + rest);
                    break;
                case DeviceKind.Clutch:
                    Call("Eggs destroyed", MapInfo.Rebuilt, simEvent);
                    break;
                case DeviceKind.Crystal:
                    Call("The crystal holds them!", MapInfo.Spring, simEvent);
                    break;
                case DeviceKind.Lever:
                    Call("Fire!", MapInfo.Armed, simEvent);
                    break;
                case DeviceKind.Sluice:
                    Call("The water drains away", MapInfo.Spring, simEvent);
                    break;
            }
        }

        private void Call(string text, Color color, in SimEvent simEvent)
        {
            _pickupCallout.Label.color = color;
            Show(_pickupCallout, text, simEvent.Position.ToUnity() + Vector2.up);
        }

        private static string KeyText(CombatSim sim)
        {
            if (!sim.HasKey) return "";
            foreach (MapDoor door in sim.Map.Doors)
                if (!door.IsSecret && !door.IsOpen) return "Treasury key   ";
            return "";
        }
    }
}
