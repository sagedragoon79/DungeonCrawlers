using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // News about goblins, souls, the vault, the torch and a dungeon that wakes up.
    public sealed partial class Hud
    {
        /// <returns>False if the event is about something else.</returns>
        private bool ReadSurpriseEvent(CombatSim sim, in SimEvent simEvent)
        {
            switch (simEvent.Type)
            {
                case SimEventType.SurpriseStarted:
                    var kind = (SurpriseKind)simEvent.Subject;
                    ShowSurprise(kind, SurpriseInfo.Announce(kind));
                    return true;
                case SimEventType.GoblinGrabbed:
                    ShowSurprise(SurpriseKind.TreasureGoblin, simEvent.Subject == 1 ? "It has your chest! After it!" : "Too late! It runs with only its own coins.");
                    return true;
                case SimEventType.GoblinCaught:
                    ShowSurprise(SurpriseKind.TreasureGoblin, "You caught the goblin!");
                    return true;
                case SimEventType.GoblinEscaped:
                    ShowSurprise(SurpriseKind.TreasureGoblin, simEvent.Subject == 1 ? "The goblin got away with your chest." : "The goblin got away.");
                    return true;
                case SimEventType.SoulFreed:
                    if (simEvent.Subject % sim.Config.SoulsPerBoost != 0) return true;
                    Call("The souls thank you", SurpriseKind.RestlessSouls, sim);
                    return true;
                case SimEventType.WallTooSolid:
                    ShowSurprise(SurpriseKind.CrackedWall, "Too solid! Nobody here can break this wall.");
                    return true;
                case SimEventType.WallHelped:
                    ShowNews(simEvent.Subject, DescribeWork(sim.Heroes[simEvent.Subject]));
                    return true;
                case SimEventType.WallBroken:
                    ShowSurprise(SurpriseKind.CrackedWall, "A vault! Take the treasure and get out!");
                    return true;
                case SimEventType.TorchPassed:
                    ShowNews(simEvent.Subject, "Takes the torch");
                    return true;
                case SimEventType.TorchLit:
                    Call("The torch burns bright", SurpriseKind.LightsOut, sim);
                    return true;
                case SimEventType.DungeonWoke:
                    ShowSurprise(SurpriseKind.WakingDungeon, simEvent.Subject == 1 ? "The dungeon sends a champion with treasure!" : "The dungeon sends champions with treasure!");
                    return true;
                default:
                    return false;
            }
        }

        private static string DescribeWork(Hero hero)
        {
            switch (hero.Stats.ChestHelp)
            {
                case ChestHelp.Smash: return "Smash!";
                case ChestHelp.Pry: return "Prying stones";
                default: return "Breaking through";
            }
        }

        private void ShowSurprise(SurpriseKind kind, string text) =>
            ShowBanner(SurpriseInfo.IconOf(kind, _kit.Art), SurpriseInfo.ColorOf(kind), text);

        private void Call(string text, SurpriseKind kind, CombatSim sim)
        {
            _pickupCallout.Label.color = SurpriseInfo.ColorOf(kind);
            Show(_pickupCallout, text, sim.PartyPosition.ToUnity() + Vector2.up);
        }

        /// <summary>The bar of the boss, until there is one.</summary>
        private void DrawSurpriseBar(CombatSim sim)
        {
            (string text, float filled, Color color) = SurpriseInfo.Status(sim);
            _bossBar.SetActive(text != null);
            // Darkened, so the white name above stays the brightest part.
            if (text != null) ShowBossBar(text, filled, Color.Lerp(color, Color.black, 0.2f));
        }
    }
}
