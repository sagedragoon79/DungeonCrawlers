using System;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The first page of the blacksmith: what a hero wears, the bag of the party, and the smith's work on items.
    public sealed partial class Menus
    {
        private const int BagRows = 6;
        private const int BonusButtons = 4;
        private const float BagWidth = 330f;
        private const float ItemWidth = SmithWidth - BagWidth - 8f;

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

        private readonly ItemButton[] _worn = new ItemButton[Slots.Length];
        private readonly ItemButton[] _bag = new ItemButton[BagRows];
        private readonly Button[] _bonuses = new Button[BonusButtons];
        private readonly Text[] _bonusLabels = new Text[BonusButtons];
        private Image _itemPanel;
        private Text _bagEmpty;
        private Text _itemName;
        private Text _itemKind;
        private Text _itemMain;
        private Text _itemPower;
        private Button _wear;
        private Button _sell;
        private Button _reforge;
        private Button _reroll;
        private Button _wearBest;
        private Button _sellRest;
        private Button _mystery;

        private ItemSlot _itemSlot;
        private int _bagPage;

        /// <summary>The item on the right, or null for the one the hero wears.</summary>
        private Item _item;

        /// <summary>The random bonus the smith would change, or -1.</summary>
        private int _bonus = -1;

        /// <summary>What a second press on the same button would sell.</summary>
        private object _selling;

        private void BuildGearPage(Transform body)
        {
            const float slotWidth = (SmithWidth - 12f) / 3f;
            for (int i = 0; i < _worn.Length; i++)
            {
                ItemSlot slot = Slots[i];
                _worn[i] = AddItemButton(body, new Vector2(SmithLeft + i * (slotWidth + 6f), -240f), new Vector2(slotWidth, 60f), () => ChooseSlot(slot));
            }

            for (int i = 0; i < _bag.Length; i++)
            {
                int row = i;
                _bag[i] = AddItemButton(body, new Vector2(SmithLeft, -306f - i * 59f), new Vector2(BagWidth, 56f), () => ChooseRow(row));
            }

            _bagEmpty = _kit.Label(body, 20, TextAnchor.UpperCenter, true);
            _bagEmpty.color = UiKit.Muted;
            UiKit.Place(_bagEmpty.rectTransform, TopLeft, new Vector2(SmithLeft + 20f, -380f), new Vector2(BagWidth - 40f, 160f));

            _itemPanel = _kit.Box(body, "Item", new Color(0.14f, 0.12f, 0.21f));
            Transform panel = _itemPanel.transform;
            UiKit.Place(_itemPanel.rectTransform, TopLeft, new Vector2(SmithLeft + BagWidth + 8f, -306f), new Vector2(ItemWidth, 351f));
            _itemName = ItemLine(panel, 22, -5f, 28f);
            _itemKind = ItemLine(panel, 17, -32f, 22f);
            _itemKind.color = UiKit.Muted;
            _itemMain = ItemLine(panel, 18, -54f, 46f);
            const float half = (ItemWidth - 22f) / 2f;
            for (int i = 0; i < _bonuses.Length; i++)
            {
                int index = i;
                _bonuses[i] = SmallButton(panel, TopLeft, "", new Vector2(8f + i % 2 * (half + 6f), -102f - i / 2 * 49f), new Vector2(half, 46f), () => ChooseBonus(index));
                _bonusLabels[i] = _bonuses[i].GetComponentInChildren<Text>();
                _bonusLabels[i].fontSize = 16;
                _bonusLabels[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            _itemPower = ItemLine(panel, 17, -201f, 44f);
            _itemPower.horizontalOverflow = HorizontalWrapMode.Wrap;
            _itemPower.color = ItemInfo.ColorOf(Rarity.Legendary);
            _wear = ItemAction(panel, 0, WearOrTakeOff);
            _sell = ItemAction(panel, 1, SellItem);
            _reforge = ItemAction(panel, 2, () => Work(_profile.Reforge(ShownItem)));
            _reroll = ItemAction(panel, 3, () => Work(_profile.Reroll(ShownItem, _bonus, _chosen)));

            _wearBest = BottomAction(body, 0, WearBest);
            _sellRest = BottomAction(body, 1, SellRest);
            _mystery = BottomAction(body, 2, BuyMystery);
        }

        private Text ItemLine(Transform panel, int size, float y, float height)
        {
            Text label = _kit.Label(panel, size, TextAnchor.UpperLeft);
            UiKit.Place(label.rectTransform, TopLeft, new Vector2(12f, y), new Vector2(ItemWidth - 20f, height));
            return label;
        }

        private Button ItemAction(Transform panel, int index, Action onClick)
        {
            const float half = (ItemWidth - 22f) / 2f;
            Button button = SmallButton(panel, TopLeft, "", new Vector2(8f + index % 2 * (half + 6f), -247f - index / 2 * 51f), new Vector2(half, 48f), onClick);
            button.GetComponentInChildren<Text>().fontSize = 18;
            return button;
        }

        private Button BottomAction(Transform body, int index, Action onClick)
        {
            const float width = (SmithWidth - 12f) / 3f;
            Button button = SmallButton(body, TopLeft, "", new Vector2(SmithLeft + index * (width + 6f), -663f), new Vector2(width, 52f), onClick);
            button.GetComponentInChildren<Text>().fontSize = 19;
            return button;
        }

        private ItemButton AddItemButton(Transform parent, Vector2 offset, Vector2 size, Action onClick)
        {
            Image frame = _kit.Box(parent, "Item frame", UiKit.Gold);
            UiKit.Place(frame.rectTransform, TopLeft, offset, size);
            Button button = _kit.MenuButton(frame.transform, Centre, Vector2.zero, size - new Vector2(6f, 6f), onClick);
            var item = new ItemButton
            {
                Button = button,
                Frame = frame,
                Icon = _kit.Portrait(button.transform, "Icon"),
                Name = _kit.Label(button.transform, 17, TextAnchor.MiddleLeft, true),
                Mark = _kit.Label(button.transform, 18, TextAnchor.MiddleRight),
                Dot = _kit.Box(button.transform, "News", UiKit.Gold, _kit.Art.Circle)
            };
            var left = new Vector2(0f, 0.5f);
            UiKit.Place(item.Icon.rectTransform, left, new Vector2(5f, 0f), Vector2.one * 42f);
            UiKit.Place(item.Name.rectTransform, left, new Vector2(54f, 0f), new Vector2(size.x - 128f, size.y - 8f));
            UiKit.Place(item.Mark.rectTransform, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(56f, 40f));
            UiKit.Place(item.Dot.rectTransform, TopRight, new Vector2(-4f, -4f), Vector2.one * 10f);
            return item;
        }

        // Choices

        /// <summary>Shows what the hero wears in one place, and what the bag has for it.</summary>
        public void ChooseSlot(ItemSlot slot)
        {
            _itemSlot = slot;
            _bagPage = 0;
            ShowItem(null);
        }

        private void ChooseRow(int row)
        {
            Item[] items = BagOf(_chosen, _itemSlot);
            int perPage = BagPerPage(items.Length);
            if (row == perPage)
            {
                _bagPage = (_bagPage + 1) * perPage < items.Length ? _bagPage + 1 : 0;
                _selling = null;
                RefreshTown();
            }
            else ShowItem(items[_bagPage * perPage + row]);
        }

        private void ChooseBonus(int index)
        {
            _bonus = _bonus == index ? -1 : index;
            _selling = null;
            RefreshTown();
        }

        private void ShowItem(Item item)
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
            bool worked = _item == null ? _profile.TakeOff(_chosen, item.Slot) : _profile.Wear(_chosen, item);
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

        private void WearBest()
        {
            ForgetItem();
            Work(_profile.WearBest() > 0);
        }

        private void SellRest()
        {
            if (_profile.Leftovers.Count == 0 || !IsSure(_sellRest)) return;
            ForgetItem();
            Work(_profile.SellLeftovers());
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
            _profile.Bag.Where(i => i.Slot == slot && i.Kind.IsFor(hero.Type)).OrderByDescending(i => i.WorthFor(hero.Type)).ToArray();

        private static int BagPerPage(int items) => items <= BagRows ? BagRows : BagRows - 1;

        private void RefreshGear()
        {
            _smith.Details.text = $"Green is better than what is worn, red is worse. Bag: {_profile.Bag.Count()} of {Profile.BagSize}.";
            // It may have been sold to make room.
            if (_item != null && !_profile.CanWear(_chosen, _item)) _item = null;
            for (int i = 0; i < _worn.Length; i++)
            {
                Item worn = _profile.WornBy(_chosen, Slots[i]);
                _worn[i].Frame.color = Slots[i] == _itemSlot ? UiKit.Gold : Color.clear;
                _worn[i].Dot.enabled = _profile.HasUpgrade(_chosen, Slots[i]);
                _worn[i].Mark.text = "";
                // There is no number here, so the name gets its room.
                _worn[i].Name.rectTransform.sizeDelta = new Vector2(168f, 52f);
                DrawItem(_worn[i], worn, $"No {Slots[i].ToString().ToLowerInvariant()}");
            }

            RefreshBag();
            RefreshItem();

            int leftovers = _profile.Leftovers.Count, price = _profile.MysteryPrice;
            bool canImprove = _profile.Party.Any(_profile.HasUpgrade);
            SetAction(_wearBest, "Party wears the best", canImprove ? UiKit.Gold : UiKit.Muted);
            SetAction(_sellRest, leftovers == 0 ? "Nothing to clear out"
                : _selling == (object)_sellRest ? $"Sell {leftovers} for good?"
                : $"Sell {leftovers} spare items\n{_profile.Leftovers.Sum(Profile.SellPrice):N0} gold", leftovers == 0 ? UiKit.Muted : Color.white);
            SetAction(_mystery, $"Mystery {_itemSlot.ToString().ToLowerInvariant()}\n{price:N0} gold", _profile.Gold >= price ? UiKit.Gold : CannotAfford);
        }

        private void RefreshBag()
        {
            Item[] items = BagOf(_chosen, _itemSlot);
            int perPage = BagPerPage(items.Length), pages = Mathf.Max(1, (items.Length + perPage - 1) / perPage);
            _bagPage = Mathf.Min(_bagPage, pages - 1);
            _bagEmpty.text = items.Length > 0 ? ""
                : $"No {(_itemSlot == ItemSlot.Armour ? "armour" : _itemSlot.ToString().ToLowerInvariant() + "s")} for {Profile.NameOf(_chosen)} in the bag. Chests, champions and bosses drop them.";
            for (int i = 0; i < _bag.Length; i++)
            {
                int index = _bagPage * perPage + i;
                bool turnsPage = i == perPage;
                _bag[i].Frame.gameObject.SetActive(turnsPage || index < items.Length);
                if (turnsPage)
                {
                    _bag[i].Frame.color = Color.clear;
                    _bag[i].Icon.enabled = _bag[i].Dot.enabled = false;
                    _bag[i].Name.text = "More";
                    _bag[i].Name.color = _bag[i].Mark.color = Color.white;
                    _bag[i].Mark.text = $"{_bagPage + 1}/{pages}";
                    continue;
                }

                if (index >= items.Length) continue;
                Item item = items[index];
                float gain = _profile.GainFrom(_chosen, item);
                _bag[i].Frame.color = item == _item ? UiKit.Gold : Color.clear;
                _bag[i].Dot.enabled = item.IsNew;
                _bag[i].Mark.text = ItemInfo.Compare(gain);
                _bag[i].Mark.color = gain >= 0.5f ? Done : gain <= -0.5f ? CannotAfford : UiKit.Muted;
                DrawItem(_bag[i], item, "");
            }
        }

        private void DrawItem(ItemButton button, Item item, string nothing)
        {
            button.Icon.enabled = item != null;
            if (item != null) button.Icon.sprite = _kit.Art.Items[item.Base];
            button.Name.text = item?.Name ?? nothing;
            button.Name.color = item == null ? UiKit.Muted : ItemInfo.ColorOf(item.Quality);
        }

        private void RefreshItem()
        {
            Item item = ShownItem;
            bool isWorn = item != null && _item == null;
            foreach (Button button in new[] { _wear, _reforge, _reroll }) button.gameObject.SetActive(item != null);
            _sell.gameObject.SetActive(item != null && !isWorn);
            _itemKind.text = item == null ? "Pick one from the bag, or buy a mystery item." : ItemInfo.Describe(item) + (isWorn ? ", worn" : "");
            _itemName.text = item == null ? $"No {_itemSlot.ToString().ToLowerInvariant()}" : item.Name;
            _itemName.color = item == null ? UiKit.Muted : ItemInfo.ColorOf(item.Quality);
            _itemMain.text = item == null ? "" : $"{item.MainText}\n<size=16>{ItemInfo.Extras(item)}</size>";
            _itemPower.text = item?.LegendaryPower?.Description ?? "";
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
            SetAction(_wear, isWorn ? "Take off" : "Wear", !isWorn && _profile.GainFrom(_chosen, item) > 0f ? UiKit.Gold : Color.white);
            SetAction(_sell, _selling == (object)item ? "Sell for good?" : $"Sell\n{Profile.SellPrice(item):N0} gold", Color.white);
            bool canGrow = item.Level < _profile.SmithLevel;
            SetAction(_reforge, canGrow ? $"Reforge to level {_profile.SmithLevel}\n{_profile.ReforgePrice(item):N0} gold" : "Best level for now",
                !canGrow ? UiKit.Muted : _profile.CanReforge(item) ? UiKit.Gold : CannotAfford);
            int price = Profile.RerollPrice(item);
            _reroll.gameObject.SetActive(item.Affixes.Count > 0);
            SetAction(_reroll, _bonus < 0 ? "Press a bonus\nto change it" : $"Change this bonus\n{price:N0} gold",
                _bonus < 0 ? UiKit.Muted : _profile.Gold >= price ? UiKit.Gold : CannotAfford);
        }

        private static void SetAction(Button button, string text, Color color)
        {
            Text label = button.GetComponentInChildren<Text>();
            label.text = text;
            label.color = color;
        }
    }
}
