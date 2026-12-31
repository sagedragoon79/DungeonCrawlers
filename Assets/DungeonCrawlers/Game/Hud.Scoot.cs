using System;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The button for a short burst of speed. It sits beside the abilities, where the right thumb can reach it while the left one steers.
    public sealed partial class Hud
    {
        /// <summary>From the bottom right corner, above the formation button and clear of the small Auto buttons.</summary>
        private static readonly Vector2 ScootPlace = new Vector2(-386f, 114f);
        private static readonly Color ScootColor = new Color(0.45f, 1f, 0.75f);

        private Image _scootRing;
        private Image _scootBoot;
        private Image _scootShade;
        private Text _scootName;

        public event Action ScootClicked;

        private void BuildScoot()
        {
            PixelImage face = RoundButton("Scoot", ScootPlace, () => ScootClicked?.Invoke(), out _scootShade, out _scootRing, out _scootName);
            _scootBoot = _kit.Portrait(face.transform, "Boot");
            _scootBoot.sprite = _kit.Ui.Icon("Scoot");
            UiKit.Place(_scootBoot.rectTransform, Vector2.one * 0.5f, new Vector2(0f, 12f), Vector2.one * 56f);
            _scootBoot.transform.SetSiblingIndex(0);
            _scootName.text = "Scoot";
            _scootName.fontSize = 22;
            _scootName.rectTransform.anchoredPosition = new Vector2(0f, -24f);
        }

        private void DrawScoot(CombatSim sim)
        {
            bool isBright = sim.ScootReady || sim.IsScooting;
            _scootRing.color = sim.IsScooting ? Color.white : isBright ? ScootColor : Color.Lerp(ScootColor, UiKit.Ink, 0.6f);
            _scootName.color = isBright ? Color.white : UiKit.Muted;
            SizeShade(_scootShade);
            _scootShade.fillAmount = sim.IsScooting ? 0f : Mathf.Clamp01(sim.ScootWait / (sim.Config.ScootCooldown - sim.Config.ScootSeconds));
        }
    }
}
