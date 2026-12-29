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
        private const float QuestionWidth = 980f;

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
            // Lines of about the same length, so no word is left alone on the last one.
            float width = _riddleText.preferredWidth, lines = Mathf.Ceil(width / (QuestionWidth * 0.94f));
            _riddleText.rectTransform.sizeDelta = new Vector2(Mathf.Min(QuestionWidth, width / lines * 1.12f), 130f);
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
            GameObject middle = Middle(_riddleScreen);
            PixelFrame panel = _kit.Frame(middle.transform, "Riddle", _kit.Ui.Panel);
            UiKit.Place(panel.rectTransform, Centre, Vector2.zero, new Vector2(1140f, 700f));
            PixelImage face = _kit.Portrait(middle.transform, "Face");
            face.sprite = _kit.Art.StoneFace[1];
            UiKit.Place(face.rectTransform, Top, new Vector2(0f, -28f), new Vector2(160f, 168f));
            _riddleText = _kit.Label(middle.transform, 36, TextAnchor.MiddleCenter, true);
            _riddleText.color = UiKit.Gold;
            UiKit.Place(_riddleText.rectTransform, Top, new Vector2(0f, -204f), new Vector2(QuestionWidth, 130f));
            _riddleHint = _kit.Label(middle.transform, 26, TextAnchor.MiddleCenter);
            _riddleHint.color = UiKit.Muted;
            UiKit.Place(_riddleHint.rectTransform, Top, new Vector2(0f, -336f), new Vector2(1100f, 34f));
            for (int i = 0; i < _answers.Length; i++)
            {
                int index = i;
                _answers[i] = TextButton(middle.transform, "", new Vector2(i % 2 == 0 ? -250f : 250f, i < 2 ? 242f : 146f), 480f, () => Answer(index));
                _answerLabels[i] = _answers[i].GetComponentInChildren<Text>();
            }

            TextButton(middle.transform, "Walk away", new Vector2(0f, 30f), 300f, () => Answer(MostAnswers));
            Text warning = _kit.Label(middle.transform, 24, TextAnchor.MiddleLeft);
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
