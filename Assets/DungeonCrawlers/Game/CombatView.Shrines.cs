using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // Altars and idols. Their rings, bars and pointer are drawn together with those of the chests.
    public sealed partial class CombatView
    {
        private readonly List<SpriteRenderer> _shrines = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _shrineGlows = new List<SpriteRenderer>();

        /// <returns>False if the event has nothing to do with shrines.</returns>
        private bool ReadShrineEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.ShrineAppeared:
                    AddEffect(_art.Ring, position, 0f, ShrineInfo.ColorOf(sim.Shrines[simEvent.Subject].Kind), 1f, 0.3f, 3f);
                    return true;
                case SimEventType.ShrineHelped:
                    AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.5f, 1.6f, 0.5f);
                    return true;
                case SimEventType.ShrineCharged:
                    Color color = ShrineInfo.ColorOf(sim.Shrines[simEvent.Subject].Kind);
                    AddEffect(_art.Ring, position, 0f, color, 0.8f, 0.5f, simEvent.Radius * 2f);
                    Ray(position + new Vector2(0f, 4.5f), new Vector2(0f, -4.5f), Element.Light, 0.6f, tint: color);
                    Fill(Fx.Burst(Element.Light), position, simEvent.Radius, 5, 0.5f, 0.15f, tint: color);
                    Rise(Fx.Spark(Element.Light), position, 8, 0.9f, color, 1f);
                    return true;
                default:
                    return false;
            }
        }

        private void DrawShrines(CombatSim sim)
        {
            IReadOnlyList<Shrine> shrines = sim.Shrines;
            Match(_shrines, shrines.Count, null, "Shrine", 0);
            Match(_shrineGlows, shrines.Count, _art.Circle, "Shrine glow", GroundOrder + 1);
            for (int i = 0; i < shrines.Count; i++)
            {
                Shrine shrine = shrines[i];
                Vector2 position = shrine.Position.ToUnity();
                _shrines[i].sprite = SpriteOf(shrine);
                _shrines[i].transform.position = position;
                _shrines[i].sortingOrder = OrderFor(position);

                _shrineGlows[i].enabled = !shrine.IsOpen;
                Color glow = ShrineInfo.ColorOf(shrine.Kind);
                glow.a = 0.16f + 0.06f * Mathf.Sin(Time.time * 3f) + 0.2f * shrine.Progress;
                _shrineGlows[i].color = glow;
                _shrineGlows[i].transform.position = position;
                _shrineGlows[i].transform.localScale = Vector3.one * 1.1f;
            }
        }

        private Sprite SpriteOf(Shrine shrine) => shrine.Kind == ShrineKind.Altar
            ? shrine.IsOpen ? _art.SpentAltar : _art.Altar
            : shrine.IsOpen ? _art.SpentIdol : _art.Idol;
    }
}
