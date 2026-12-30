using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What maps for depth 10 and below have: things to use, gates between two places, floor that moves, and the great lamp.
    public sealed partial class CombatView
    {
        private const float FloorFrames = 8f;
        private const float PortalFrames = 7f;
        private const int LightRays = 96;

        /// <summary>Pixels of the lamp's light per unit. It is soft, so a few are enough.</summary>
        private const float LightDetail = 5f;
        private const float SeeThrough = 0.4f;

        /// <summary>Eggs tremble for this long before they hatch.</summary>
        private const float HatchWarning = 8f;

        private static readonly Color RiverBank = new Color(0.66f, 0.62f, 0.5f), IceBank = new Color(0.8f, 0.93f, 1f);
        private static readonly Color LampLight = new Color32(0xfe, 0xe7, 0x61, 0xff);

        private readonly List<SpriteRenderer> _devices = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _deviceReach = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _portals = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _portalGlows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _iceFloor = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _banks = new List<SpriteRenderer>();
        private readonly float[] _lightReach = new float[LightRays];
        private readonly List<SpriteRenderer>[] _movingFloor =
        {
            new List<SpriteRenderer>(), new List<SpriteRenderer>(), new List<SpriteRenderer>(), new List<SpriteRenderer>()
        };

        private SpriteRenderer _sun;
        private SpriteRenderer _light;
        private Texture2D _lightTexture;
        private Color32[] _lightPixels;

        /// <summary>For each pixel of the light: its ray or -1, how far it is from the lamp, and how bright it is.</summary>
        private int[] _lightRay;
        private float[] _lightAway;
        private float[] _lightShare;
        private int _floorFrame = -1;

        private void DrawDevices(CombatSim sim)
        {
            IReadOnlyList<Device> devices = sim.Devices;
            int rings = 0;
            Match(_devices, devices.Count, null, "Device", 0);
            for (int i = 0; i < devices.Count; i++)
            {
                Device device = devices[i];
                Vector2 position = device.Position.ToUnity();
                SpriteRenderer view = _devices[i];
                float alpha = view.color.a;
                view.color = Color.white;
                float tremble = 0f;
                switch (device.Kind)
                {
                    case DeviceKind.Brazier:
                        // One that burns is drawn above the darkness, with all the others.
                        view.enabled = device.IsOpen;
                        view.sprite = _art.Brazier;
                        view.color = new Color(0.45f, 0.45f, 0.5f, 1f);
                        break;
                    case DeviceKind.Clutch:
                        bool isLate = !device.IsOpen && device.Wait < HatchWarning;
                        view.sprite = _art.Devices[(int)device.Kind][device.IsOpen ? 2 : isLate ? 1 : 0];
                        if (isLate) tremble = 0.05f * Mathf.Sin(sim.Time * 45f);
                        break;
                    default:
                        view.sprite = _art.Devices[(int)device.Kind][device.IsOpen ? 1 : 0];
                        break;
                }

                view.transform.position = position + new Vector2(tremble, device.Kind == DeviceKind.Brazier ? 0.4f : -0.6f);
                view.sortingOrder = OrderFor(position);
                ShowHeroesBehind(view, alpha, sim, position.y);
                if (device.Kind == DeviceKind.Brazier) continue;
                bool isBusy = !device.IsOpen && device.Progress > 0f;
                if (isBusy) DrawWork(position + new Vector2(0f, device.Kind == DeviceKind.Crystal ? 2.3f : 1.5f), device.Progress);
                if (device.Kind != DeviceKind.Crystal || !isBusy) continue;

                // Shows whom it will hold.
                if (rings == _deviceReach.Count) _deviceReach.Add(NewRenderer(_art.Ring, "Crystal reach", GroundOrder + 1));
                SpriteRenderer ring = _deviceReach[rings++];
                ring.sprite = _art.Fit(_art.Ring, sim.Config.CrystalReach);
                ring.transform.position = position;
                ring.transform.localScale = Vector3.one * sim.Config.CrystalReach;
                ring.color = MapInfo.Spring * new Color(1f, 1f, 1f, 0.6f);
            }

            Match(_deviceReach, rings, _art.Ring, "Crystal reach", GroundOrder + 1);
        }

        /// <summary>Whatever stands in front of a hero turns see-through, because a player must never lose the party.</summary>
        /// <param name="alpha">How solid it was in the last frame.</param>
        /// <param name="foot">Heroes above this line are behind it.</param>
        private static void ShowHeroesBehind(SpriteRenderer view, float alpha, CombatSim sim, float foot)
        {
            Bounds bounds = view.bounds;
            float goal = 1f;
            foreach (Hero hero in sim.Heroes)
            {
                Vector2 place = hero.Position.ToUnity();
                if (place.y > foot && place.y < bounds.max.y && place.x > bounds.min.x - 0.3f && place.x < bounds.max.x + 0.3f) goal = SeeThrough;
            }

            Color color = view.color;
            color.a = Mathf.MoveTowards(alpha, goal, Time.deltaTime * 4f);
            view.color = color;
        }

        /// <summary>Two gates that belong together have the same colour. They pale while they rest.</summary>
        private void DrawPortals(CombatSim sim)
        {
            int count = sim.Map?.Portals.Count ?? 0;
            Match(_portals, count, null, "Portal", FloorOrder + 5);
            Match(_portalGlows, count, _art.Circle, "Portal glow", FloorOrder + 4);
            for (int i = 0; i < count; i++)
            {
                Vector2 position = sim.Map.Portals[i].ToUnity();
                Color color = MapInfo.PortalColor(i), glow = color;
                bool rests = sim.PortalWait > 0f;
                _portals[i].sprite = _art.Portal[(int)(sim.Time * PortalFrames) % _art.Portal.Length];
                _portals[i].transform.position = position;
                _portals[i].color = rests ? Color.Lerp(color, new Color(0.3f, 0.3f, 0.35f, 1f), 0.6f) : color;
                glow.a = rests ? 0.05f : 0.2f + 0.06f * Mathf.Sin(sim.Time * 3f + i);
                _portalGlows[i].transform.position = position;
                _portalGlows[i].transform.localScale = Vector3.one * 1.9f;
                _portalGlows[i].color = glow;
            }
        }

        private static bool IsSpecialFloor(DungeonMap map, int x, int y) => map.IsIce(x, y) || map.FlowAt(x, y) != System.Numerics.Vector2.Zero;

        /// <summary>Belts, rivers and ice stay where they are, so they are laid together with the walls.</summary>
        private void LayFloors(DungeonMap map, int look)
        {
            _floorFrame = -1;
            FindRuns(map, (x, y) => IsFloor(map, x, y) && map.IsIce(x, y));
            Lay(map, _iceFloor, _art.Ice, "Ice", FloorOrder + 1, true, StoneLight[look]);
            for (int way = 0; way < _movingFloor.Length; way++)
            {
                System.Numerics.Vector2 flow = way == 0 ? System.Numerics.Vector2.UnitX : way == 1 ? System.Numerics.Vector2.UnitY : way == 2 ? -System.Numerics.Vector2.UnitX : -System.Numerics.Vector2.UnitY;
                FindRuns(map, (x, y) => IsFloor(map, x, y) && map.FlowAt(x, y) == flow);
                Lay(map, _movingFloor[way], MovingFloor(map)[way * 4], "Moving floor", FloorOrder + 1, true, Color.white);
            }

            LayBanks(map);
        }

        /// <summary>A rim of stones wherever the floor meets a river or ice.</summary>
        private void LayBanks(DungeonMap map)
        {
            int count = 0;
            void Add(int x, int y, Sprite sprite)
            {
                if (count == _banks.Count) _banks.Add(NewRenderer(null, "Bank", FloorOrder + 2));
                SpriteRenderer view = _banks[count++];
                view.sprite = sprite;
                view.color = map.IsIce(x, y) ? IceBank : RiverBank;
                view.transform.position = map.CentreOf(x, y).ToUnity();
            }

            bool HasBank(int x, int y) => map.IsIce(x, y) || map.FlowAt(x, y) != System.Numerics.Vector2.Zero && map.Design != null && map.Design.IsRiver;
            bool IsDry(int x, int y) => IsFloor(map, x, y) && !IsSpecialFloor(map, x, y) && map.FurnitureAt(x, y) != Furniture.Water;
            for (int y = 1; y < map.Height - 1; y++)
            for (int x = 1; x < map.Width - 1; x++)
            {
                if (!IsFloor(map, x, y) || !HasBank(x, y)) continue;
                int sides = (IsDry(x, y + 1) ? 1 : 0) + (IsDry(x + 1, y) ? 2 : 0) + (IsDry(x, y - 1) ? 4 : 0) + (IsDry(x - 1, y) ? 8 : 0);
                if (sides > 0) Add(x, y, _art.Banks[sides - 1]);
                for (int corner = 0; corner < 4; corner++)
                {
                    int dx = corner % 2 == 0 ? -1 : 1, dy = corner < 2 ? 1 : -1;
                    if (IsDry(x + dx, y + dy) && !IsDry(x + dx, y) && !IsDry(x, y + dy)) Add(x, y, _art.BankCorners[corner]);
                }
            }

            Match(_banks, count, null, "Bank", FloorOrder + 2);
        }

        private Sprite[] MovingFloor(DungeonMap map) => map.Design != null && map.Design.IsRiver ? _art.River : _art.Belt;

        private void MoveFloor(CombatSim sim)
        {
            int frame = (int)(sim.Time * FloorFrames) % 4;
            if (sim.Map == null || frame == _floorFrame) return;
            _floorFrame = frame;
            for (int way = 0; way < _movingFloor.Length; way++)
                foreach (SpriteRenderer view in _movingFloor[way])
                    if (view.enabled) view.sprite = MovingFloor(sim.Map)[way * 4 + frame];
        }

        /// <summary>
        /// One picture that turns with the lamp. In every frame its pixels behind a wall are cleared, so the light ends
        /// where a wall begins.
        /// </summary>
        private void DrawLampLight(CombatSim sim)
        {
            bool shines = sim.Map?.Design != null && sim.Map.Design.HasBeam;
            if (_sun == null) _sun = NewRenderer(_art.Sun, "Great lamp", FloorOrder + 5);
            _sun.enabled = shines;
            shines &= !sim.IsEscaping;
            if (_light != null) _light.enabled = shines;
            if (!shines) return;
            if (_light == null) BuildLight(sim.Config);
            for (int i = 0; i < LightRays; i++)
            {
                float angle = sim.BeamAngle + ((i + 0.5f) * 2f / LightRays - 1f) * LightHalf(sim.Config);
                _lightReach[i] = LightReach(sim, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            }

            for (int i = 0; i < _lightPixels.Length; i++)
                if (_lightRay[i] >= 0)
                    _lightPixels[i].a = (byte)(255f * _lightShare[i] * Mathf.Clamp01((_lightReach[_lightRay[i]] - _lightAway[i]) * LightDetail - 0.5f));
            _lightTexture.SetPixels32(_lightPixels);
            _lightTexture.Apply(false);
            _light.transform.rotation = Quaternion.Euler(0f, 0f, sim.BeamAngle * Mathf.Rad2Deg);
            Color color = LampLight;
            color.a = 0.34f + 0.03f * Mathf.Sin(sim.Time * 5f);
            _light.color = color;
        }

        /// <summary>A little wider than the light that counts, because its edges are soft.</summary>
        private static float LightHalf(SimConfig config) => config.BeamDegrees * 0.55f * Mathf.Deg2Rad;

        private void BuildLight(SimConfig config)
        {
            float half = LightHalf(config);
            int width = Mathf.CeilToInt(config.BeamReach * LightDetail) + 1, height = 2 * Mathf.CeilToInt(config.BeamReach * Mathf.Tan(half) * LightDetail) + 2;
            _lightTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Lamp light"
            };
            _lightPixels = new Color32[width * height];
            _lightRay = new int[width * height];
            _lightAway = new float[width * height];
            _lightShare = new float[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                float along = (x + 0.5f) / LightDetail, across = (y + 0.5f - height * 0.5f) / LightDetail, side = Mathf.Atan2(across, along) / half;
                // White even where it is clear, or the smooth edges would turn dark.
                _lightPixels[i] = new Color32(255, 255, 255, 0);
                _lightRay[i] = Mathf.Abs(side) < 1f ? Mathf.Min(LightRays - 1, (int)((side + 1f) * 0.5f * LightRays)) : -1;
                _lightAway[i] = Mathf.Sqrt(along * along + across * across);
                _lightShare[i] = Mathf.Clamp01((1f - Mathf.Abs(side)) * 5f);
            }

            Sprite sprite = Sprite.Create(_lightTexture, new Rect(0f, 0f, width, height), new Vector2(0f, 0.5f), LightDetail, 0, SpriteMeshType.FullRect);
            _light = NewRenderer(sprite, "Lamp light", GroundOrder + 2);
        }

        /// <summary>Goes from cell to cell until the first one that isn't floor.</summary>
        private static float LightReach(CombatSim sim, Vector2 way)
        {
            DungeonMap map = sim.Map;
            float startX = -map.Corner.X, startY = -map.Corner.Y, at = 0f;
            int x = Mathf.FloorToInt(startX), y = Mathf.FloorToInt(startY), stepX = way.x < 0f ? -1 : 1, stepY = way.y < 0f ? -1 : 1;
            float perX = 1f / Mathf.Max(1e-5f, Mathf.Abs(way.x)), perY = 1f / Mathf.Max(1e-5f, Mathf.Abs(way.y));
            float nextX = (stepX > 0 ? x + 1 - startX : startX - x) * perX, nextY = (stepY > 0 ? y + 1 - startY : startY - y) * perY;
            while (at < sim.Config.BeamReach)
            {
                if (nextX < nextY)
                {
                    at = nextX;
                    nextX += perX;
                    x += stepX;
                }
                else
                {
                    at = nextY;
                    nextY += perY;
                    y += stepY;
                }

                if (!map.IsFloor(x, y)) break;
            }

            return Mathf.Min(at, sim.Config.BeamReach);
        }

        /// <returns>False if the event is about something else.</returns>
        private bool ReadDeviceEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.DeviceUsed:
                    switch (sim.Devices[simEvent.Subject].Kind)
                    {
                        case DeviceKind.Seal:
                            _shakeUntil = Time.time + 0.3f;
                            Fill(Fx.Burst(Element.Shadow), position, 2f, 6, 0.6f, 0.15f);
                            Spray(Fx.StoneShard, position, 12, 5f, 0.7f);
                            break;
                        case DeviceKind.Clutch:
                            Spray(Fx.BoneShard, position, 12, 4f, 0.6f);
                            Fill(Fx.Puff(Element.Dust), position, 1.4f, 5, 0.5f, 0.1f);
                            break;
                        case DeviceKind.Crystal:
                            Wave(position, MapInfo.Spring, 0.6f, 0.5f, simEvent.Radius);
                            Wave(position, MapInfo.Spring, 0.9f, 0.3f, simEvent.Radius);
                            Fill(Fx.Burst(Element.Frost), position, 2f, 6, 0.5f, 0.1f);
                            break;
                        default:
                            Fill(Fx.Puff(Element.Dust), position, 1f, 4, 0.4f, 0.1f);
                            break;
                    }

                    return true;
                case SimEventType.ClutchHatched:
                    Spray(Fx.BoneShard, position, 12, 4f, 0.6f);
                    return true;
                case SimEventType.PortalTaken:
                    Wave(position, MapInfo.PortalColor(simEvent.Subject), 0.6f, 0.3f, 3f);
                    Fill(Fx.Burst(Element.Arcane), position, 1.6f, 5, 0.5f, 0.1f);
                    return true;
                case SimEventType.CausewayRose:
                    return true;
                default:
                    return false;
            }
        }
    }
}
