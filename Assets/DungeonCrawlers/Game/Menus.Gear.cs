using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The first page of the blacksmith: what a hero wears, the bag of the party, and the smith's work on items.
    public sealed partial class Menus
    {
        private const int BagRows = 4;
        private const int BonusButtons = 3;

        // The hero stands in the middle, with a square for every place around them. The bag takes the place of all that once a
        // square is pressed, so everything stays big enough for a thumb on a phone.
        private const float DollWidth = 330f;
        private const float DollTop = -224f;
        private const float SquareSize = 82f;
        private const float SquareStep = 87.5f;
        private const float RowStep = 91f;
        private const float ItemWidth = SmithWidth - DollWidth - 8f;

        /// <summary>The columns beside the hero, from top to bottom. What is in the hands goes below the hero.</summary>
        private static readonly ItemSlot[] LeftSlots = { ItemSlot.Helm, ItemSlot.Neck, ItemSlot.Chest, ItemSlot.Gloves, ItemSlot.Legs };
        private static readonly ItemSlot[] RightSlots = { ItemSlot.Back, ItemSlot.Belt, ItemSlot.Boots, ItemSlot.Charm, ItemSlot.SecondCharm };

        private static readonly ItemSlot[] Slots = (ItemSlot[])Enum.GetValues(typeof(ItemSlot));

        /// <summary>An item as a button: its picture, its name in the colour of its rarity, and a word about it.</summary>
        private sealed class ItemButton
        {
            public Button Button;
            public Image Frame;
            public Image Icon;
            public Text Name;
            public Text Mark;
            public Image Dot;
        }

        /// <summary>A place on the hero: the picture of what they wear there, on a ground in the colour of its rarity.</summary>
        private sealed class WornSquare
        {
            public Button Button;
            public Image Frame;
            public Image Ground;
            public Image Icon;
            public Text Empty;
            public Image Dot;
        }

        private readonly WornSquare[] _worn = new WornSquare[Slots.Length];
        private readonly ItemButton[] _bag = new ItemButton[BagRows];
        private readonly Button[] _bonuses = new Button[BonusButtons];
        private readonly Text[] _bonusLabels = new Text[BonusButtons];
        private PixelFrame _itemPanel;
        private GameObject _dollSide;
        private GameObject _bagSide;
        private bool _showsBag;
        private Button _bagBack;
        private Text _bagEmpty;
        private Button _bagMore;
        private Image _doll;
        private Image _itemIcon;
        private Text _itemName;
        private Text _itemKind;
        private Text _itemMain;
        private Text _itemPower;
        private Button _wear;
        private Button _sell;
        private Button _disenchant;
        private Button _reforge;
        private Button _reroll;
        private Button _lock;
        private Button _leaning;
        private Button _outfit;
        private Button _dressHero;
        private Button _wearBest;
        private Button _tidyUp;
        private Button _sellRest;
        private Button _disenchantRest;
        private Button _mystery;

        private ItemSlot _itemSlot;
        private int _bagPage;

        /// <summary>The item on the right, or null for the one the hero wears.</summary>
        private Item _item;

        /// <summary>The random bonus the smith would change, or -1.</summary>
        private int _bonus = -1;

        /// <summary>What a second press on the same button would sell or disenchant.</summary>
        private object _selling;

        private void BuildGearPage(Transform body)
        {
            _dollSide = AddSide(body, "Hero side");
            _bagSide = AddSide(body, "Bag side");
            Transform doll = _dollSide.transform, bag = _bagSide.transform;
            for (int i = 0; i < LeftSlots.Length; i++)
            {
                AddSquare(doll, LeftSlots[i], 0f, i);
                AddSquare(doll, RightSlots[i], DollWidth - SquareSize, i);
            }

            const float middle = DollWidth / 2f, between = DollWidth - 2f * SquareSize - 12f;
            AddSquare(doll, ItemSlot.Weapon, middle - SquareSize - 1f, 4);
            AddSquare(doll, ItemSlot.Offhand, middle + 1f, 4);
            _doll = _kit.Portrait(doll, "Hero");
            UiKit.Place(_doll.rectTransform, TopLeft, new Vector2(SmithLeft + middle - 80f, DollTop - 84f), Vector2.one * 160f);
            _leaning = SmallButton(doll, TopLeft, "", new Vector2(SmithLeft + SquareSize + 6f, DollTop - 1f), new Vector2(between, 78f), () =>
            {
                Profile.ChangeLeaning(_chosen);
                Work(true);
            });
            _leaning.GetComponentInChildren<Text>().fontSize = 18;
            _outfit = SmallButton(doll, TopLeft, "", new Vector2(SmithLeft + SquareSize + 6f, DollTop - 3f * SquareStep - 1f), new Vector2(between, 78f), () =>
            {
                ForgetItem();
                Work(_profile.ChangeOutfit(_chosen, (Profile.OutfitNumber(_chosen) + 1) % Profile.OutfitCount));
            });
            _outfit.GetComponentInChildren<Text>().fontSize = 20;

            _bagBack = _kit.WithIcon(SmallButton(bag, TopLeft, "Back", new Vector2(SmithLeft, DollTop), new Vector2(DollWidth / 2f - 3f, 62f), CloseBag), "Back");
            _bagMore = SmallButton(bag, TopLeft, "", new Vector2(SmithLeft + DollWidth / 2f + 3f, DollTop), new Vector2(DollWidth / 2f - 3f, 62f), TurnBag);
            for (int i = 0; i < _bag.Length; i++)
            {
                int row = i;
                _bag[i] = AddItemButton(bag, new Vector2(SmithLeft, DollTop - 68f - i * RowStep), new Vector2(DollWidth, RowStep - 2f), () => ChooseRow(row));
            }

            _bagEmpty = _kit.Label(bag, 20, TextAnchor.UpperCenter, true);
            _bagEmpty.color = UiKit.Muted;
            UiKit.Place(_bagEmpty.rectTransform, TopLeft, new Vector2(SmithLeft + 10f, DollTop - 90f), new Vector2(DollWidth - 20f, 200f));

            _itemPanel = _kit.Frame(body, "Item", _kit.Ui.Panel);
            Transform panel = _itemPanel.transform;
            UiKit.Place(_itemPanel.rectTransform, TopLeft, new Vector2(SmithLeft + DollWidth + 8f, DollTop), new Vector2(ItemWidth, 433f));
            _itemName = ItemLine(panel, 22, -10f, 28f);
            _itemKind = ItemLine(panel, 17, -36f, 22f);
            _itemKind.color = UiKit.Muted;
            _itemMain = ItemLine(panel, 17, -59f, 86f);
            _itemMain.horizontalOverflow = HorizontalWrapMode.Wrap;
            _itemMain.rectTransform.sizeDelta -= new Vector2(70f, 0f);
            _itemIcon = _kit.Portrait(panel, "Picture");
            UiKit.Place(_itemIcon.rectTransform, TopRight, new Vector2(-16f, -66f), Vector2.one * 64f);
            const float half = (ItemWidth - 30f) / 2f;
            for (int i = 0; i < _bonuses.Length; i++)
            {
                int index = i;
                _bonuses[i] = SmallButton(panel, TopLeft, "", new Vector2(12f + i % 2 * (half + 6f), -150f - i / 2 * 54f), new Vector2(half, 52f), () => ChooseBonus(index));
                _bonusLabels[i] = _bonuses[i].GetComponentInChildren<Text>();
                _bonusLabels[i].fontSize = 16;
                _bonusLabels[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                _bonusLabels[i].rectTransform.offsetMin += new Vector2(10f, 0f);
                _bonusLabels[i].rectTransform.offsetMax -= new Vector2(10f, 0f);
            }

            // The fourth place is free, because no item has more than three bonuses.
            _lock = SmallButton(panel, TopLeft, "", new Vector2(18f + half, -204f), new Vector2(half, 52f), () =>
            {
                Item item = ShownItem;
                if (item == null) return;
                item.IsLocked = !item.IsLocked;
                Work(true);
            });
            _lock.GetComponentInChildren<Text>().fontSize = 16;

            _itemPower = ItemLine(panel, 17, -262f, 54f);
            _itemPower.horizontalOverflow = HorizontalWrapMode.Wrap;
            _wear = ItemAction(panel, 0, 0, 3, WearOrTakeOff);
            _sell = ItemAction(panel, 0, 1, 3, SellItem);
            _disenchant = ItemAction(panel, 0, 2, 3, DisenchantItem);
            // A set piece gives two things, which need the room.
            _disenchant.GetComponentInChildren<Text>().fontSize = 16;
            _reforge = ItemAction(panel, 1, 0, 2, () => Work(_profile.Reforge(ShownItem)));
            _reroll = ItemAction(panel, 1, 1, 2, () => Work(_profile.Reroll(ShownItem, _bonus, _chosen)));

            _dressHero = BottomAction(body, 0, () => Dress(_profile.WearBest(_chosen)));
            _wearBest = BottomAction(body, 1, () => Dress(_profile.WearBest()));
            _sellRest = BottomAction(body, 2, SellRest);
            _disenchantRest = BottomAction(body, 3, DisenchantRest);
            _mystery = BottomAction(body, 4, BuyMystery);
            _tidyUp = SmallButton(body, TopLeft, "", new Vector2(SmithLeft + SmithWidth - 190f, -104f), new Vector2(182f, 54f), () =>
            {
                _profile.TidiesUp = !_profile.TidiesUp;
                Try(true);
            });
            _tidyUp.GetComponentInChildren<Text>().fontSize = 16;
        }

        private Text ItemLine(Transform panel, int size, float y, float height)
        {
            Text label = _kit.Label(panel, size, TextAnchor.UpperLeft);
            UiKit.Place(label.rectTransform, TopLeft, new Vector2(16f, y), new Vector2(ItemWidth - 28f, height));
            return label;
        }

        /// <param name="count">How many buttons share the row.</param>
        private Button ItemAction(Transform panel, int row, int column, int count, Action onClick)
        {
            float width = (ItemWidth - 24f - 6f * (count - 1)) / count;
            Button button = SmallButton(panel, TopLeft, "", new Vector2(12f + column * (width + 6f), -319f - row * 54f), new Vector2(width, 52f), onClick);
            button.GetComponentInChildren<Text>().fontSize = 17;
            return button;
        }

        private Button BottomAction(Transform body, int index, Action onClick)
        {
            const float width = (SmithWidth - 24f) / 5f;
            Button button = SmallButton(body, TopLeft, "", new Vector2(SmithLeft + index * (width + 6f), -663f), new Vector2(width, 52f), onClick);
            button.GetComponentInChildren<Text>().fontSize = 16;
            return button;
        }

        private GameObject AddSide(Transform body, string name)
        {
            RectTransform side = _kit.Box(body, name, Color.clear).rectTransform;
            UiKit.Fill(side);
            return side.gameObject;
        }

        private void AddSquare(Transform body, ItemSlot slot, float x, int row)
        {
            Image frame = ChosenFrame(body, slot + " frame");
            UiKit.Place(frame.rectTransform, TopLeft, new Vector2(SmithLeft + x, DollTop - row * SquareStep), Vector2.one * SquareSize);
            Button button = _kit.MenuButton(frame.transform, Centre, Vector2.zero, Vector2.one * (SquareSize - 4f), () => ChooseSlot(slot));
            var square = new WornSquare
            {
                Button = button,
                Frame = frame,
                Ground = _kit.Box(button.transform, "Rarity", Color.clear),
                Icon = _kit.Portrait(button.transform, "Icon"),
                Empty = _kit.Label(button.transform, 17, TextAnchor.MiddleCenter, true),
                Dot = _kit.Badge(button.transform, TopRight, new Vector2(-3f, -3f))
            };
            UiKit.Place(square.Ground.rectTransform, Centre, Vector2.zero, Vector2.one * (SquareSize - 12f));
            UiKit.Place(square.Icon.rectTransform, Centre, Vector2.zero, Vector2.one * 64f);
            UiKit.Fill(square.Empty.rectTransform);
            square.Empty.color = UiKit.Muted;
            _worn[(int)slot] = square;
        }

        private ItemButton AddItemButton(Transform parent, Vector2 offset, Vector2 size, Action onClick)
        {
            Image frame = ChosenFrame(parent, "Item frame");
            UiKit.Place(frame.rectTransform, TopLeft, offset, size);
            Button button = _kit.MenuButton(frame.transform, Centre, Vector2.zero, size - new Vector2(6f, 6f), onClick);
            var item = new ItemButton
            {
                Button = button,
                Frame = frame,
                Icon = _kit.Portrait(button.transform, "Icon"),
                Name = _kit.Label(button.transform, 20, TextAnchor.MiddleLeft, true),
                Mark = _kit.Label(button.transform, 20, TextAnchor.MiddleRight),
                Dot = _kit.Badge(button.transform, TopRight, new Vector2(-8f, -8f))
            };
            var left = new Vector2(0f, 0.5f);
            UiKit.Place(item.Icon.rectTransform, left, new Vector2(8f, 2f), Vector2.one * 64f);
            UiKit.Place(item.Name.rectTransform, left, new Vector2(80f, 2f), new Vector2(size.x - 158f, size.y - 16f));
            UiKit.Place(item.Mark.rectTransform, new Vector2(1f, 0.5f), new Vector2(-18f, 2f), new Vector2(56f, 36f));
            return item;
        }

        // Choices

        /// <summary>Shows what the hero wears in one place, and what the bag has for it.</summary>
        public void ChooseSlot(ItemSlot slot)
        {
            _itemSlot = slot;
            _bagPage = 0;
            _showsBag = true;
            FocusOn(_bagBack);
            ShowItem(null);
        }

        /// <summary>Back to the hero with all the places.</summary>
        public void CloseBag()
        {
            _showsBag = false;
            FocusOn(_worn[(int)_itemSlot].Button);
            ShowItem(null);
        }

        /// <summary>Whether a gamepad stands on Back while the bag shows, and on the chosen place while the hero does.</summary>
        public bool IsGearFocused(bool showsBag) => _showsBag == showsBag &&
            EventSystem.current.currentSelectedGameObject == (showsBag ? _bagBack : _worn[(int)_itemSlot].Button).gameObject;

        /// <summary>What a gamepad had chosen has just disappeared.</summary>
        private void FocusOn(Button button)
        {
            EventSystem.current.SetSelectedGameObject(null);
            _firstButton = button;
        }

        private void ChooseRow(int row) => ShowItem(BagOf(_chosen, _itemSlot)[_bagPage * BagRows + row]);

        private void TurnBag()
        {
            _bagPage = (_bagPage + 1) * BagRows < BagOf(_chosen, _itemSlot).Length ? _bagPage + 1 : 0;
            _selling = null;
            RefreshTown();
        }

        private void ChooseBonus(int index)
        {
            _bonus = _bonus == index ? -1 : index;
            _selling = null;
            RefreshTown();
        }

        public void ShowItem(Item item)
        {
            _item = item;
            _bonus = -1;
            _selling = null;
            if (item != null) item.IsNew = false;
            RefreshTown();
        }

        /// <summary>Another hero or place was chosen.</summary>
        private void ForgetItem()
        {
            _item = null;
            _bonus = -1;
            _bagPage = 0;
            _selling = null;
        }

        private void WearOrTakeOff()
        {
            Item item = ShownItem;
            if (item == null) return;
            bool worked = _item == null ? _profile.TakeOff(_chosen, _itemSlot) : _profile.Wear(_chosen, item, _itemSlot);
            _item = _item == null ? item : null;
            Work(worked);
        }

        private void SellItem()
        {
            Item item = _item;
            if (item == null || item.Quality >= Rarity.Rare && !IsSure(item)) return;
            _item = null;
            _bonus = -1;
            Work(_profile.Sell(item));
        }

        private void DisenchantItem()
        {
            Item item = _item;
            if (item == null || item.Kind.IsUnique || item.Quality >= Rarity.Rare && !IsSure(_disenchant)) return;
            _item = null;
            _bonus = -1;
            Work(_profile.Disenchant(item));
        }

        private void Dress(int changes)
        {
            ForgetItem();
            Work(changes > 0);
        }

        private void SellRest()
        {
            if (_profile.Leftovers.Count == 0 || !IsSure(_sellRest)) return;
            ForgetItem();
            Work(_profile.SellLeftovers());
        }

        private void DisenchantRest()
        {
            if (_profile.Leftovers.Count == 0 || !IsSure(_disenchantRest)) return;
            ForgetItem();
            Work(_profile.DisenchantLeftovers());
        }

        private void BuyMystery()
        {
            Item item = _profile.BuyMystery(_chosen, _itemSlot);
            if (item == null) return;
            ForgetItem();
            item.IsNew = false;
            _item = item;
            Work(true);
        }

        /// <summary>Like <see cref="Try"/>, but shows even a failure, because an armed button has to calm down.</summary>
        private void Work(bool worked)
        {
            _selling = null;
            if (worked) Try(true);
            else RefreshTown();
        }

        /// <returns>False on the first press, which only asks.</returns>
        private bool IsSure(object what)
        {
            if (_selling == what) return true;
            _selling = what;
            RefreshTown();
            return false;
        }

        // Drawing

        private Item ShownItem => _item ?? _profile.WornBy(_chosen, _itemSlot);

        /// <summary>What a hero could wear in one place, the best first.</summary>
        private Item[] BagOf(HeroProgress hero, ItemSlot slot) =>
            _profile.Bag.Where(i => _profile.CanWear(hero, i) && i.Kind.Fits(slot, hero.Type)).OrderByDescending(i => Profile.WorthOf(hero, i, slot)).ToArray();

        private void RefreshGear()
        {
            // What belongs to a hero takes no room, but it can be spare as well.
            int bound = _profile.Bag.Count() - _profile.BagCount;
            _smith.Details.text = $"Bag: {_profile.BagCount} of {Profile.BagSize}{(bound == 0 ? "" : $", plus {bound} bound")}. Essence: {_profile.Essence:N0}.";
            // It may have been sold to make room.
            if (_item != null && !_profile.CanWear(_chosen, _item)) _item = null;
            _dollSide.SetActive(!_showsBag);
            _bagSide.SetActive(_showsBag);
            _doll.sprite = PortraitOf(_chosen);
            IReadOnlyList<ItemSlot> upgrades = _profile.UpgradesFor(_chosen);
            bool bothHands = _profile.WornBy(_chosen, ItemSlot.Weapon)?.Kind.IsTwoHanded == true;
            foreach (ItemSlot slot in Slots)
            {
                WornSquare square = _worn[(int)slot];
                Item worn = _profile.WornBy(_chosen, slot);
                // A two-handed weapon is in both hands, and only a shadow of it shows in the second.
                Item shown = worn ?? (slot == ItemSlot.Offhand && bothHands ? _profile.WornBy(_chosen, ItemSlot.Weapon) : null);
                square.Frame.color = slot == _itemSlot ? Color.white : Color.clear;
                square.Dot.enabled = upgrades.Contains(slot);
                square.Icon.enabled = shown != null;
                if (shown != null) square.Icon.sprite = _kit.Art.Items[shown.Base];
                square.Icon.color = worn == null ? new Color(1f, 1f, 1f, 0.25f) : Color.white;
                Color ground = worn == null ? Color.clear : ItemInfo.ColorOf(worn.Quality);
                ground.a *= worn?.Quality == Rarity.Common ? 0.1f : 0.32f;
                square.Ground.color = ground;
                square.Empty.text = shown == null ? ItemInfo.NameOf(slot) : "";
            }

            RefreshBag();
            RefreshItem();
            HeroRole? leaning = Profile.LeaningOf(_chosen);
            SetAction(_leaning, "Dress for:\n" + LeaningName(leaning), leaning == null ? Color.white : UiKit.Gold);
            int outfit = Profile.OutfitNumber(_chosen);
            SetAction(_outfit, $"Outfit\n{outfit + 1} of {Profile.OutfitCount}", outfit == 0 ? Color.white : UiKit.Gold);

            IReadOnlyList<Item> spare = _profile.Leftovers;
            int leftovers = spare.Count, price = _profile.MysteryPrice(_itemSlot), opensAt = ItemBase.FirstDepth(_itemSlot);
            bool canImprove = _profile.Party.Any(_profile.HasUpgrade);
            SetAction(_dressHero, "Dress\nthis hero", upgrades.Count > 0 ? UiKit.Gold : UiKit.Muted);
            SetAction(_wearBest, "Dress the\nwhole party", canImprove ? UiKit.Gold : UiKit.Muted);
            SetAction(_tidyUp, _profile.TidiesUp ? "Tidy up after runs:\ncommon, magic" : "Tidy up after runs:\noff", _profile.TidiesUp ? Done : Color.white);
            SetAction(_sellRest, leftovers == 0 ? "Nothing\nto sell"
                : _selling == (object)_sellRest ? $"Sell {leftovers}\nfor good?"
                : $"Sell {leftovers} spare\n{spare.Sum(Profile.SellPrice):N0} gold", leftovers == 0 ? UiKit.Muted : Color.white);
            SetAction(_disenchantRest, leftovers == 0 ? "Nothing to\ndisenchant"
                : _selling == (object)_disenchantRest ? $"Destroy {leftovers}\nfor good?"
                : $"Disenchant {leftovers}\n{spare.Sum(Profile.EssenceFrom):N0} essence", leftovers == 0 ? UiKit.Muted : Color.white);
            string place = ItemInfo.NameOf(_itemSlot).ToLowerInvariant();
            bool isOpen = opensAt <= _profile.SmithLevel;
            SetAction(_mystery, isOpen ? $"Mystery {place}\n{price:N0} gold" : $"Mystery {place}\nfrom depth {opensAt}",
                !isOpen ? UiKit.Muted : _profile.CanBuyMystery(_itemSlot) ? UiKit.Gold : CannotAfford);
        }

        private static string LeaningName(HeroRole? leaning) => leaning switch
        {
            HeroRole.Tank => "toughness",
            HeroRole.Damage => "damage",
            HeroRole.Support => "helping others",
            _ => "everything"
        };

        /// <summary>Tells which other outfits need an item.</summary>
        private string OutfitNote(Item item)
        {
            int[] others = Profile.OutfitsWith(_chosen, item).ToArray();
            return others.Length == 0 ? "" : others.Length == 1 ? $"Also in outfit {others[0]}" : $"Also in outfits {string.Join(" and ", others)}";
        }

        private void RefreshBag()
        {
            Item[] items = BagOf(_chosen, _itemSlot);
            int pages = Mathf.Max(1, (items.Length + BagRows - 1) / BagRows), opensAt = ItemBase.FirstDepth(_itemSlot);
            _bagPage = Mathf.Min(_bagPage, pages - 1);
            _bagEmpty.text = items.Length > 0 ? ""
                : opensAt > _profile.Data.DeepestDepth ? $"{ItemInfo.PluralOf(_itemSlot)} drop from depth {opensAt} on."
                : $"No {ItemInfo.PluralOf(_itemSlot).ToLowerInvariant()} for {Profile.NameOf(_chosen)} in the bag. Enemies, chests and bosses drop them.";
            _bagMore.gameObject.SetActive(pages > 1);
            _bagMore.GetComponentInChildren<Text>().text = $"More {_bagPage + 1}/{pages}";
            for (int i = 0; i < _bag.Length; i++)
            {
                int index = _bagPage * BagRows + i;
                _bag[i].Frame.gameObject.SetActive(index < items.Length);
                if (index >= items.Length) continue;
                Item item = items[index];
                float gain = _profile.GainFrom(_chosen, item, _itemSlot);
                _bag[i].Frame.color = item == _item ? Color.white : Color.clear;
                _bag[i].Dot.enabled = item.IsNew;
                _bag[i].Mark.text = ItemInfo.Compare(gain);
                _bag[i].Mark.color = gain >= 0.5f ? Done : gain <= -0.5f ? CannotAfford : UiKit.Muted;
                DrawItem(_bag[i], item);
            }
        }

        private void DrawItem(ItemButton button, Item item)
        {
            button.Icon.sprite = _kit.Art.Items[item.Base];
            button.Name.text = item.Name.Split(new[] { ", a" }, System.StringSplitOptions.None)[0];
            button.Name.color = ItemInfo.ColorOf(item.Quality);
        }

        private void RefreshItem()
        {
            Item item = ShownItem;
            bool isWorn = item != null && _item == null;
            foreach (Button button in new[] { _wear, _reforge, _reroll, _lock }) button.gameObject.SetActive(item != null);
            foreach (Button button in new[] { _sell, _disenchant }) button.gameObject.SetActive(item != null && !isWorn && !item.IsLocked);
            _itemKind.text = item == null ? "Pick one from the bag, or buy a mystery item." : ItemInfo.Describe(item) + (isWorn ? ", worn" : item.IsBound ? $", {Profile.NameOf(_chosen)}'s" : "");
            _itemIcon.enabled = item != null;
            if (item != null) _itemIcon.sprite = _kit.Art.Items[item.Base];
            _itemName.text = item == null ? $"No {ItemInfo.NameOf(_itemSlot).ToLowerInvariant()}" : item.Name;
            _itemName.color = item == null ? UiKit.Muted : ItemInfo.ColorOf(item.Quality);
            string[] lines = item == null ? Array.Empty<string>() : item.RawTexts.Append(OutfitNote(item)).Where(l => l != "").ToArray();
            _itemMain.text = string.Join("\n", lines);
            // A fifth line only fits when they move together.
            _itemMain.lineSpacing = lines.Length > 4 ? 0.88f : 1f;
            _itemPower.text = item?.LegendaryPower?.Description
                ?? (item?.Kind.IsUnique == true ? "It feels heavier near other rings." : item?.ItemSet == null ? "" : $"{item.ItemSet.Name}, {Profile.PiecesWorn(_chosen, item.ItemSet)} of {ItemSet.FullCount} worn{SetNote(item.ItemSet)}. The Sets page tells what it does.");
            _itemPower.color = ItemInfo.ColorOf(item?.Quality ?? Rarity.Common);
            if (item == null || _bonus >= item.Affixes.Count) _bonus = -1;
            for (int i = 0; i < _bonuses.Length; i++)
            {
                bool isThere = item != null && i < item.Affixes.Count;
                _bonuses[i].gameObject.SetActive(isThere);
                if (!isThere) continue;
                Rank bonus = item.Affixes[i];
                _bonusLabels[i].text = Affix.Find(bonus.Id)?.Describe(bonus.Value) ?? "Unknown";
                _bonusLabels[i].color = i == _bonus ? UiKit.Gold : Color.white;
            }

            if (item == null) return;
            SetAction(_lock, item.IsLocked ? "Locked: always kept" : "Lock", item.IsLocked ? UiKit.Gold : Color.white);
            SetAction(_wear, isWorn ? "Take off" : item.IsBound ? "Wear" : "Wear\nand bind", !isWorn && _profile.GainFrom(_chosen, item, _itemSlot) > 0f ? UiKit.Gold : Color.white);
            SetAction(_sell, _selling == (object)item ? "Sell for good?" : $"Sell\n{Profile.SellPrice(item):N0} gold", Color.white);
            SetAction(_disenchant, item.Kind.IsUnique ? "Can't be\ndisenchanted" : _selling == (object)_disenchant ? "Destroy\nfor good?" : $"Disenchant\n{Profile.EssenceFrom(item):N0} {(item.ItemSet == null ? "essence" : "ess., shard")}", item.Kind.IsUnique ? UiKit.Muted : Color.white);
            bool canGrow = !item.Kind.IsUnique && item.Level < _profile.SmithLevel;
            SetAction(_reforge, canGrow ? $"Reforge to level {_profile.SmithLevel}\n{_profile.ReforgePrice(item):N0} gold, {_profile.ReforgeEssence(item):N0} ess." : item.Kind.IsUnique ? "Never changes" : "Best level for now",
                !canGrow ? UiKit.Muted : _profile.CanReforge(item) ? UiKit.Gold : CannotAfford);
            _reroll.gameObject.SetActive(item.Affixes.Count > 0);
            SetAction(_reroll, _bonus < 0 ? "Press a bonus\nto change it" : $"Change this bonus\n{Profile.RerollPrice(item):N0} gold, {Profile.RerollEssence(item):N0} ess.",
                _bonus < 0 ? UiKit.Muted : _profile.CanReroll(item, _bonus) ? UiKit.Gold : CannotAfford);
        }

        /// <summary>Pieces for a prestige class the hero has given up do nothing together.</summary>
        private string SetNote(ItemSet set) => _profile.SetsOf(_chosen).Contains(set) ? "" : $", for a {set.Owner} only";

        private static void SetAction(Button button, string text, Color color)
        {
            Text label = button.GetComponentInChildren<Text>();
            label.text = text;
            label.color = color;
        }
    }
}
