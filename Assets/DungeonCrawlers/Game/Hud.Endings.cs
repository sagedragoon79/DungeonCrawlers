using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The boss bar, which turns into the clock of the escape, and news about the hoard and the next floor.
    public sealed partial class Hud
    {
        /// <summary>How long the bar says what is going wrong before it says what to do about it.</summary>
        private const float DangerSeconds = 6f;

        private static readonly Color BossRed = new Color(0.9f, 0.25f, 0.25f);
        private static readonly Color WardenGreen = new Color(0.3f, 0.7f, 0.3f);

        /// <returns>False if the event is about something else.</returns>
        private bool ReadEndingEvent(CombatSim sim, in SimEvent simEvent)
        {
            string text;
            if (simEvent.Type == SimEventType.BossChanged)
            {
                ShowBanner(_kit.Art.Bosses[(int)sim.Config.Dungeon.Kind][0], BossRed, BossInfo.DescribeChange(sim.Config.Dungeon),
                    BossInfo.FaceHeight(sim.Config.Dungeon));
                return true;
            }

            if (simEvent.Type == SimEventType.RuneFound)
            {
                Rune rune = Rune.All[simEvent.Subject];
                int more = rune == Rune.OfGravewarden ? 0 : sim.Config.RuneStones - 1;
                ShowBanner(_kit.Art.Runes[simEvent.Subject], EquipmentInfo.ColorOf(rune.Kind),
                    more == 0 ? $"You found a {rune.Name}!" : $"You found a {rune.Name} and {more} more!");
                return true;
            }

            if (simEvent.Type == SimEventType.HoardTaken) text = $"+{sim.Config.HoardGold * sim.Config.GoldScale:N0} gold in the sack";
            else if (simEvent.Type == SimEventType.WardenBeaten) text = $"+{sim.Config.WardenGold * sim.Config.GoldScale:N0} gold in the sack";
            else return false;
            _pickupCallout.Label.color = UiKit.Gold;
            // Away from the gate, so the news does not run across the pointer to it.
            float side = sim.GatePosition.Y >= sim.PartyPosition.Y ? -3.2f : 1f;
            Show(_pickupCallout, text, sim.PartyPosition.ToUnity() + new Vector2(0f, side));
            return true;
        }

        /// <summary>Call when the party has gone down through a gate.</summary>
        public void EnterFloor(CombatSim sim)
        {
            ShowBanner(_kit.Art.GateIcon, UiKit.Gold, $"Floor {sim.Floor}: {sim.Config.Dungeon.Name}. {sim.Config.Dungeon.BossName} waits.");
            _nextTextUpdate = 0f;
        }

        private void DrawBossBar(CombatSim sim)
        {
            if (sim.BossHealth < 0f)
            {
                DrawSurpriseBar(sim);
                return;
            }

            _bossBar.SetActive(true);
            if (!sim.IsEscaping)
            {
                ShowBossBar(BossInfo.Title(sim), sim.BossHealth, sim.LanternCount > 0 ? BossInfo.Shielded : BossRed);
                return;
            }

            if (sim.WardenBeaten) ShowBossBar("The Gravewarden is beaten!", 0f, WardenGreen);
            else if (sim.WardenCame) ShowBossBar(sim.Config.WardenTouchKills ? "The Gravewarden comes. Its touch kills!" : "The Gravewarden hunts you!", WardenHealth(sim), WardenGreen);
            else
            {
                bool isNew = sim.EscapeTime > sim.Config.EscapeSeconds - DangerSeconds;
                ShowBossBar(isNew ? DescribeDanger(sim.Config.EscapeDanger) : "Reach the gate!",
                    sim.EscapeTime / sim.Config.EscapeSeconds, UiKit.Gold);
            }
        }

        private void ShowBossBar(string title, float filled, Color color)
        {
            // Setting the same text again costs nothing.
            _bossName.text = title;
            _bossFill.localScale = new Vector3(Mathf.Clamp01(filled), 1f, 1f);
            _bossFillImage.color = color;
        }

        private static float WardenHealth(CombatSim sim)
        {
            foreach (Enemy enemy in sim.Enemies)
                if (enemy.Type == EnemyType.Gravewarden) return enemy.Health / enemy.MaxHealth;
            return 0f;
        }

        private static string SackText(CombatSim sim)
        {
            string text = sim.Sack > 0f ? $"Sack {sim.Sack:N0} gold   " : "";
            return sim.IsEscaping && !sim.WardenCame ? $"{Mathf.CeilToInt(sim.EscapeTime)} seconds   {text}" : text;
        }

        private static string DescribeDanger(EscapeDanger danger)
        {
            switch (danger)
            {
                case EscapeDanger.FallingStones: return "The ceiling is coming down! Get out!";
                case EscapeDanger.Hatching: return "The eggs are hatching! Get out!";
                case EscapeDanger.Cracks: return "The floor is cracking open! Get out!";
                case EscapeDanger.Flood: return "The marsh is rising! Get out!";
                default: return "The Lich's last curse! Get out!";
            }
        }
    }
}
