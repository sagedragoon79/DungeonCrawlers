using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What omens and the cards of patron gods do in a fight.
    public sealed partial class CombatView
    {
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
