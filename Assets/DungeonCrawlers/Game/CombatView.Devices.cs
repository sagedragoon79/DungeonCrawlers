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
        private const int LightSlices = 10;

        /// <summary>Eggs tremble for this long before they hatch.</summary>
        private const float HatchWarning = 8f;

        private static readonly Color LampLight = new Color32(0xfe, 0xe7, 0x61, 0xff);

        private readonly List<SpriteRenderer> _devices = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _deviceReach = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _portals = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _portalGlows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _iceFloor = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _light = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer>[] _movingFloor =
        {
            new List<SpriteRenderer>(), new List<SpriteRenderer>(), new List<SpriteRenderer>(), new List<SpriteRenderer>()
        };

        private SpriteRenderer _sun;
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

        /// <summary>Many thin slices of light, each as long as the walls allow.</summary>
        private void DrawLampLight(CombatSim sim)
        {
            bool shines = sim.Map?.Design != null && sim.Map.Design.HasBeam;
            if (_sun == null) _sun = NewRenderer(_art.Sun, "Great lamp", FloorOrder + 5);
            _sun.enabled = shines;
            shines &= !sim.IsEscaping;
            Match(_light, shines ? LightSlices : 0, _art.LightSlice, "Lamp light", GroundOrder + 2);
            if (!shines) return;
            float part = sim.Config.BeamDegrees * Mathf.Deg2Rad / LightSlices;
            float height = _art.LightSlice.bounds.size.y, length = _art.LightSlice.bounds.size.x;
            for (int i = 0; i < LightSlices; i++)
            {
                float angle = sim.BeamAngle + (i - (LightSlices - 1) * 0.5f) * part, reach = LightReach(sim, angle);
                Transform slice = _light[i].transform;
                slice.position = Vector3.zero;
                slice.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                slice.localScale = new Vector3(reach / length, 2f * reach * Mathf.Tan(part * 0.5f) / height, 1f);
                Color color = LampLight;
                color.a = 0.34f + 0.04f * Mathf.Sin(sim.Time * 5f + i * 1.7f);
                _light[i].color = color;
            }
        }

        private static float LightReach(CombatSim sim, float angle)
        {
            const float step = 0.25f;
            DungeonMap map = sim.Map;
            var way = new System.Numerics.Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float at = 1f; at < sim.Config.BeamReach; at += step)
            {
                System.Numerics.Vector2 cell = way * at - map.Corner;
                if (!map.IsFloor((int)cell.X, (int)cell.Y)) return at;
            }

            return sim.Config.BeamReach;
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
