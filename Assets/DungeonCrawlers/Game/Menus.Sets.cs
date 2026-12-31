using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // A page of the blacksmith: the sets the chosen hero can use, for the class, for prestige classes and for roles.
    public sealed partial class Menus
    {
        private readonly EquipmentRow[] _pieces = new EquipmentRow[ItemSet.FullCount];
        /// <summary>The class, two prestige classes and three roles.</summary>
        private readonly Button[] _setTabs = new Button[6];

        /// <summary>The set on the page, or null for the first one.</summary>
        private ItemSet _set;
        private Text _setName;
        private Text _setSmall;
        private Text _setFull;

        private void BuildSetPage(Transform body)
        {
            for (int i = 0; i < _pieces.Length; i++)
            {
                int piece = i;
                _pieces[i] = AddEquipmentRow(3, i, null, () => MakePiece(piece), () => UsePiece(piece), 80f);
                WithTip(_pieces[i].Buy.Button, () => TellPiece(piece));
                WithTip(_pieces[i].Use, () => _pieces[piece].UseLabel.text switch
                {
                    "Make" => $"Makes the piece from {Profile.ShardsForPiece} relic shards. The first press only asks.",
                    "Worn" => "Takes the piece off. It goes into the bag.",
                    _ => "Puts the piece on. What it replaces goes into the bag."
                });
            }

            for (int i = 0; i < _setTabs.Length; i++)
            {
                int index = i;
                _setTabs[i] = SmallButton(body, TopLeft, "", Vector2.zero, new Vector2(100f, 72f), () =>
                {
                    _set = _profile.SetsOf(_chosen)[index];
                    _selling = null;
                    RefreshTown();
                });
                _setTabs[i].GetComponentInChildren<Text>().fontSize = 16;
                WithTip(_setTabs[i], () => index < _profile.SetsOf(_chosen).Count ? TellSet(_profile.SetsOf(_chosen)[index]) : "");
            }

            PixelFrame panel = _kit.Frame(body, "Set", _kit.Ui.Panel);
            UiKit.Place(panel.rectTransform, TopLeft, new Vector2(SmithLeft, SmithTop - 255f), new Vector2(SmithWidth, 143f));
            _setName = SetLine(panel.transform, 28, -8f, 34f);
            _setName.color = ItemInfo.ColorOf(Rarity.Set);
            _setSmall = SetLine(panel.transform, 22, -43f, 28f);
            _setFull = SetLine(panel.transform, 22, -70f, 64f);
            _setFull.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>Opens the page of one of the sets that the chosen hero can use.</summary>
        public void ShowSet(ItemSet set)
        {
            _set = set;
            ShowSmithPage(3);
        }

        private static string TellSet(ItemSet set) =>
            $"Shows {set.Name}, " + (set.Group == SetGroup.Role ? $"the {set.Owner.ToLowerInvariant()} set, which every class can wear" : $"the set for a {set.Owner}") +
            ". Two pieces give the first bonus, three the second.";

        private Text SetLine(Transform panel, int size, float y, float height)
        {
            Text label = _kit.Label(panel, size, TextAnchor.UpperLeft);
            UiKit.Place(label.rectTransform, TopLeft, new Vector2(20f, y), new Vector2(SmithWidth - 40f, height));
            return label;
        }

        /// <summary>The first press only asks.</summary>
        private void MakePiece(int index)
        {
            ItemSlot place = ShownSet.Places[index];
            if (_profile.CanMakePiece(_chosen, ShownSet, place) && IsSure(_pieces[index])) Work(_profile.MakePiece(_chosen, ShownSet, place) != null);
        }

        /// <summary>The button beside a piece makes it, puts it on or takes it off.</summary>
        private void UsePiece(int index)
        {
            ItemSlot place = ShownSet.Places[index];
            Item piece = _profile.PieceFor(_chosen, ShownSet, place);
            if (piece == null) MakePiece(index);
            else Work(_chosen.Items.Contains(piece) ? _profile.TakeOff(_chosen, piece.WornIn) : _profile.WearPiece(_chosen, ShownSet, place));
        }

        private ItemSet ShownSet
        {
            get
            {
                IReadOnlyList<ItemSet> sets = _profile.SetsOf(_chosen);
                return sets.Contains(_set) ? _set : sets[0];
            }
        }

        private void RefreshSet()
        {
            ItemSet set = ShownSet;
            IReadOnlyList<ItemSet> sets = _profile.SetsOf(_chosen);
            float width = (SmithWidth - 6f * (sets.Count - 1)) / sets.Count;
            for (int i = 0; i < _setTabs.Length; i++)
            {
                _setTabs[i].gameObject.SetActive(i < sets.Count);
                if (i >= sets.Count) continue;
                UiKit.Place((RectTransform)_setTabs[i].transform, TopLeft, new Vector2(SmithLeft + i * (width + 6f), SmithTop - SmithHeight + 72f), new Vector2(width, 72f));
                int pieces = Profile.PiecesWorn(_chosen, sets[i]);
                SetAction(_setTabs[i], $"{sets[i].Owner}\n{Mathf.Min(pieces, ItemSet.FullCount)} of {ItemSet.FullCount}",
                    sets[i] == set ? UiKit.Gold : pieces >= ItemSet.SmallCount ? Done : Color.white);
            }

            int worn = Mathf.Min(ItemSet.FullCount, Profile.PiecesWorn(_chosen, set));
            _smith.Details.text = $"Relic shards: {_profile.RelicShards}. Disenchant spare set pieces for more.";
            int from = set.Group == SetGroup.Prestige ? ItemRoller.PrestigeSetLevel : new SimConfig().SetPieceLevel;
            for (int i = 0; i < _pieces.Length; i++)
            {
                ItemSlot place = set.Places[i];
                Item piece = _profile.PieceFor(_chosen, set, place);
                bool isWorn = piece != null && _chosen.Items.Contains(piece);
                Row row = _pieces[i].Buy;
                _pieces[i].Icon.sprite = _kit.Art.Items[set.PieceKind(place).Id];
                _pieces[i].Icon.color = piece != null ? Color.white : new Color(0.3f, 0.3f, 0.35f);
                row.Title.text = piece?.Name ?? set.PieceName(place);
                row.Title.color = piece != null ? ItemInfo.ColorOf(Rarity.Set) : UiKit.Muted;
                row.Body.text = piece == null ? $"Bosses drop it from depth {from} on. Shards can make it too."
                    : $"{ItemInfo.Describe(piece)}, {(isWorn ? "worn" : "in the bag")}";
                row.Cost.text = piece != null ? "" : _selling == _pieces[i] ? $"Press again: {Profile.ShardsForPiece} shards" : $"{_profile.RelicShards}/{Profile.ShardsForPiece} shards";
                bool canMake = _profile.CanMakePiece(_chosen, set, place);
                row.Cost.color = canMake ? UiKit.Gold : CannotAfford;
                _pieces[i].Use.gameObject.SetActive(piece != null || canMake);
                _pieces[i].UseLabel.text = isWorn ? "Worn" : canMake ? "Make" : "Wear";
                _pieces[i].UseLabel.color = isWorn ? Done : canMake ? UiKit.Gold : Color.white;
            }

            _setName.text = $"{set.Name}, {worn} of {ItemSet.FullCount} worn";
            _setSmall.text = $"{ItemSet.SmallCount} pieces: {set.SmallDescription}";
            _setSmall.color = worn >= ItemSet.SmallCount ? Done : UiKit.Muted;
            _setFull.text = $"{ItemSet.FullCount} pieces: {set.Description}";
            _setFull.color = worn >= ItemSet.FullCount ? Done : UiKit.Muted;
        }

        /// <summary>Only for the set that suits the hero best, or the dot would never go away.</summary>
        private bool CanMakePiece(HeroProgress hero)
        {
            ItemSet best = _profile.SetsOf(hero).Last(s => s.Group != SetGroup.Role);
            return best.Places.Any(p => _profile.CanMakePiece(hero, best, p));
        }
    }
}
