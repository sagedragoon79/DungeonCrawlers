using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What omens and the cards of patron gods do in a fight.
    public sealed partial class CombatView
    {
        /// <summary>Where a star is when its circle appears, seen from where it lands.</summary>
        private static readonly Vector2 StarStart = new Vector2(2.5f, 6f);

        /// <summary>From the top of the screen to a star that would start above it.</summary>
        private const float StarMargin = 0.7f;

        private readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();

        /// <summary>Every star reaches its circle at the moment it hurts.</summary>
        private void DrawStars(CombatSim sim)
        {
            int count = 0;
            foreach (Hazard hazard in sim.Hazards)
            {
                if (!hazard.IsStar || hazard.Warning <= 0f) continue;
                if (count == _stars.Count) _stars.Add(NewRenderer(_art.FallingStar, "Falling star", EffectOrder + 1));
                Vector2 target = hazard.Position.ToUnity();
                // A star that falls close to the top edge gets a shorter way, so it can be seen from the beginning.
                float room = _party.y + _view.yMax - StarMargin - target.y;
                Vector2 start = StarStart * Mathf.Clamp(room / StarStart.y, 0.25f, 1f);
                _stars[count++].transform.position = target + start * (hazard.Warning / hazard.WarningSeconds);
            }

            Match(_stars, count, _art.FallingStar, "Falling star", EffectOrder + 1);
        }

        /// <returns>False if the event is about something else.</returns>
        private bool ReadRuleEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            Color color;
            switch (simEvent.Type)
            {
                case SimEventType.RuleStruck:
                    RunRule rule = RunRule.All[simEvent.Subject];
                    if (rule == RunRule.FallingStars)
                    {
                        color = Color.Lerp(UiKit.Gold, Color.white, 0.4f);
                        AddEffect(_art.Ring, position, 0f, color, 0.35f, simEvent.Radius * 0.3f, simEvent.Radius);
                        color.a = 0.7f;
                        AddEffect(_art.Circle, position, 0f, color, 0.2f, simEvent.Radius * 0.7f, simEvent.Radius * 0.2f);
                    }
                    else AddEffect(_art.Ring, position, 0f, new Color(1f, 0.3f, 0.35f, 0.5f), 0.45f, 0.5f, simEvent.Radius);

                    return true;
                case SimEventType.PatronHelped:
                    PatronCard card = PatronCard.All[simEvent.Subject];
                    color = RuleInfo.ColorOf(card.Patron);
                    if (card.Kind == PatronCardKind.SmokeAndMirrors)
                    {
                        color = new Color(0.8f, 0.85f, 0.95f, 0.45f);
                        AddEffect(_art.Circle, position, 0f, color, 0.3f, 0.2f, simEvent.Radius);
                    }
                    else AddEffect(_art.Ring, position, 0f, color, 0.4f, 0.4f, simEvent.Radius);

                    return true;
                case SimEventType.DeathCheated:
                    color = RuleInfo.ColorOf(RunRule.Grave);
                    AddEffect(_art.Ring, position, 0f, color, 0.7f, 0.2f, simEvent.Radius);
                    color.a = 0.6f;
                    AddEffect(_art.Circle, position, 0f, color, 0.5f, 0.3f, simEvent.Radius * 0.6f);
                    return true;
                default:
                    return false;
            }
        }
    }
}
