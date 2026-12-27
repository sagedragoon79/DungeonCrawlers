using System;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The choice at the gate: out with the hoard, or down for double or nothing.
    public sealed partial class Menus
    {
        private GameObject _exitScreen;
        private Card _leaveCard;
        private Card _deeperCard;

        public event Action LeaveDungeonClicked;
        public event Action GoDeeperClicked;

        public void ShowExit(CombatSim sim)
        {
            if (_open == _exitScreen) return;
            _leaveCard.Portrait.sprite = _kit.Art.Hoard;
            _leaveCard.Title.text = "Climb out";
            _leaveCard.Subtitle.text = "Win the run";
            _leaveCard.Body.text = sim.Sack >= 1f ? $"Bring home the sack with {sim.Sack:N0} gold." : "The sack is empty, but the party is alive.";

            _deeperCard.Button.interactable = sim.CanGoDeeper;
            _deeperCard.Portrait.sprite = _kit.Art.Gate;
            _deeperCard.Title.text = "Go deeper";
            if (sim.CanGoDeeper)
            {
                Dungeon next = sim.NextDungeon;
                _deeperCard.Subtitle.text = $"Floor {sim.Floor + 1}: {next.Name}";
                _deeperCard.Body.text = $"Beat {next.BossName} to double the sack and win another hoard. Fall, and the sack is lost.\n\n" +
                                        "Enemies are tougher. Upgrades stay, and the party rests on the stairs.";
            }
            else
            {
                _deeperCard.Subtitle.text = $"Floor {sim.Floor}";
                _deeperCard.Body.text = "The stairs end here. Nobody has ever been further down.";
            }

            // Starts on the safe choice, and long enough after the last step that a thumb is off the stick.
            Open(_exitScreen, _leaveCard.Button, GuardSeconds * 2f);
        }

        private void BuildExitScreen()
        {
            _exitScreen = Screen("Exit screen", 0.7f);
            Text title = Heading(_exitScreen, 40, -70f);
            title.color = UiKit.Gold;
            title.text = "The way out!";
            SmallButton(_exitScreen.transform, TopRight, "Pause", new Vector2(-20f, -24f), new Vector2(120f, 60f),
                () => PauseClicked?.Invoke());
            var size = new Vector2(420f, 430f);
            _leaveCard = AddCard(_exitScreen.transform, -225f, size, 26, () => LeaveDungeonClicked?.Invoke());
            _deeperCard = AddCard(_exitScreen.transform, 225f, size, 26, () => GoDeeperClicked?.Invoke());
        }

        /// <summary>What became of the bosses and their hoards, for the end of a run.</summary>
        private static string DescribeBosses(CombatSim sim, string opened)
        {
            string beaten = sim.BossesBeaten > 1 ? $"{sim.BossesBeaten} bosses are defeated." : $"{sim.FirstDungeon.BossName} is defeated.";
            return sim.Outcome != RunOutcome.Won && sim.Sack >= 1f ? $"{beaten} {opened}The sack with {sim.Sack:N0} gold is lost." : beaten + " " + opened;
        }
    }
}
