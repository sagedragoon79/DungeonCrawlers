using System;
using System.Collections;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // Deals the cards on screen again, and points at them with a mouse and a gamepad of its own.
    public sealed partial class DemoRun
    {
        /// <param name="label">"Sliding" is added to it for the picture of the slide.</param>
        /// <param name="pointedLabel">The picture of the card with the most words, while it stands out.</param>
        private IEnumerator CheckCards(string label, string pointedLabel)
        {
            string wrong = "";
            // Another window can take the focus halfway, so once more before it counts.
            for (int attempt = 1; attempt <= 2 && _game.Menus.IsOpen; attempt++)
            {
                if (attempt == 2) Debug.Log($"DEMO cards are tried again: {wrong}");
                wrong = "";
                yield return TryCards(label, pointedLabel, problem => wrong += (wrong == "" ? "" : ", ") + problem);
                if (wrong != "") continue;
                Debug.Log($"DEMO cards work ({label})");
                yield break;
            }

            Debug.LogError($"DEMO cards are wrong: {wrong} ({label})");
        }

        private IEnumerator TryCards(string label, string pointedLabel, Action<string> report)
        {
            Menus menus = _game.Menus;
            CardMotion[] cards = menus.DealtCards;
            if (cards.Length != 3 || cards.Any(c => !c.HasArrived))
            {
                report($"{cards.Count(c => c.HasArrived)} of {cards.Length} cards are at their places instead of three");
                yield break;
            }

            void Check(bool isRight, string problem)
            {
                if (!isRight) report(problem);
            }

            bool OnlyStandsOut(int index) => cards.All(c => c == cards[index] ? c.IsEnlarged : c.IsUsual);

            int picked = 0;
            void CountPick(int index) => picked++;
            Vector2[] middles = cards.Select(c => c.Middle).ToArray();
            var elsewhere = new Vector2(Screen.width * 0.5f, Screen.height * 0.99f);
            int wordiest = Array.IndexOf(cards, cards.OrderByDescending(c => c.GetComponentsInChildren<Text>().Sum(t => t.text.Length)).First());
            InputDevice[] real = SwitchToTestDevices();
            Gamepad pad = null;
            menus.UpgradeChosen += CountPick;
            try
            {
                // The mouse rests where the middle card is going to be.
                PointAt(middles[1]);
                yield return new WaitForSecondsRealtime(0.1f);
                yield return DealAgain(menus);
                var setOff = new float[cards.Length];
                bool isQuiet = true;
                float limit = Time.unscaledTime + 3f;
                while (!menus.TakesPresses && Time.unscaledTime < limit)
                {
                    for (int i = 0; i < cards.Length; i++)
                        if (setOff[i] == 0f && cards[i].Travelled > 0f) setOff[i] = Time.unscaledTime;
                    isQuiet &= cards.All(c => c.IsUsual);
                    yield return null;
                }

                Check(isQuiet, "one stands out too early");
                for (int i = 1; i < cards.Length; i++)
                    Check(Mathf.Abs(setOff[i] - setOff[i - 1] - CardMotion.SecondsApart) < 0.1f, $"card {i + 1} sets off {setOff[i] - setOff[i - 1]:0.00} seconds after the one before");
                Check(cards.All(c => c.HasArrived), "they don't end at their places");
                yield return new WaitForSecondsRealtime(0.3f);
                Check(OnlyStandsOut(1), "a resting mouse does not pick the card that slid under it");

                // A picture takes a moment, so it is not taken while the time is measured.
                yield return DealAgain(menus);
                while (cards[2].Travelled <= 0f) yield return null;
                PressAt(middles[1], true);
                yield return null;
                yield return null;
                PressAt(middles[1], false);
                yield return null;
                while (cards[2].Travelled < 0.4f) yield return null;
                yield return Capture(label + "Sliding");
                yield return new WaitForSecondsRealtime(1f);
                if (picked > 0)
                {
                    report("a press during the slide picks a card");
                    yield break;
                }

                PointAt(elsewhere);
                yield return new WaitForSecondsRealtime(0.3f);
                Check(cards.All(c => c.IsUsual), "a card stays large when the mouse leaves");
                PointAt(middles[0]);
                yield return new WaitForSecondsRealtime(0.3f);
                Check(OnlyStandsOut(0), "the first card does not stand out alone");
                PointAt(middles[2]);
                yield return new WaitForSecondsRealtime(0.3f);
                Check(OnlyStandsOut(2), "the last card does not stand out alone when the mouse moves there");
                PointAt(middles[wordiest]);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Capture(pointedLabel);
                yield return new WaitForSecondsRealtime(0.1f);

                pad = AddTestGamepad();
                yield return new WaitForSecondsRealtime(0.2f);
                // Unity forgets a resting mouse when a device is added, until it moves again. From then on it stays where it is.
                PointAt(middles[wordiest] + Vector2.one * 3f);
                yield return new WaitForSecondsRealtime(0.3f);
                Check(OnlyStandsOut(wordiest), "no card stands out under the mouse before the gamepad is used");
                int next = wordiest == 2 ? 1 : wordiest + 1;
                _story.Clear();
                yield return PressPad(pad, next > wordiest ? GamepadButton.DpadRight : GamepadButton.DpadLeft);
                bool padMoves = OnlyStandsOut(next);
                Check(padMoves, "a gamepad does not move to the next card, or the resting mouse takes it back");
                yield return DealAgain(menus);
                yield return new WaitForSecondsRealtime(CardMotion.SecondsFor(cards.Length) + 0.3f);
                Check(OnlyStandsOut(0), "a gamepad does not start on the first card");
                PointAt(elsewhere);
                yield return new WaitForSecondsRealtime(0.3f);
                Check(cards.All(c => c.IsUsual), "a card stays large when the mouse takes over from a gamepad");
                PointAt(middles[wordiest]);
                yield return new WaitForSecondsRealtime(0.3f);
                PointAt(menus.MiddleOfReroll);
                yield return new WaitForSecondsRealtime(0.3f);
                Check(cards.All(c => c.IsUsual), "a card stays large when the mouse moves below it");
                Check(picked == 0, "a card was picked");
                if (!padMoves) yield return TellStory(cards[0].GetComponent<Selectable>());
            }
            finally
            {
                menus.UpgradeChosen -= CountPick;
                if (pad != null) InputSystem.RemoveDevice(pad);
                SwitchBack(real);
            }
        }

        /// <summary>Spends all gold of the run on other cards, by clicking on the button.</summary>
        private IEnumerator CheckReroll(CombatSim sim)
        {
            Menus menus = _game.Menus;
            InputDevice[] real = SwitchToTestDevices();
            bool isFocused = true;
            float cost = sim.RerollCost, gold = sim.Gold;
            int count = sim.RerollsLeft, dealt = sim.CardsDealt;
            try
            {
                for (int i = 1; i <= count; i++)
                {
                    // The mouse goes there once and stays.
                    if (i == 1) PointAt(menus.MiddleOfReroll);
                    yield return new WaitForSecondsRealtime(CardMotion.SecondsFor(sim.Choices.Count) + 0.4f);
                    isFocused &= menus.IsRerollFocused && menus.DealtCards.All(c => c.IsUsual);
                    yield return Capture("Reroll" + i);
                    PressAt(menus.MiddleOfReroll, true);
                    yield return new WaitForSecondsRealtime(0.05f);
                    PressAt(menus.MiddleOfReroll, false);
                    yield return new WaitForSecondsRealtime(0.2f);
                }

                yield return new WaitForSecondsRealtime(1f);
                yield return Capture("RerollBroke");
            }
            finally
            {
                SwitchBack(real);
            }

            if (sim.CardsDealt == dealt + count && sim.Gold == 0f && sim.IsChoosing && isFocused) Debug.Log($"DEMO re-rolls work, {count} for {cost:0} gold each");
            else Debug.LogError($"DEMO re-rolls do not work: {sim.CardsDealt - dealt} of {count}, {gold:0} gold became {sim.Gold:0}" + (isFocused ? "" : ", and the button under the mouse is not the only one that stands out"));
        }

        /// <summary>The game opens the cards again in the next frame, because a choice is still to be made.</summary>
        private static IEnumerator DealAgain(Menus menus)
        {
            menus.Close();
            while (!menus.IsOpen) yield return null;
        }

        private static Gamepad AddTestGamepad()
        {
            InputSettings.BackgroundBehavior before = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var pad = InputSystem.AddDevice<Gamepad>("Demo gamepad");
            InputSystem.settings.backgroundBehavior = before;
            return pad;
        }

        private void PressAt(Vector2 position, bool isDown) =>
            InputSystem.QueueStateEvent(_testMouse, new MouseState { position = position }.WithButton(MouseButton.Left, isDown));
    }
}
