using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The party kicks up dust while it scoots.
    public sealed partial class CombatView
    {
        private const float ScootDustSeconds = 0.07f;

        /// <summary>From the middle of a hero down to the feet.</summary>
        private static readonly Vector2 ToFeet = new Vector2(0f, -0.3f);

        private float _nextScootDust;

        private void AddScoot(CombatSim sim, Vector2 direction)
        {
            foreach (Hero hero in sim.Heroes)
            {
                if (hero.IsDown) continue;
                Vector2 feet = hero.Position.ToUnity() + ToFeet;
                Play(Fx.Burst(Element.Dust), feet - direction * 0.3f, 0.4f, velocity: direction * -1f, order: DustOrder);
            }
        }

        private void DrawScoot(CombatSim sim)
        {
            if (!sim.IsScooting || _time < _nextScootDust) return;
            _nextScootDust = _time + ScootDustSeconds;
            foreach (Hero hero in sim.Heroes)
            {
                Vector2 step = (hero.Position - hero.PreviousPosition).ToUnity();
                // Someone held up by a wall raises none.
                if (hero.IsDown || step.magnitude < sim.Config.PartySpeed * CombatSim.StepSeconds * 0.5f) continue;
                Vector2 way = step.normalized;
                Vector2 side = Vector2.Perpendicular(way) * UnityEngine.Random.Range(-0.2f, 0.2f);
                Play(Fx.Puff(Element.Dust), hero.Position.ToUnity() + ToFeet - way * 0.3f + side, 0.4f, velocity: way * -1.2f, order: DustOrder, isMinor: true);
            }
        }
    }
}
