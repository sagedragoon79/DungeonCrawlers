using System;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // A page of the blacksmith: trinkets, which work in one place of the formation. Pressing one only shows it. The panel beside
    // the list draws where it works, and has the buttons that buy it and put it on.
    public sealed partial class Menus
    {
        private const float TrinketStep = 68f;
        private const float DrawingWidth = 114f;
        private const float DrawingHeight = 132f;

        /// <summary>How far apart heroes stand in the drawings, for one metre in the dungeon.</summary>
        private const float DrawingScale = 38f;

        private sealed class TrinketRow
        {
            public Button Button;
            public Image Frame;
            public Text Place;
            public Text Status;
        }

        /// <summary>The party in one formation, seen from above and walking up. The good places are lit.</summary>
        private sealed class FormationDrawing
        {
            public readonly Image[] Heroes = new Image[CombatSim.PartySize];
            public readonly Image[] Ground = new Image[CombatSim.PartySize];
            public Text Name;
        }

        private static readonly Color LitGround = new Color(0.45f, 0.85f, 0.35f, 0.75f);

        private readonly TrinketRow[] _trinkets = new TrinketRow[Trinket.All.Count];
        private readonly FormationDrawing[] _drawings = new FormationDrawing[EquipmentInfo.Formations.Count];

        /// <summary>The one in the panel, or null for the one the hero wears.</summary>
        private Trinket _trinket;
        private Image _trinketIcon;
        private Text _trinketName;
        private Text _trinketRank;
        private Text _trinketEffect;
        private Text _trinketPlaces;
        private Button _buyTrinket;
        private Button _useTrinket;

        public Trinket ShownTrinket => _trinket ?? _profile.WornTrinket(_chosen) ?? Trinket.All[0];

        private void BuildTrinketPage(Transform body)
        {
            for (int i = 0; i < _trinkets.Length; i++) _trinkets[i] = AddTrinketRow(body, i);

            PixelFrame frame = _kit.Frame(body, "Trinket", _kit.Ui.Panel);
            Transform panel = frame.transform;
            UiKit.Place(frame.rectTransform, TopLeft, new Vector2(SmithLeft + DollWidth + 8f, SmithTop), new Vector2(ItemWidth, SmithHeight));
            _trinketName = ItemLine(panel, 24, -10f, 30f);
            _trinketRank = ItemLine(panel, 18, -40f, 24f);
            _trinketRank.color = UiKit.Muted;
            _trinketEffect = ItemLine(panel, 19, -68f, 74f);
            _trinketEffect.horizontalOverflow = HorizontalWrapMode.Wrap;
            _trinketEffect.rectTransform.sizeDelta -= new Vector2(68f, 0f);
            _trinketIcon = _kit.Portrait(panel, "Picture");
            UiKit.Place(_trinketIcon.rectTransform, TopRight, new Vector2(-16f, -16f), Vector2.one * 64f);
            for (int i = 0; i < _drawings.Length; i++) _drawings[i] = AddDrawing(panel, i);
            _trinketPlaces = ItemLine(panel, 18, -316f, 48f);
            _trinketPlaces.horizontalOverflow = HorizontalWrapMode.Wrap;

            _buyTrinket = WithTip(TrinketAction(panel, 0, () => Work(_profile.BuyTrinket(_chosen, ShownTrinket))), TellBuyTrinket);
            _useTrinket = WithTip(TrinketAction(panel, 1, () => Work(_profile.SwitchTrinket(_chosen, ShownTrinket))), TellUseTrinket);
        }

        private TrinketRow AddTrinketRow(Transform body, int index)
        {
            Trinket trinket = Trinket.All[index];
            var size = new Vector2(DollWidth, TrinketStep - 2f);
            Image frame = ChosenFrame(body, "Trinket frame");
            UiKit.Place(frame.rectTransform, TopLeft, new Vector2(SmithLeft, SmithTop - index * TrinketStep), size);
            Button button = _kit.MenuButton(frame.transform, Centre, Vector2.zero, size - new Vector2(4f, 4f), () => ShowTrinket(trinket));
            Image icon = _kit.Portrait(button.transform, "Icon");
            icon.sprite = _kit.Art.Trinkets[index];
            UiKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(4f, 1f), Vector2.one * 64f);
            Text name = _kit.Label(button.transform, 21, TextAnchor.UpperLeft);
            name.text = trinket.Name;
            UiKit.Place(name.rectTransform, TopLeft, new Vector2(72f, -7f), new Vector2(260f, 26f));
            var row = new TrinketRow
            {
                Button = button, Frame = frame,
                Place = _kit.Label(button.transform, 18, TextAnchor.UpperLeft),
                Status = _kit.Label(button.transform, 18, TextAnchor.UpperRight)
            };
            row.Place.text = trinket.PlaceName;
            UiKit.Place(row.Place.rectTransform, TopLeft, new Vector2(72f, -32f), new Vector2(150f, 24f));
            UiKit.Place(row.Status.rectTransform, TopRight, new Vector2(-14f, -32f), new Vector2(120f, 24f));
            WithTip(button, () => $"{trinket.Describe(_profile.TrinketRank(_chosen, trinket))}.\n{EquipmentInfo.WhereItWorks(trinket, PlaceInParty, Profile.NameOf(_chosen))}\nPress to look at it. That does not buy it.");
            return row;
        }

        private FormationDrawing AddDrawing(Transform panel, int index)
        {
            Formation formation = EquipmentInfo.Formations[index];
            PixelFrame box = _kit.Frame(panel, formation.ToString(), _kit.Ui.Inset);
            UiKit.Place(box.rectTransform, TopLeft, new Vector2(14f + index * (DrawingWidth + 8f), -150f), new Vector2(DrawingWidth, DrawingHeight));
            var drawing = new FormationDrawing { Name = _kit.Label(panel, 18, TextAnchor.UpperCenter) };
            drawing.Name.text = formation.ToString();
            UiKit.Place(drawing.Name.rectTransform, TopLeft, new Vector2(14f + index * (DrawingWidth + 8f), -284f), new Vector2(DrawingWidth, 24f));
            var config = new SimConfig();
            for (int i = 0; i < drawing.Heroes.Length; i++)
            {
                Vector2 at = formation == Formation.Snake ? new Vector2(0f, (1.5f - i) * 29f)
                    : Sideways((formation == Formation.Square ? config.SquareSlots : config.DiamondSlots)[i]) * DrawingScale;
                drawing.Ground[i] = _kit.Box(box.transform, "Ground", LitGround);
                UiKit.Place(drawing.Ground[i].rectTransform, Centre, at, formation == Formation.Snake ? new Vector2(52f, 28f) : Vector2.one * 40f);
                drawing.Heroes[i] = _kit.Face(box.transform, "Hero");
                UiKit.Place(drawing.Heroes[i].rectTransform, Centre, at, formation == Formation.Snake ? new Vector2(32f, 26f) : Vector2.one * 36f);
            }

            return drawing;
        }

        /// <summary>From a party that faces right to one that faces up.</summary>
        private static Vector2 Sideways(System.Numerics.Vector2 slot) => new Vector2(-slot.Y, slot.X);

        private Button TrinketAction(Transform panel, int column, Action onClick)
        {
            Button button = SmallButton(panel, TopLeft, "", Vector2.zero, Vector2.one, onClick);
            PlaceAction(button, 2, column, 1, 2);
            button.GetComponentInChildren<Text>().fontSize = 19;
            return button;
        }

        public void ShowTrinket(Trinket trinket)
        {
            _trinket = trinket;
            RefreshTown();
        }

        /// <summary>Where its button is, in pixels of the screen.</summary>
        public Vector2 MiddleOf(Trinket trinket)
        {
            var button = (RectTransform)_trinkets[(int)trinket.Kind].Button.transform;
            return button.TransformPoint(button.rect.center);
        }

        /// <summary>From 0, or -1 for someone who stays in town.</summary>
        private int PlaceInParty => Array.IndexOf(_profile.Party, _chosen);

        private void RefreshTrinkets()
        {
            Trinket worn = _profile.WornTrinket(_chosen), second = _profile.SecondTrinket(_chosen), shown = ShownTrinket;
            _smith.Details.text = worn != null && second == null && _profile.HoldsTwoTrinkets(_chosen) ? "The Double Buckle has room for one more trinket."
                : "A hero wears one. It works only in the right place.";
            int slot = PlaceInParty;
            for (int i = 0; i < _trinkets.Length; i++)
            {
                Trinket trinket = Trinket.All[i];
                int owned = _profile.TrinketRank(_chosen, trinket);
                bool isWorn = trinket == worn || trinket == second;
                _trinkets[i].Frame.color = trinket == shown ? Color.white : Color.clear;
                _trinkets[i].Status.text = isWorn ? "Worn" : owned > 0 ? $"Rank {owned}" : $"{Trinket.CostAfter(0):N0} gold";
                _trinkets[i].Status.color = isWorn ? Done : owned > 0 ? Color.white : UiKit.Muted;
                _trinkets[i].Place.color = slot < 0 ? UiKit.Muted : EquipmentInfo.WorksAnywhere(trinket, slot) ? Done : UiKit.Muted;
            }

            int rank = _profile.TrinketRank(_chosen, shown);
            bool isShownWorn = shown == worn || shown == second;
            _trinketIcon.sprite = _kit.Art.Trinkets[(int)shown.Kind];
            _trinketName.text = shown.Name;
            _trinketRank.text = rank == 0 ? "Not bought yet" : $"Rank {rank} of {Trinket.MaxRank}{(isShownWorn ? ", worn" : "")}";
            _trinketEffect.text = shown.Describe(rank) + ".";
            var config = new SimConfig();
            for (int f = 0; f < _drawings.Length; f++)
            {
                bool works = slot >= 0 && shown.WorksIn(config, EquipmentInfo.Formations[f], slot);
                _drawings[f].Name.color = works ? Done : UiKit.Muted;
                for (int i = 0; i < CombatSim.PartySize; i++)
                {
                    HeroProgress hero = _profile.Party[i];
                    _drawings[f].Heroes[i].sprite = PortraitOf(hero);
                    _drawings[f].Heroes[i].color = slot < 0 || i == slot ? Color.white : new Color(0.55f, 0.55f, 0.62f);
                    _drawings[f].Ground[i].color = shown.WorksIn(config, EquipmentInfo.Formations[f], i) ? LitGround : Color.clear;
                }
            }

            _trinketPlaces.text = EquipmentInfo.WhereItWorks(shown, slot, Profile.NameOf(_chosen));
            _trinketPlaces.color = slot < 0 ? UiKit.Muted : EquipmentInfo.WorksAnywhere(shown, slot) ? Done : CannotAfford;
            bool isFinished = rank >= Trinket.MaxRank;
            SetAction(_buyTrinket, isFinished ? "Best rank" : $"{(rank == 0 ? "Buy" : $"Raise to rank {rank + 1}")}\n{Trinket.CostAfter(rank):N0} gold",
                isFinished ? Done : _profile.CanBuyTrinket(_chosen, shown) ? UiKit.Gold : CannotAfford);
            _useTrinket.gameObject.SetActive(rank > 0);
            SetAction(_useTrinket, isShownWorn ? "Take off" : "Wear", Color.white);
        }

        private string TellBuyTrinket()
        {
            Trinket trinket = ShownTrinket;
            string name = Profile.NameOf(_chosen);
            int rank = _profile.TrinketRank(_chosen, trinket);
            return rank >= Trinket.MaxRank ? "It can't get any stronger."
                : (rank == 0 ? $"Buys it for {name}. Other heroes need their own." : "Makes it stronger, for good.")
                + (_profile.CanBuyTrinket(_chosen, trinket) ? "" : "\n" + InColor("Not enough gold yet.", CannotAfford));
        }

        private string TellUseTrinket()
        {
            Trinket trinket = ShownTrinket, worn = _profile.WornTrinket(_chosen);
            if (trinket == worn || trinket == _profile.SecondTrinket(_chosen)) return "Puts it away. It stays yours, and changing is free.";
            return worn == null || _profile.HoldsTwoTrinkets(_chosen) && _profile.SecondTrinket(_chosen) == null ? "Puts it on. Changing is free." : "Puts it on in place of the other one. Changing is free.";
        }
    }
}
