using System;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // Party traits: the names beside a hero's portrait, and the list of what each trait does.
    public sealed partial class Menus
    {
        private sealed class TraitRow
        {
            public Text Name;
            public Text Status;
            public Text Needs;
            public Text Body;
        }

        /// <summary>The trait of a hero's class to the left of the portrait on a card, and of their race to the right.</summary>
        private sealed class TraitNames
        {
            public Text Class;
            public Text Race;
        }

        private readonly TraitRow[] _traitRows = new TraitRow[PartyTrait.All.Count];
        private GameObject _traitScreen;
        private Button _traitBack;
        private Action _leaveTraits;

        /// <summary>Lists every trait and which of them a party has.</summary>
        public void ShowTraits(PartyTraits traits, Action leave)
        {
            _leaveTraits = leave;
            for (int i = 0; i < _traitRows.Length; i++)
            {
                PartyTrait trait = PartyTrait.All[i];
                bool isOn = traits.Has(trait);
                bool byHuman = Enumerable.Range(0, CombatSim.PartySize).Any(h => traits.AdaptedBy(h) == trait);
                TraitRow row = _traitRows[i];
                row.Name.color = isOn ? TraitInfo.ColorOf(trait.Kind) : UiKit.Muted;
                row.Status.text = isOn ? byHuman ? "On, thanks to a Human" : "On"
                    : trait.IsShared ? $"{traits.CountOf(trait)} of {PartyTrait.Needed}" : "Off";
                row.Status.color = isOn ? Done : UiKit.Muted;
                row.Body.color = isOn ? Color.white : UiKit.Muted;
            }

            Open(_traitScreen, _traitBack, 0f);
        }

        private PartyTraits TraitsInTown => new PartyTraits(_profile.Party.Select(h => (h.Type, h.People)));

        private void BuildTraitScreen()
        {
            _traitScreen = Screen("Trait screen", 0.96f);
            Heading(_traitScreen, 40, -28f).text = "Party traits";
            Text hint = _kit.Label(_traitScreen.transform, 21, TextAnchor.UpperCenter, true);
            UiKit.Place(hint.rectTransform, Top, new Vector2(0f, -88f), new Vector2(1060f, 52f));
            hint.text = "Any two heroes who share a trait switch it on for the whole run. A third adds nothing, so mix.\n" +
                        "A Human fills in for one trait that is a hero short.";
            _traitBack = SmallButton(_traitScreen.transform, TopLeft, "Back", new Vector2(24f, -20f), new Vector2(150f, 60f),
                () => _leaveTraits());
            for (int i = 0; i < _traitRows.Length; i++) _traitRows[i] = AddTraitRow(i);
        }

        private TraitRow AddTraitRow(int index)
        {
            PartyTrait trait = PartyTrait.All[index];
            Image panel = _kit.Box(_traitScreen.transform, "Trait", new Color(0.2f, 0.18f, 0.3f));
            UiKit.Place(panel.rectTransform, Top, new Vector2(index % 2 == 0 ? -273f : 273f, -150f - index / 2 * 138f), new Vector2(530f, 130f));
            var row = new TraitRow
            {
                Name = _kit.Label(panel.transform, 28, TextAnchor.UpperLeft),
                Status = _kit.Label(panel.transform, 21, TextAnchor.UpperRight),
                Needs = _kit.Label(panel.transform, 20, TextAnchor.UpperLeft),
                Body = _kit.Label(panel.transform, 21, TextAnchor.UpperLeft, true)
            };
            UiKit.Place(row.Name.rectTransform, TopLeft, new Vector2(16f, -8f), new Vector2(280f, 36f));
            UiKit.Place(row.Status.rectTransform, TopRight, new Vector2(-16f, -14f), new Vector2(230f, 28f));
            UiKit.Place(row.Needs.rectTransform, TopLeft, new Vector2(16f, -44f), new Vector2(498f, 26f));
            UiKit.Place(row.Body.rectTransform, TopLeft, new Vector2(16f, -72f), new Vector2(498f, 52f));
            row.Name.text = trait.Name;
            row.Needs.text = TraitInfo.Needs(trait);
            row.Needs.color = UiKit.Gold;
            row.Body.text = trait.Description;
            return row;
        }

        private TraitNames AddTraitNames(Card card, float cardWidth)
        {
            // The portrait is 84 wide, in the middle.
            var size = new Vector2((cardWidth - 84f) * 0.5f - 6f, 84f);
            var names = new TraitNames
            {
                Class = _kit.Label(card.Button.transform, 18, TextAnchor.MiddleCenter),
                Race = _kit.Label(card.Button.transform, 18, TextAnchor.MiddleCenter)
            };
            UiKit.Place(names.Class.rectTransform, TopLeft, new Vector2(3f, -16f), size);
            UiKit.Place(names.Race.rectTransform, TopRight, new Vector2(-3f, -16f), size);
            return names;
        }

        /// <param name="traits">The hero's party, to dim what is not switched on, or null for someone without one.</param>
        /// <param name="place">The hero's place in that party.</param>
        private static void DrawTraitNames(TraitNames names, HeroProgress hero, PartyTraits traits = null, int place = 0)
        {
            PartyTrait ofClass = PartyTrait.Of(hero.Type);
            PartyTrait ofRace = PartyTrait.Of(hero.People) ?? traits?.AdaptedBy(place);
            DrawTraitName(names.Class, ofClass, traits);
            DrawTraitName(names.Race, ofRace, traits);
            // Bringing the same trait twice counts once.
            if (ofRace == ofClass) names.Race.text = "";
        }

        private static void DrawTraitName(Text label, PartyTrait trait, PartyTraits traits)
        {
            label.text = trait?.Name ?? TraitInfo.Adapts;
            label.color = trait != null && traits?.Has(trait) != false ? TraitInfo.ColorOf(trait.Kind) : UiKit.Muted;
        }
    }
}
