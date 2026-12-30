using System;
using System.Globalization;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The saves, between the main menu and the town. Each can be played or deleted.
    public sealed partial class Menus
    {
        private static readonly Vector2 SaveSize = new Vector2(360f, 400f);

        private sealed class SaveCard
        {
            public Button Button;
            public Text Title;
            public Text Details;
            public Text PlayedAt;

            /// <summary>In the middle of an empty slot.</summary>
            public Text NewGame;
            public readonly Image[] Party = new Image[CombatSim.PartySize];
            public readonly Text[] Levels = new Text[CombatSim.PartySize];
            public Button Delete;
        }

        private readonly SaveCard[] _saves = new SaveCard[ProfileStore.SlotCount];
        private SaveSlot[] _saveSlots;
        private GameObject _savesScreen;

        public event Action PlayClicked;

        /// <summary>The number of the slot to play.</summary>
        public event Action<int> SaveChosen;

        /// <summary>The number of the slot to empty. The player has already confirmed it.</summary>
        public event Action<int> SaveDeleted;

        public void ShowSaves(SaveSlot[] slots)
        {
            _saveSlots = slots;
            for (int i = 0; i < _saves.Length; i++) FillSave(_saves[i], slots[i]);
            OpenSaves(slots.OrderByDescending(s => s.PlayedAt).First());
        }

        /// <summary>Asks first, as if the button below the save was pressed.</summary>
        public void AskToDelete(int index)
        {
            SaveSlot slot = _saveSlots[index];
            Ask($"Delete save {slot.Number}?", "Its heroes, gold and items are gone for good.\nThe slot is then free for a new game.", "Delete",
                () => SaveDeleted?.Invoke(slot.Number), () => OpenSaves(slot));
        }

        private void OpenSaves(SaveSlot focused) => Open(_savesScreen, _saves[focused.Number - 1].Button, 0f);

        private void ChooseSave(int index)
        {
            if (!_saveSlots[index].IsDamaged) SaveChosen?.Invoke(_saveSlots[index].Number);
        }

        private void FillSave(SaveCard card, SaveSlot slot)
        {
            Profile profile = slot.Profile;
            card.Delete.gameObject.SetActive(!slot.IsEmpty);
            card.NewGame.text = slot.IsEmpty ? "New game" : slot.IsDamaged ? "Cannot be read" : "";
            card.NewGame.color = slot.IsEmpty ? UiKit.Gold : CannotAfford;
            card.PlayedAt.text = slot.IsEmpty ? "Empty" : "Played " + slot.PlayedAt.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
            card.Details.text = profile == null ? "" : $"Depth {profile.Data.DeepestDepth}, {Count(Dungeon.All.Count(profile.IsOpen), "dungeon")}\n" +
                $"{profile.HeroCount} of {Profile.HeroesInTheWorld} heroes\n<color=#ffd966>{profile.Gold:N0} gold</color>";
            for (int i = 0; i < CombatSim.PartySize; i++)
            {
                card.Party[i].enabled = profile != null;
                card.Levels[i].text = profile == null ? "" : profile.Party[i].Level.ToString();
                if (profile != null) card.Party[i].sprite = PortraitOf(profile.Party[i]);
            }
        }

        private static string Count(int number, string what) => $"{number} {what}{(number == 1 ? "" : "s")}";

        private void BuildSavesScreen()
        {
            _savesScreen = Room("Saves screen", "Choose a save");
            BackButton(_savesScreen, ShowMain);
            GameObject middle = Middle(_savesScreen);
            for (int i = 0; i < _saves.Length; i++)
            {
                int index = i;
                float x = (i - 1) * 384f;
                Button button = _kit.MenuButton(middle.transform, Top, new Vector2(x, -112f), SaveSize, () => ChooseSave(index), _kit.Ui.Card);
                var card = _saves[i] = new SaveCard
                {
                    Button = button,
                    Title = UiKit.Lift(_kit.Label(button.transform, 34, TextAnchor.UpperCenter)),
                    Details = _kit.Label(button.transform, 28, TextAnchor.UpperCenter),
                    PlayedAt = _kit.Label(button.transform, 22, TextAnchor.LowerCenter),
                    NewGame = UiKit.Lift(_kit.Label(button.transform, 34, TextAnchor.MiddleCenter))
                };
                card.Title.text = $"Save {i + 1}";
                card.PlayedAt.color = UiKit.Muted;
                float width = SaveSize.x - 36f;
                UiKit.Place(card.Title.rectTransform, Top, new Vector2(0f, -20f), new Vector2(width, 44f));
                UiKit.Place(card.Details.rectTransform, Top, new Vector2(0f, -206f), new Vector2(width, 120f));
                UiKit.Place(card.PlayedAt.rectTransform, Bottom, new Vector2(0f, 26f), new Vector2(width, 30f));
                UiKit.Fill(card.NewGame.rectTransform);
                for (int hero = 0; hero < CombatSim.PartySize; hero++)
                {
                    float place = (hero - 1.5f) * 78f;
                    card.Party[hero] = _kit.Portrait(button.transform, "Hero");
                    UiKit.Place(card.Party[hero].rectTransform, Top, new Vector2(place, -76f), Vector2.one * 72f);
                    card.Levels[hero] = _kit.Label(button.transform, 22, TextAnchor.UpperCenter);
                    card.Levels[hero].color = UiKit.Muted;
                    UiKit.Place(card.Levels[hero].rectTransform, Top, new Vector2(place, -152f), new Vector2(72f, 28f));
                }

                card.Delete = SmallButton(middle.transform, Top, "Delete", new Vector2(x, -540f), new Vector2(200f, 64f),
                    () => AskToDelete(index), _kit.Ui.Danger);
            }
        }
    }
}
