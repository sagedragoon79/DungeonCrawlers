using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The five dungeons to choose from.
    public sealed partial class Menus
    {
        private readonly Card[] _dungeonCards = new Card[Dungeon.All.Count];
        private GameObject _dungeonScreen;
        private Text _dungeonGold;
        private Text _dungeonNews;

        /// <summary>Goes straight to the party and the depth.</summary>
        public void OpenGate() => Show(_gateScreen, _start);

        private void OpenDungeons() => Show(_dungeonScreen, _dungeonCards[(int)_profile.ChosenDungeon.Kind].Button);

        private void BuildDungeonScreen()
        {
            _dungeonScreen = Room("Dungeon screen", "Choose a dungeon");
            _dungeonGold = AddHeader(_dungeonScreen);
            var size = new Vector2(232f, 432f);
            for (int i = 0; i < _dungeonCards.Length; i++)
            {
                Dungeon dungeon = Dungeon.All[i];
                Card card = _dungeonCards[i] = AddCard(_dungeonScreen.transform, 0f, size, 20, () => PickDungeon(dungeon));
                UiKit.Place((RectTransform)card.Button.transform, Top, new Vector2((i - 2) * 244f, -118f), size);
                WithTip(card.Button, () => TellDungeon(dungeon));
                card.Title.fontSize = 25;
                card.Title.text = dungeon.Name;
            }

            _dungeonNews = _kit.Label(_dungeonScreen.transform, 22, TextAnchor.MiddleCenter);
            _dungeonNews.color = UiKit.Muted;
            UiKit.Place(_dungeonNews.rectTransform, Bottom, new Vector2(0f, 72f), new Vector2(1160f, 60f));
        }

        private void PickDungeon(Dungeon dungeon)
        {
            if (!_profile.IsOpen(dungeon)) return;
            _profile.ChooseDungeon(dungeon);
            ProfileChanged?.Invoke();
            PartyChanged?.Invoke();
            Show(_gateScreen, _start);
        }

        private void RefreshDungeons()
        {
            _dungeonGold.text = GoldText;
            for (int i = 0; i < _dungeonCards.Length; i++)
            {
                Dungeon dungeon = Dungeon.All[i];
                Card card = _dungeonCards[i];
                bool isOpen = _profile.IsOpen(dungeon);
                card.Button.interactable = isOpen;
                card.Portrait.sprite = isOpen ? _kit.Art.Bosses[(int)dungeon.Bosses[0].Type][0] : _kit.Art.Padlock;
                card.Subtitle.text = isOpen ? $"Depth {_profile.DeepestIn(dungeon)} is open" : "Locked";
                card.Subtitle.color = isOpen ? UiKit.Gold : UiKit.Muted;
                card.Body.text = isOpen ? $"{dungeon.Hint}\n\n{Facts(dungeon)}" : "Nobody has found the way in yet.";
            }

            _dungeonNews.text = _profile.NextLocked is Dungeon locked
                ? WayInto(locked)
                : "The same depth is equally hard in every dungeon, and pays the same.";
        }

        /// <param name="locked">The next one to open.</param>
        private string WayInto(Dungeon locked) =>
            $"Beat depth {Depths.OpensNext} of {InSentence(_profile.NewestDungeon)} to find the way into {InSentence(locked)}.";

        private static string Facts(Dungeon dungeon)
        {
            string facts = $"<color=#8b9bb4>Bosses</color>\n{string.Join("\n", dungeon.Bosses.Select(b => b.Name))}\n\n" +
                $"<color=#8b9bb4>Weapons:</color> {dungeon.Element}";
            return dungeon.Weak.Count == 0 ? facts : $"{facts}\n<color=#8b9bb4>Weak:</color>{(dungeon.Weak.Count > 1 ? "\n" : " ")}{string.Join(", ", dungeon.Weak)}";
        }

        /// <summary>"The Crypt" in the middle of a sentence.</summary>
        private static string InSentence(Dungeon dungeon) => dungeon.Name.StartsWith("The ") ? "the " + dungeon.Name.Substring(4) : "the " + dungeon.Name;
    }
}
