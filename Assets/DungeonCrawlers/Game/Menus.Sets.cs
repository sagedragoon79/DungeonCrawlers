using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The last page of the blacksmith: the three items made for the class of the chosen hero, and what they do together.
    public sealed partial class Menus
    {
        private readonly EquipmentRow[] _pieces = new EquipmentRow[ItemSet.FullCount];
        private Text _setName;
        private Text _setSmall;
        private Text _setFull;

        private void BuildSetPage(Transform body)
        {
            for (int i = 0; i < _pieces.Length; i++)
            {
                ItemSlot slot = ItemSet.Places[i];
                _pieces[i] = AddEquipmentRow(3, i, null, () => MakePiece(slot), () => UsePiece(slot));
            }

            PixelFrame panel = _kit.Frame(body, "Set", _kit.Ui.Panel);
            UiKit.Place(panel.rectTransform, TopLeft, new Vector2(SmithLeft, -472f), new Vector2(SmithWidth, 190f));
            _setName = SetLine(panel.transform, 28, -14f, 34f);
            _setName.color = ItemInfo.ColorOf(Rarity.Set);
            _setSmall = SetLine(panel.transform, 22, -56f, 28f);
            _setFull = SetLine(panel.transform, 22, -90f, 84f);
            _setFull.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private Text SetLine(Transform panel, int size, float y, float height)
        {
            Text label = _kit.Label(panel, size, TextAnchor.UpperLeft);
            UiKit.Place(label.rectTransform, TopLeft, new Vector2(20f, y), new Vector2(SmithWidth - 40f, height));
            return label;
        }

        private void MakePiece(ItemSlot slot) => Try(_profile.MakePiece(_chosen, slot) != null);

        /// <summary>The button beside a piece makes it, puts it on or takes it off.</summary>
        private void UsePiece(ItemSlot slot)
        {
            Item piece = _profile.PieceFor(_chosen, slot);
            if (piece == null) MakePiece(slot);
            else Try(_profile.WornBy(_chosen, slot) == piece ? _profile.TakeOff(_chosen, slot) : _profile.Wear(_chosen, piece));
        }

        private void RefreshSet()
        {
            ItemSet set = ItemSet.For(_chosen.Type);
            int worn = Profile.PiecesWorn(_chosen);
            _smith.Details.text = $"Relic shards: {_profile.RelicShards}. Disenchant spare set pieces for more.";
            for (int i = 0; i < _pieces.Length; i++)
            {
                ItemSlot slot = ItemSet.Places[i];
                Item piece = _profile.PieceFor(_chosen, slot);
                bool isWorn = piece != null && _profile.WornBy(_chosen, slot) == piece;
                Row row = _pieces[i].Buy;
                _pieces[i].Icon.sprite = _kit.Art.Items[set.PieceKind(slot).Id];
                _pieces[i].Icon.color = piece != null ? Color.white : new Color(0.3f, 0.3f, 0.35f);
                row.Title.text = set.PieceName(slot);
                row.Title.color = piece != null ? ItemInfo.ColorOf(Rarity.Set) : UiKit.Muted;
                row.Body.text = piece == null ? $"Bosses drop it from depth {new SimConfig().SetPieceLevel} on. Shards can make it too."
                    : $"{ItemInfo.Describe(piece)}, {(isWorn ? "worn" : "in the bag")}";
                row.Cost.text = piece != null ? "" : $"{_profile.RelicShards}/{Profile.ShardsForPiece} shards";
                row.Cost.color = _profile.CanMakePiece(_chosen, slot) ? UiKit.Gold : CannotAfford;
                bool canMake = _profile.CanMakePiece(_chosen, slot);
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

        private bool CanMakePiece(HeroProgress hero) => ItemSet.Places.Any(s => _profile.CanMakePiece(hero, s));
    }
}
