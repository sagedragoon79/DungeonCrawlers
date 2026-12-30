using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // Tombs, halls of fire and rising water. They only stand on maps drawn by hand. Webs are drawn like furniture.
    public sealed partial class CombatView
    {
        private const float FlamesPerSecond = 14f;
        private static readonly Color Embers = new Color32(0xf7, 0x76, 0x22, 0xff);

        private static readonly Color Foam = new Color32(0x2c, 0xe8, 0xf5, 0xff);

        private readonly List<SpriteRenderer> _tombs = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _workBacks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _workFills = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _vents = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _embers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _flames = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _tides = new List<SpriteRenderer>();
        private int _worksShown;

        private void DrawDesign(CombatSim sim)
        {
            _worksShown = 0;
            DrawTombs(sim);
            DrawWebWork(sim);
            DrawFireHalls(sim);
            DrawTides(sim);
            MoveFloor(sim);
            DrawDevices(sim);
            DrawPortals(sim);
            DrawLampLight(sim);
            Match(_workBacks, _worksShown, _art.Square, "Work back", EffectOrder + 10);
            Match(_workFills, _worksShown, _art.Square, "Work progress", EffectOrder + 11);
        }

        private void DrawTombs(CombatSim sim)
        {
            Match(_tombs, sim.Tombs.Count, null, "Tomb", GroundOrder);
            for (int i = 0; i < sim.Tombs.Count; i++)
            {
                Tomb tomb = sim.Tombs[i];
                Vector2 position = tomb.Position.ToUnity();
                _tombs[i].sprite = _art.Tomb[tomb.IsOpen ? 1 : 0];
                _tombs[i].transform.position = position - new Vector2(0f, 0.7f);
                _tombs[i].sortingOrder = OrderFor(position);
                ShowHeroesBehind(_tombs[i], _tombs[i].color.a, sim, position.y);
                if (!tomb.IsOpen && tomb.Progress > 0f) DrawWork(position + new Vector2(0f, 1.6f), tomb.Progress);
            }
        }

        private void DrawWebWork(CombatSim sim)
        {
            if (sim.Map == null) return;
            foreach (WebWall web in sim.Map.Webs)
                if (!web.IsCut && web.Progress > 0f) DrawWork(web.Position.ToUnity() + new Vector2(0f, 1.2f), web.Progress);
        }

        private void DrawWork(Vector2 bar, float progress)
        {
            if (_worksShown == _workBacks.Count)
            {
                _workBacks.Add(NewRenderer(_art.Square, "Work back", EffectOrder + 10));
                _workFills.Add(NewRenderer(_art.Square, "Work progress", EffectOrder + 11));
            }

            SpriteRenderer back = _workBacks[_worksShown], fill = _workFills[_worksShown++];
            back.color = new Color(0f, 0f, 0f, 0.75f);
            back.transform.position = bar;
            back.transform.localScale = new Vector3(1.6f, 0.26f, 1f);
            fill.color = UiKit.Gold;
            fill.transform.position = bar - new Vector2(0.75f * (1f - progress), 0f);
            fill.transform.localScale = new Vector3(1.5f * progress, 0.16f, 1f);
        }

        /// <summary>Whatever runs through halls: fire, boulders, waves or cannon balls. The floor shows it before it comes.</summary>
        private void DrawFireHalls(CombatSim sim)
        {
            int halls = sim.Map?.FireHalls.Count ?? 0, pieces = 0;
            SweepKind kind = halls > 0 ? sim.Map.Design.Sweep : SweepKind.Fire;
            bool hasMouth = kind == SweepKind.Fire || kind == SweepKind.Cannon;
            Match(_vents, hasMouth ? halls : 0, null, "Bellows", FloorOrder + 5);
            Match(_embers, halls, _art.Square, "Embers", GroundOrder + 3);
            for (int i = 0; i < halls; i++)
            {
                FireHall hall = sim.Map.FireHalls[i];
                Vector2 min = hall.Min.ToUnity(), size = hall.Max.ToUnity() - min;
                Vector2 way = (hall.IsSideways ? Vector2.right : Vector2.up) * (hall.IsReversed ? -1f : 1f);
                Vector2 bellows = min + size * 0.5f - way * hall.Length * 0.5f;
                float width = hall.IsSideways ? size.y : size.x, turn = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f;
                bool isLit = hall.Warning > 0f || hall.Front >= 0f;
                if (hasMouth)
                {
                    _vents[i].sprite = kind == SweepKind.Cannon ? _art.Cannon[isLit ? 1 : 0] : _art.Vent[isLit ? 1 : 0];
                    _vents[i].transform.position = bellows + way * (kind == SweepKind.Cannon ? 1.2f : 1.6f);
                    _vents[i].transform.rotation = Quaternion.Euler(0f, 0f, kind == SweepKind.Cannon ? turn : 0f);
                }

                // The floor glows brighter and brighter before the fire comes, for as long as it is still ahead.
                float done = Mathf.Max(0f, hall.Front), left = hall.Length - done;
                _embers[i].enabled = isLit;
                Vector2 middle = bellows + way * (done + left * 0.5f);
                _embers[i].transform.position = middle;
                _embers[i].transform.localScale = hall.IsSideways ? new Vector3(left, size.y, 1f) : new Vector3(size.x, left, 1f);
                // A wave does no harm to the party.
                Color glow = kind == SweepKind.Wave ? Foam : Embers;
                glow.a = hall.Front >= 0f ? 0.3f : 0.06f + 0.24f * (1f - hall.Warning) + 0.05f * Mathf.Sin(sim.Time * 20f);
                if (kind == SweepKind.Wave) glow.a *= 0.45f;
                _embers[i].color = glow;
                switch (kind)
                {
                    case SweepKind.Boulder when isLit:
                        // They tremble before they roll.
                        int stones = Mathf.CeilToInt(width / _art.Boulder[0].bounds.size.x);
                        for (int k = 0; k < stones; k++)
                        {
                            float ahead = Mathf.Max(1.2f, hall.Front - (k * 5 % 3) * 0.5f), aside = (k + 0.5f) * width / stones - width * 0.5f;
                            Vector2 place = bellows + way * ahead + new Vector2(way.y, way.x) * aside + new Vector2(hall.Front < 0f ? 0.06f * Mathf.Sin(sim.Time * 50f + k) : 0f, 0f);
                            AddSweeper(ref pieces, _art.Boulder[((int)(done * 1.1f) + k) % _art.Boulder.Length], place, 1f, 0f, OrderFor(place - new Vector2(0f, 1f)));
                        }

                        break;
                    case SweepKind.Wave when hall.Front >= 0f:
                        DrawWave(sim, hall, bellows, way, width, turn, ref pieces);
                        break;
                    case SweepKind.Cannon when hall.Front >= 0f:
                        int balls = Mathf.Max(1, Mathf.RoundToInt(width / 1.5f));
                        for (int k = 0; k < balls; k++)
                        {
                            Vector2 ball = bellows + way * hall.Front + new Vector2(way.y, way.x) * ((k + 0.5f) * width / balls - width * 0.5f);
                            AddSweeper(ref pieces, _art.CannonBall, ball, 1.1f, 0f, OrderFor(ball) + 1);
                        }

                        break;
                    case SweepKind.Fire when hall.Front >= 0f:
                        DrawFlames(sim, hall, bellows, way, width, ref pieces);
                        break;
                }
            }

            Match(_flames, pieces, null, "Flame", 0);
        }

        private void AddSweeper(ref int count, Sprite sprite, Vector2 position, float scale, float angle, int order)
        {
            if (count == _flames.Count) _flames.Add(NewRenderer(null, "Flame"));
            SpriteRenderer view = _flames[count++];
            view.sprite = sprite;
            view.transform.position = position;
            view.transform.localScale = Vector3.one * scale;
            view.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            view.sortingOrder = order;
        }

        private void DrawFlames(CombatSim sim, FireHall hall, Vector2 bellows, Vector2 way, float width, ref int count)
        {
            Vector2 across = new Vector2(way.y, way.x);
            Sprite[] frames = Fx.Flame;
            for (int row = 0; row < 3; row++)
            for (float at = 0.4f; at < width; at += 0.8f)
            {
                float along = hall.Front - row * 0.7f;
                if (along < 0f) continue;
                Vector2 foot = bellows + way * along + across * (at - width * 0.5f + (row % 2) * 0.35f) - new Vector2(0f, 0.3f);
                AddSweeper(ref count, frames[(int)(sim.Time * FlamesPerSecond + at * 5f + row * 3) % (frames.Length - 1)], foot, row == 0 ? 2f : row == 1 ? 1.6f : 1.1f, 0f, OrderFor(foot));
            }
        }

        /// <summary>A long crest across the hall, and lower ones behind it.</summary>
        private void DrawWave(CombatSim sim, FireHall hall, Vector2 bellows, Vector2 way, float width, float turn, ref int count)
        {
            Vector2 across = new Vector2(way.y, way.x);
            for (int row = 0; row < 3; row++)
            {
                float along = hall.Front - row * 1.1f - 1.2f;
                if (along < 0f) continue;
                Sprite crest = _art.Crest[((int)(sim.Time * FlamesPerSecond * 0.6f) + row * 2) % _art.Crest.Length];
                for (float at = 0.5f; at < width; at += 1f)
                {
                    Vector2 foot = bellows + way * along + across * (at - width * 0.5f);
                    AddSweeper(ref count, crest, foot, 1f, turn, OrderFor(foot) + 40);
                }
            }
        }

        /// <summary>The water creeps over the stones of a path before it takes them.</summary>
        private readonly HashSet<Vector2Int> _wetCells = new HashSet<Vector2Int>();

        private void DrawTides(CombatSim sim)
        {
            int count = 0;
            if (sim.Map != null)
                foreach (Causeway causeway in sim.Map.Causeways)
                {
                    if (!causeway.IsSinking || causeway.IsGone) continue;
                    _wetCells.Clear();
                    // The lake around it takes part, or its old rim would leave gaps at the corners.
                    foreach (System.Numerics.Vector2 stone in sim.Map.StonesOf(causeway))
                    {
                        System.Numerics.Vector2 cell = stone - sim.Map.Corner;
                        for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (IsWet((int)cell.X + dx, (int)cell.Y + dy)) _wetCells.Add(new Vector2Int((int)cell.X + dx, (int)cell.Y + dy));
                    }

                    bool IsWet(int x, int y) => sim.Map.FurnitureAt(x, y) == Furniture.Water || causeway.Covers(sim.Map, x, y);
                    // The same shore as around a lake, still shallow enough to see the stones.
                    var color = new Color(1f, 1f, 1f, 0.55f + 0.15f * Mathf.Sin(sim.Time * 3f));
                    foreach (Vector2Int cell in _wetCells)
                    {
                        int x = cell.x, y = cell.y;
                        AddTide(_art.Furniture[(int)Furniture.Water][(IsWet(x, y + 1) ? 0 : 1) + (IsWet(x + 1, y) ? 0 : 2) + (IsWet(x, y - 1) ? 0 : 4) + (IsWet(x - 1, y) ? 0 : 8)]);
                        for (int corner = 0; corner < 4; corner++)
                        {
                            int dx = corner % 2 == 0 ? -1 : 1, dy = corner < 2 ? 1 : -1;
                            if (IsWet(x + dx, y) && IsWet(x, y + dy) && !IsWet(x + dx, y + dy)) AddTide(_art.ShoreCorners[(int)Furniture.Water][corner], 1);
                        }

                        void AddTide(Sprite sprite, int above = 0)
                        {
                            if (count == _tides.Count) _tides.Add(NewRenderer(null, "Tide"));
                            SpriteRenderer tide = _tides[count++];
                            tide.sprite = sprite;
                            tide.sortingOrder = FloorOrder + 3 + above;
                            tide.transform.position = sim.Map.CentreOf(x, y).ToUnity();
                            tide.color = color;
                        }
                    }
                }

            Match(_tides, count, null, "Tide", FloorOrder + 3);
        }

        /// <returns>False if the event is about something else.</returns>
        private bool ReadDesignEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.TombOpened:
                case SimEventType.TombCalled:
                    _shakeUntil = Time.time + 0.3f;
                    Fill(Fx.Burst(Element.Dust), position, simEvent.Radius, 6, 0.55f, 0.15f);
                    Spray(Fx.StoneShard, position, 10, 5f, 0.7f);
                    Spray(Fx.BoneShard, position, 5, 4f, 0.7f);
                    return true;
                case SimEventType.WebCut:
                    Fill(Fx.Puff(Element.Dust), position, simEvent.Radius, 10, 0.6f, 0.1f);
                    return true;
                case SimEventType.FireStarted:
                    _shakeUntil = Time.time + 0.25f;
                    bool isHot = sim.Map.Design.Sweep == SweepKind.Fire || sim.Map.Design.Sweep == SweepKind.Cannon;
                    if (isHot) Fill(Fx.Burst(Element.Fire), position, simEvent.Radius, 6, 0.5f, 0.1f);
                    else Fill(Fx.Puff(Element.Dust), position, simEvent.Radius, 6, 0.5f, 0.1f);
                    return true;
                case SimEventType.BossWeakened:
                    Wave(position, UiKit.Gold, 0.9f, 0.4f, 9f);
                    foreach (Enemy enemy in sim.Enemies)
                        if (enemy.Type == EnemyType.Boss) Fill(Fx.Burst(Element.Holy), enemy.Position.ToUnity(), 2f, 8, 0.6f, 0.2f);
                    return true;
                case SimEventType.DesignedMapEntered:
                case SimEventType.FireWarned:
                case SimEventType.CausewaySinks:
                case SimEventType.CausewayGone:
                    return true;
                default:
                    return ReadDeviceEvent(sim, simEvent);
            }
        }
    }
}
