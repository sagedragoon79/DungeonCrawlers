using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // Knows which parts of the screen the bars, messages and buttons take up, so pointers in the fight can stay clear.
    public sealed partial class Hud
    {
        private readonly List<Graphic> _covers = new List<Graphic>();
        private readonly List<Rect> _covered = new List<Rect>();
        private readonly Vector3[] _corners = new Vector3[4];

        /// <summary>Everything shown over the fight right now, in screen pixels. The next call changes the same list.</summary>
        public List<Rect> FindCovered()
        {
            _covered.Clear();
            foreach (Graphic cover in _covers)
            {
                if (!cover.isActiveAndEnabled || cover is Text label && string.IsNullOrEmpty(label.text)) continue;
                // On an overlay canvas, these are screen pixels.
                cover.rectTransform.GetWorldCorners(_corners);
                _covered.Add(Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y));
            }

            return _covered;
        }

        private Text CoverButton(Text label)
        {
            _covers.Add(label.transform.parent.GetComponent<Image>());
            return label;
        }
    }
}
