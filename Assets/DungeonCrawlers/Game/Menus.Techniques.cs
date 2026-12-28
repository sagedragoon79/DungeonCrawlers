using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // Team techniques: the list of what a party can learn, and the screen that celebrates a new one.
    public sealed partial class Menus
    {
        /// <summary>Four classes can be paired in six ways.</summary>
        private const int TechniqueRows = 6;

        private sealed class TechniqueRow
        {
            public Image Panel;
            public Image First;
            public Image Second;
            public Text Name;
            public Text Recipe;
            public Text Body;
        }

        private readonly TechniqueRow[] _techniqueRows = new TechniqueRow[TechniqueRows];
        private GameObject _techniqueScreen;
        private GameObject _learnedScreen;
        private Text _techniqueHint;
        private Button _techniqueBack;
        private Button _learnedContinue;
        private Image _learnedFirst;
        private Image _learnedSecond;
        private Text _learnedName;
        private Text _learnedRecipe;
        private Text _learnedBody;
        private Action _leaveTechniques;
        private CombatSim _pausedRun;

        /// <summary>The player has read about a new technique and wants to go on.</summary>
        public event Action TechniqueSeen;

        /// <summary>Interrupts the run to show what two heroes have just learned.</summary>
        public void ShowLearned(TeamTechnique team)
        {
            PlaySound(SoundKind.Technique);
            Technique technique = team.Technique;
            _learnedFirst.sprite = PartyPortrait(technique.First.Class);
            _learnedSecond.sprite = PartyPortrait(technique.Second.Class);
            _learnedName.text = technique.Name;
            _learnedName.color = TechniqueInfo.ColorOf(technique.Kind);
            _learnedRecipe.text = $"{technique.First.Class}'s {technique.First.Name} + {technique.Second.Class}'s {technique.Second.Name}";
            _learnedBody.text = $"{technique.Description}\nThey use it by themselves while both are standing.";
            Open(_learnedScreen, _learnedContinue, GuardSeconds);
        }

        /// <summary>Lists what this party can learn.</summary>
        /// <param name="sim">The run to show progress of, or null in town.</param>
        public void ShowTechniques(IReadOnlyCollection<HeroClass> party, CombatSim sim, Action leave)
        {
            IReadOnlyList<Technique> techniques = Technique.For(party);
            _leaveTechniques = leave;
            _techniqueHint.text = techniques.Count == 0
                ? "Two heroes of the same class share no technique. Every two different classes have one."
                : $"Raise both upgrades to level {Technique.Mastery} in one run, and the two heroes learn a shared attack.";
            for (int i = 0; i < _techniqueRows.Length; i++)
            {
                TechniqueRow row = _techniqueRows[i];
                row.Panel.gameObject.SetActive(i < techniques.Count);
                if (i >= techniques.Count) continue;
                Technique technique = techniques[i];
                bool known = sim != null && sim.Techniques.Any(t => t.Technique == technique);
                row.First.sprite = PartyPortrait(technique.First.Class);
                row.Second.sprite = PartyPortrait(technique.Second.Class);
                row.Name.text = technique.Name;
                row.Name.color = TechniqueInfo.ColorOf(technique.Kind);
                row.Recipe.text = known ? "Learned" : TechniqueInfo.Recipe(technique, sim);
                row.Recipe.color = known ? Done : UiKit.Gold;
                row.Body.text = technique.Description;
            }

            Open(_techniqueScreen, _techniqueBack, 0f);
        }

        private void BuildTechniqueScreens()
        {
            _techniqueScreen = Screen("Technique screen", 0.96f);
            Heading(_techniqueScreen, 40, -28f).text = "Team techniques";
            _techniqueHint = Heading(_techniqueScreen, 24, -96f);
            _techniqueBack = SmallButton(_techniqueScreen.transform, TopLeft, "Back", new Vector2(24f, -20f), new Vector2(150f, 60f),
                () => _leaveTechniques());
            for (int i = 0; i < _techniqueRows.Length; i++) _techniqueRows[i] = AddTechniqueRow(i);

            _learnedScreen = Screen("Learned screen", 0.75f);
            // Solid, because the party stands right behind the text.
            Image panel = _kit.Box(_learnedScreen.transform, "Technique", new Color(0.08f, 0.07f, 0.12f));
            UiKit.Place(panel.rectTransform, Centre, Vector2.zero, new Vector2(940f, 610f));
            Text title = Heading(_learnedScreen, 40, -90f);
            title.text = "New team technique!";
            title.color = UiKit.Gold;
            _learnedFirst = _kit.Portrait(_learnedScreen.transform, "First hero");
            UiKit.Place(_learnedFirst.rectTransform, Top, new Vector2(-90f, -160f), Vector2.one * 128f);
            _learnedSecond = _kit.Portrait(_learnedScreen.transform, "Second hero");
            UiKit.Place(_learnedSecond.rectTransform, Top, new Vector2(90f, -160f), Vector2.one * 128f);
            _learnedName = Heading(_learnedScreen, 60, -304f);
            _learnedRecipe = Heading(_learnedScreen, 26, -388f);
            _learnedRecipe.color = UiKit.Muted;
            _learnedBody = _kit.Label(_learnedScreen.transform, 28, TextAnchor.UpperCenter, true);
            UiKit.Place(_learnedBody.rectTransform, Top, new Vector2(0f, -436f), new Vector2(860f, 110f));
            _learnedContinue = TextButton(_learnedScreen.transform, "Continue", new Vector2(0f, 80f), 400f, () => TechniqueSeen?.Invoke());
        }

        /// <summary>The hero of this class in the party, which stays the same for the whole run.</summary>
        private Sprite PartyPortrait(HeroClass heroClass) =>
            _kit.Art.Hero(heroClass, Array.Find(_profile.Party, h => h.Type == heroClass)?.People);

        /// <summary>One line for the end of a run. Empty if the party learned nothing.</summary>
        /// <summary>Three on a line. A party of four can learn six.</summary>
        private static string DescribeTechniques(CombatSim sim)
        {
            string text = "";
            for (int i = 0; i < sim.Techniques.Count; i++)
            {
                TeamTechnique team = sim.Techniques[i];
                text += i == 0 ? "" : i % 3 == 0 ? "\n" : "     ";
                text += $"{team.Technique.Name} {(team.Technique.Shape == TechniqueShape.Shelter ? "saved" : "dealt")} {team.RunTotal:N0}";
            }

            return text;
        }

        private TechniqueRow AddTechniqueRow(int index)
        {
            var size = new Vector2(530f, 164f);
            Image panel = _kit.Box(_techniqueScreen.transform, "Technique", new Color(0.2f, 0.18f, 0.3f));
            UiKit.Place(panel.rectTransform, Top, new Vector2(index % 2 == 0 ? -273f : 273f, -150f - index / 2 * 178f), size);
            var row = new TechniqueRow
            {
                Panel = panel,
                First = _kit.Portrait(panel.transform, "First hero"),
                Second = _kit.Portrait(panel.transform, "Second hero"),
                Name = _kit.Label(panel.transform, 28, TextAnchor.UpperLeft),
                Recipe = _kit.Label(panel.transform, 21, TextAnchor.UpperLeft),
                Body = _kit.Label(panel.transform, 21, TextAnchor.UpperLeft, true)
            };
            UiKit.Place(row.First.rectTransform, TopLeft, new Vector2(10f, -12f), Vector2.one * 64f);
            UiKit.Place(row.Second.rectTransform, TopLeft, new Vector2(10f, -84f), Vector2.one * 64f);
            UiKit.Place(row.Name.rectTransform, TopLeft, new Vector2(88f, -10f), new Vector2(430f, 36f));
            UiKit.Place(row.Recipe.rectTransform, TopLeft, new Vector2(88f, -46f), new Vector2(430f, 28f));
            UiKit.Place(row.Body.rectTransform, TopLeft, new Vector2(88f, -76f), new Vector2(430f, 84f));
            return row;
        }

        /// <summary>The bottom of an upgrade card: the techniques it leads to, and what else each of them needs.</summary>
        private static void DescribeTechnique(Card card, UpgradeChoice choice, CombatSim sim)
        {
            Technique[] techniques = sim.LevelOf(choice.Upgrade) >= Technique.Mastery ? new Technique[0]
                : Technique.With(choice.Upgrade).Where(t => Array.Exists(sim.Heroes, h => h.Class == t.Other(choice.Upgrade).Class)).ToArray();
            card.Hint.color = Color.white;
            card.Hint.text = string.Join("\n", techniques.Select(t => DescribeStep(t, choice, sim, techniques.Length > 1)));
        }

        private static string DescribeStep(Technique technique, UpgradeChoice choice, CombatSim sim, bool isShort)
        {
            Upgrade other = technique.Other(choice.Upgrade);
            bool completes = choice.NextLevel >= Technique.Mastery && sim.LevelOf(other) >= Technique.Mastery;
            string text = completes ? $"Unlocks {technique.Name}!"
                : isShort ? $"{technique.Name}: {TechniqueInfo.Half(other, sim)}"
                : $"{technique.Name}\nwith {other.Class}'s {TechniqueInfo.Half(other, sim)}";
            Color color = completes ? UiKit.Gold : TechniqueInfo.ColorOf(technique.Kind);
            // There is room for two lines, or for three small ones.
            return $"<size={(isShort ? 18 : 22)}><color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color></size>";
        }
    }
}
