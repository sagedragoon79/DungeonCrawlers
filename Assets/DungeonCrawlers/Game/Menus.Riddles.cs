using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The question of a stone face.
    public sealed partial class Menus
    {
        private const int MostAnswers = 4;

        /// <summary>Letters that fit in large type. Riddles about liars need more.</summary>
        private const int LongQuestion = 130;

        private readonly Button[] _answers = new Button[MostAnswers];
        private readonly Text[] _answerLabels = new Text[MostAnswers];
        private GameObject _riddleScreen;
        private Text _riddleText;
        private Text _riddleHint;

        public void ShowRiddle(CombatSim sim)
        {
            if (_open == _riddleScreen) return;
            RiddlePuzzle puzzle = sim.Question;
            _riddleText.text = puzzle.Riddle.Question;
            _riddleText.fontSize = puzzle.Riddle.Question.Length > LongQuestion ? 27 : 36;
            _riddleHint.text = puzzle.RuledOut.Count == 0 ? "" : string.Join("     ",
                puzzle.RuledOut.Select(r => $"{sim.Heroes[r.Hero].Class}: \"Not {(puzzle.Riddle.HasNames ? r.Answer : char.ToLowerInvariant(r.Answer[0]) + r.Answer.Substring(1))}.\""));
            for (int i = 0; i < _answers.Length; i++)
            {
                bool isOffered = i < puzzle.Answers.Count;
                _answers[i].gameObject.SetActive(isOffered);
                if (isOffered) _answerLabels[i].text = puzzle.Answers[i];
            }

            Open(_riddleScreen, _answers[0], GuardSeconds, true);
        }

        private void BuildRiddleScreen()
        {
            _riddleScreen = Screen("Riddle screen", 0.75f);
            // The dungeon stays visible around the question, but not behind the words.
            Image panel = _kit.Box(_riddleScreen.transform, "Riddle", new Color(0.08f, 0.07f, 0.12f, 0.97f));
            UiKit.Fill(panel.rectTransform);
            panel.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            panel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            panel.rectTransform.sizeDelta = new Vector2(1140f, -20f);
            PixelImage face = _kit.Portrait(_riddleScreen.transform, "Face");
            face.sprite = _kit.Art.StoneFace[1];
            UiKit.Place(face.rectTransform, Top, new Vector2(0f, -28f), new Vector2(160f, 168f));
            _riddleText = _kit.Label(_riddleScreen.transform, 36, TextAnchor.MiddleCenter, true);
            _riddleText.color = UiKit.Gold;
            UiKit.Place(_riddleText.rectTransform, Top, new Vector2(0f, -204f), new Vector2(980f, 130f));
            _riddleHint = _kit.Label(_riddleScreen.transform, 26, TextAnchor.MiddleCenter);
            _riddleHint.color = UiKit.Muted;
            UiKit.Place(_riddleHint.rectTransform, Top, new Vector2(0f, -336f), new Vector2(1100f, 34f));
            for (int i = 0; i < _answers.Length; i++)
            {
                int index = i;
                _answers[i] = TextButton(_riddleScreen.transform, "", new Vector2(i % 2 == 0 ? -250f : 250f, i < 2 ? 242f : 146f), 480f, () => Answer(index));
                _answerLabels[i] = _answers[i].GetComponentInChildren<Text>();
            }

            TextButton(_riddleScreen.transform, "Walk away", new Vector2(0f, 30f), 300f, () => Answer(MostAnswers));
            Text warning = _kit.Label(_riddleScreen.transform, 24, TextAnchor.MiddleLeft);
            warning.color = UiKit.Muted;
            warning.text = "It hears only one answer.";
            UiKit.Place(warning.rectTransform, Bottom, new Vector2(330f, 54f), new Vector2(320f, 36f));
        }

        private void Answer(int index)
        {
            PlaySound(SoundKind.Choose);
            UpgradeChosen?.Invoke(index);
        }
    }
}
