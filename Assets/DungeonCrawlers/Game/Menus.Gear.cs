using System;
using System.Collections.Generic;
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
        private PixelFrame _itemPanel;
        private Text _bagEmpty;
        private Text _itemName;
        private Text _itemKind;
        private Text _itemMain;
        private Text _itemPower;
        private Button _wear;
        private Button _sell;
        private Button _disenchant;
        private Button _reforge;
        private Button _reroll;
        private Button _wearBest;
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
            const float slotWidth = (SmithWidth - 12f) / 3f;
            for (int i = 0; i < _worn.Length; i++)
            {
                ItemSlot slot = Slots[i];
                _worn[i] = AddItemButton(body, new Vector2(SmithLeft + i * (slotWidth + 6f), -224f), new Vector2(slotWidth, 60f), () => ChooseSlot(slot));
            }

            for (int i = 0; i < _bag.Length; i++)
            {
                int row = i;
                _bag[i] = AddItemButton(body, new Vector2(SmithLeft, -290f - i * 60f), new Vector2(BagWidth, 56f), () => ChooseRow(row));
            }

            _bagEmpty = _kit.Label(body, 20, TextAnchor.UpperCenter, true);
            _bagEmpty.color = UiKit.Muted;
            UiKit.Place(_bagEmpty.rectTransform, TopLeft, new Vector2(SmithLeft + 20f, -366f), new Vector2(BagWidth - 40f, 160f));

            _itemPanel = _kit.Frame(body, "Item", _kit.Ui.Panel);
            Transform panel = _itemPanel.transform;
            UiKit.Place(_itemPanel.rectTransform, TopLeft, new Vector2(SmithLeft + BagWidth + 8f, -290f), new Vector2(ItemWidth, 367f));
            _itemName = ItemLine(panel, 22, -10f, 28f);
            _itemKind = ItemLine(panel, 17, -36f, 22f);
            _itemKind.color = UiKit.Muted;
            _itemMain = ItemLine(panel, 18, -57f, 44f);
            const float half = (ItemWidth - 30f) / 2f;
            for (int i = 0; i < _bonuses.Length; i++)
            {
                int index = i;
                _bonuses[i] = SmallButton(panel, TopLeft, "", new Vector2(12f + i % 2 * (half + 6f), -102f - i / 2 * 54f), new Vector2(half, 52f), () => ChooseBonus(index));
                _bonusLabels[i] = _bonuses[i].GetComponentInChildren<Text>();
                _bonusLabels[i].fontSize = 16;
                _bonusLabels[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                _bonusLabels[i].rectTransform.offsetMin += new Vector2(10f, 0f);
                _bonusLabels[i].rectTransform.offsetMax -= new Vector2(10f, 0f);
            }

            _itemPower = ItemLine(panel, 17, -210f, 40f);
            _itemPower.horizontalOverflow = HorizontalWrapMode.Wrap;
            _wear = ItemAction(panel, 0, 0, 3, WearOrTakeOff);
            _sell = ItemAction(panel, 0, 1, 3, SellItem);
            _disenchant = ItemAction(panel, 0, 2, 3, DisenchantItem);
            // A set piece gives two things, which need the room.
            _disenchant.GetComponentInChildren<Text>().fontSize = 16;
            _reforge = ItemAction(panel, 1, 0, 2, () => Work(_profile.Reforge(ShownItem)));
            _reroll = ItemAction(panel, 1, 1, 2, () => Work(_profile.Reroll(ShownItem, _bonus, _chosen)));

            _wearBest = BottomAction(body, 0, WearBest);
            _sellRest = BottomAction(body, 1, SellRest);
            _disenchantRest = BottomAction(body, 2, DisenchantRest);
            _mystery = BottomAction(body, 3, BuyMystery);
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
            Button button = SmallButton(panel, TopLeft, "", new Vector2(12f + column * (width + 6f), -252f - row * 54f), new Vector2(width, 52f), onClick);
            button.GetComponentInChildren<Text>().fontSize = 17;
            return button;
        }

        private Button BottomAction(Transform body, int index, Action onClick)
        {
            const float width = (SmithWidth - 18f) / 4f;
            Button button = SmallButton(body, TopLeft, "", new Vector2(SmithLeft + index * (width + 6f), -663f), new Vector2(width, 52f), onClick);
            button.GetComponentInChildren<Text>().fontSize = 18;
            return button;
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
                Name = _kit.Label(button.transform, 17, TextAnchor.MiddleLeft, true),
                Mark = _kit.Label(button.transform, 18, TextAnchor.MiddleRight),
                Dot = _kit.Badge(button.transform, TopRight, new Vector2(-8f, -8f))
            };
            var left = new Vector2(0f, 0.5f);
            UiKit.Place(item.Icon.rectTransform, left, new Vector2(5f, 0f), Vector2.one * 42f);
            UiKit.Place(item.Name.rectTransform, left, new Vector2(54f, 0f), new Vector2(size.x - 128f, size.y - 8f));
            UiKit.Place(item.Mark.rectTransform, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(56f, 40f));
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

        private void DisenchantItem()
        {
            Item item = _item;
            if (item == null || item.Quality >= Rarity.Rare && !IsSure(_disenchant)) return;
            _item = null;
            _bonus = -1;
            Work(_profile.Disenchant(item));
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
            _profile.Bag.Where(i => i.Slot == slot && _profile.CanWear(hero, i)).OrderByDescending(i => i.WorthFor(hero.Type)).ToArray();

        private static int BagPerPage(int items) => items <= BagRows ? BagRows : BagRows - 1;

        private void RefreshGear()
        {
            _smith.Details.text = $"Wearing gear binds it. Bag: {_profile.Bag.Count()} of {Profile.BagSize}. Essence: {_profile.Essence:N0}.";
            // It may have been sold to make room.
            if (_item != null && !_profile.CanWear(_chosen, _item)) _item = null;
            for (int i = 0; i < _worn.Length; i++)
            {
                Item worn = _profile.WornBy(_chosen, Slots[i]);
                _worn[i].Frame.color = Slots[i] == _itemSlot ? Color.white : Color.clear;
                _worn[i].Dot.enabled = _profile.HasUpgrade(_chosen, Slots[i]);
                _worn[i].Mark.text = "";
                // There is no number here, so the name gets its room.
                _worn[i].Name.rectTransform.sizeDelta = new Vector2(168f, 52f);
                DrawItem(_worn[i], worn, $"No {Slots[i].ToString().ToLowerInvariant()}");
            }

            RefreshBag();
            RefreshItem();

            IReadOnlyList<Item> spare = _profile.Leftovers;
            int leftovers = spare.Count, price = _profile.MysteryPrice;
            bool canImprove = _profile.Party.Any(_profile.HasUpgrade);
            SetAction(_wearBest, "Wear the best\nBinds to the wearer", canImprove ? UiKit.Gold : UiKit.Muted);
            SetAction(_sellRest, leftovers == 0 ? "Nothing to sell"
                : _selling == (object)_sellRest ? $"Sell {leftovers} for good?"
                : $"Sell {leftovers} spare items\n{spare.Sum(Profile.SellPrice):N0} gold", leftovers == 0 ? UiKit.Muted : Color.white);
            SetAction(_disenchantRest, leftovers == 0 ? "Nothing to\ndisenchant"
                : _selling == (object)_disenchantRest ? $"Destroy {leftovers}\nfor good?"
                : $"Disenchant {leftovers}\n{spare.Sum(Profile.EssenceFrom):N0} essence", leftovers == 0 ? UiKit.Muted : Color.white);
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
                _bag[i].Frame.color = item == _item ? Color.white : Color.clear;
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
            foreach (Button button in new[] { _sell, _disenchant }) button.gameObject.SetActive(item != null && !isWorn);
            _itemKind.text = item == null ? "Pick one from the bag, or buy a mystery item." : ItemInfo.Describe(item) + (isWorn ? ", worn" : item.IsBound ? $", {Profile.NameOf(_chosen)}'s" : "");
            _itemName.text = item == null ? $"No {_itemSlot.ToString().ToLowerInvariant()}" : item.Name;
            _itemName.color = item == null ? UiKit.Muted : ItemInfo.ColorOf(item.Quality);
            _itemMain.text = item == null ? "" : $"{item.MainText}\n<size=16>{ItemInfo.Extras(item)}</size>";
            _itemPower.text = item?.LegendaryPower?.Description
                ?? (item?.ItemSet == null ? "" : $"{item.ItemSet.Name}, {Profile.PiecesWorn(_chosen)} of {ItemSet.FullCount} worn. The Class set page tells what it does.");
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
            SetAction(_wear, isWorn ? "Take off" : item.IsBound ? "Wear" : "Wear\nand bind", !isWorn && _profile.GainFrom(_chosen, item) > 0f ? UiKit.Gold : Color.white);
            SetAction(_sell, _selling == (object)item ? "Sell for good?" : $"Sell\n{Profile.SellPrice(item):N0} gold", Color.white);
            SetAction(_disenchant, _selling == (object)_disenchant ? "Destroy\nfor good?" : $"Disenchant\n{Profile.EssenceFrom(item):N0} {(item.ItemSet == null ? "essence" : "ess., shard")}", Color.white);
            bool canGrow = item.Level < _profile.SmithLevel;
            SetAction(_reforge, canGrow ? $"Reforge to level {_profile.SmithLevel}\n{_profile.ReforgePrice(item):N0} gold, {_profile.ReforgeEssence(item):N0} ess." : "Best level for now",
                !canGrow ? UiKit.Muted : _profile.CanReforge(item) ? UiKit.Gold : CannotAfford);
            _reroll.gameObject.SetActive(item.Affixes.Count > 0);
            SetAction(_reroll, _bonus < 0 ? "Press a bonus\nto change it" : $"Change this bonus\n{Profile.RerollPrice(item):N0} gold, {Profile.RerollEssence(item):N0} ess.",
                _bonus < 0 ? UiKit.Muted : _profile.CanReroll(item, _bonus) ? UiKit.Gold : CannotAfford);
        }

        private static void SetAction(Button button, string text, Color color)
        {
            Text label = button.GetComponentInChildren<Text>();
            label.text = text;
            label.color = color;
        }
    }
}
