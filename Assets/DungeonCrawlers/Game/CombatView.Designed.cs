using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // Tombs, halls of fire and rising water. They only stand on maps drawn by hand. Webs are drawn like furniture.
    public sealed partial class CombatView
    {
        private const float FlamesPerSecond = 14f;
        private static readonly Color Rising = new Color32(0x12, 0x4e, 0x89, 0xff);
        private static readonly Color Embers = new Color32(0xf7, 0x76, 0x22, 0xff);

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

        private void DrawFireHalls(CombatSim sim)
        {
            int halls = sim.Map?.FireHalls.Count ?? 0, flames = 0;
            Match(_vents, halls, null, "Bellows", FloorOrder + 5);
            Match(_embers, halls, _art.Square, "Embers", GroundOrder + 3);
            for (int i = 0; i < halls; i++)
            {
                FireHall hall = sim.Map.FireHalls[i];
                Vector2 min = hall.Min.ToUnity(), size = hall.Max.ToUnity() - min;
                Vector2 way = (hall.IsSideways ? Vector2.right : Vector2.up) * (hall.IsReversed ? -1f : 1f);
                Vector2 bellows = min + size * 0.5f - way * hall.Length * 0.5f;
                bool isLit = hall.Warning > 0f || hall.Front >= 0f;
                _vents[i].sprite = _art.Vent[isLit ? 1 : 0];
                _vents[i].transform.position = bellows + way * 1.6f;

                // The floor glows brighter and brighter before the fire comes, for as long as it is still ahead.
                float done = Mathf.Max(0f, hall.Front), left = hall.Length - done;
                _embers[i].enabled = isLit;
                Vector2 middle = bellows + way * (done + left * 0.5f);
                _embers[i].transform.position = middle;
                _embers[i].transform.localScale = hall.IsSideways ? new Vector3(left, size.y, 1f) : new Vector3(size.x, left, 1f);
                Color glow = Embers;
                glow.a = hall.Front >= 0f ? 0.3f : 0.06f + 0.24f * (1f - hall.Warning) + 0.05f * Mathf.Sin(sim.Time * 20f);
                _embers[i].color = glow;
                if (hall.Front < 0f) continue;

                float width = hall.IsSideways ? size.y : size.x;
                Vector2 across = new Vector2(way.y, way.x);
                Sprite[] frames = Fx.Flame;
                for (int row = 0; row < 3; row++)
                for (float at = 0.4f; at < width; at += 0.8f)
                {
                    float along = hall.Front - row * 0.7f;
                    if (along < 0f) continue;
                    if (flames == _flames.Count) _flames.Add(NewRenderer(null, "Flame"));
                    SpriteRenderer flame = _flames[flames++];
                    Vector2 foot = bellows + way * along + across * (at - width * 0.5f + (row % 2) * 0.35f) - new Vector2(0f, 0.3f);
                    flame.sprite = frames[(int)(sim.Time * FlamesPerSecond + at * 5f + row * 3) % (frames.Length - 1)];
                    flame.transform.position = foot;
                    flame.transform.localScale = Vector3.one * (row == 0 ? 2f : row == 1 ? 1.6f : 1.1f);
                    flame.sortingOrder = OrderFor(foot);
                }
            }

            Match(_flames, flames, null, "Flame", 0);
        }

        /// <summary>The water creeps over the stones of a path before it takes them.</summary>
        private void DrawTides(CombatSim sim)
        {
            int count = 0;
            if (sim.Map != null)
                foreach (Causeway causeway in sim.Map.Causeways)
                {
                    if (!causeway.IsSinking || causeway.IsGone) continue;
                    foreach (System.Numerics.Vector2 stone in sim.Map.StonesOf(causeway))
                    {
                        if (count == _tides.Count) _tides.Add(NewRenderer(_art.Square, "Tide", FloorOrder + 3));
                        SpriteRenderer tide = _tides[count++];
                        tide.transform.position = stone.ToUnity();
                        Color color = Rising;
                        // Small waves run along the path.
                        color.a = 0.5f + 0.18f * Mathf.Sin(sim.Time * 3f + stone.X * 0.9f + stone.Y * 0.6f);
                        tide.color = color;
                    }
                }

            Match(_tides, count, _art.Square, "Tide", FloorOrder + 3);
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
                    Fill(Fx.Burst(Element.Fire), position, simEvent.Radius, 6, 0.5f, 0.1f);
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
                    return false;
            }
        }
    }
}
