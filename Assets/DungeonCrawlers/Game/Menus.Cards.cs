using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // How upgrade and shrine cards are dealt, which of them stands out, and the button that swaps them for others.
    public sealed partial class Menus
    {
        private Button _reroll;
        private Text _rerollLabel;

        /// <summary>What the focus went to last because a pointer was on it.</summary>
        private GameObject _followed;
        private bool _usedGamepad;

        /// <summary>The card or button under the mouse or a finger, or null. Only the screen with the cards uses it.</summary>
        public GameObject PointedAt { get; set; }

        /// <summary>Whether the player's last move was on a gamepad. Then a card stands out without anyone pointing at it.</summary>
        public bool UsesGamepad { get; set; }

        /// <summary>The upgrade or shrine cards on offer, from left to right.</summary>
        public CardMotion[] DealtCards => _upgrades.Where(c => c.Button.gameObject.activeSelf).Select(c => c.Motion).ToArray();

        /// <summary>Where the re-roll button is, in pixels of the screen.</summary>
        public Vector2 MiddleOfReroll => _reroll.transform.TransformPoint(((RectTransform)_reroll.transform).rect.center);

        public bool IsRerollFocused => EventSystem.current.currentSelectedGameObject == _reroll.gameObject;

        /// <summary>Opens the screen with the cards on offer, which come in one after the other.</summary>
        private void DealCards()
        {
            float startX = ((RectTransform)transform).rect.width * 0.5f + Overhang;
            int dealt = 0;
            foreach (Card card in _upgrades)
            {
                if (card.Button.gameObject.activeSelf) card.Motion.Deal(dealt++, startX);
                else card.Motion.Hide();
            }

            // All of them can be seen before one can be chosen.
            Open(_upgradeScreen, _upgrades[0].Button, Mathf.Max(GuardSeconds, CardMotion.SecondsFor(dealt)));
        }

        /// <summary>Keeps the focus where the player is pointing, so that never two things look chosen.</summary>
        private void FocusPointed()
        {
            bool tookPointer = _usedGamepad && !UsesGamepad;
            _usedGamepad = UsesGamepad;
            GameObject pointed = PointedAt != null && PointedAt.GetComponent<Button>().interactable ? PointedAt : null;
            EventSystem events = EventSystem.current;
            // A pointer that only rests somewhere doesn't take the focus back from a gamepad or the keyboard.
            if (!UsesGamepad && (tookPointer || pointed != _followed)
                && (tookPointer || pointed != null || events.currentSelectedGameObject == _followed)) events.SetSelectedGameObject(pointed);
            _followed = pointed;
        }

        private void AddRerollButton()
        {
            _reroll = TextButton(_upgradeScreen.transform, "", new Vector2(0f, 36f), 380f, () =>
            {
                PlaySound(SoundKind.Buy);
                RerollClicked?.Invoke();
            });
            _rerollLabel = _reroll.GetComponentInChildren<Text>();
            _reroll.gameObject.AddComponent<FocusOnPoint>().Menus = this;
        }

        private void RefreshReroll(CombatSim sim)
        {
            _reroll.gameObject.SetActive(true);
            _reroll.interactable = sim.CanReroll;
            UiKit.Dress(_reroll, sim.CanReroll ? _kit.Ui.Button : _kit.Ui.Tab);
            _rerollLabel.color = sim.CanReroll ? Color.white : UiKit.Muted;
            _rerollLabel.text = sim.RerollsLeft == 0 ? "No re-rolls left\n<size=20>More at the next level</size>"
                : sim.CanReroll ? $"Re-roll for {Mathf.RoundToInt(sim.RerollCost):N0} gold\n<size=20>{sim.RerollsLeft} left for this level</size>"
                : "Re-roll\n<size=20>Not enough gold</size>";
        }
    }
}
