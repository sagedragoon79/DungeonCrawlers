using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What a shrine offers, on the same cards as upgrades.
    public sealed partial class Menus
    {
        /// <summary>The shrine whose offer is on the cards, or null when they show upgrades.</summary>
        private Shrine _shownShrine;

        public void ShowOffer(CombatSim sim)
        {
            Shrine shrine = sim.Offer;
            if (_open == _upgradeScreen && _shownShrine == shrine) return;
            _shownShrine = shrine;
            bool isAltar = shrine.Kind == ShrineKind.Altar;
            SetRibbon(_upgradeTitle, isAltar ? "Choose a blessing for this run" : "The idol offers cursed gold");
            for (int i = 0; i < _upgrades.Length; i++)
            {
                bool offered = i < (isAltar ? shrine.Blessings.Count : sim.Config.Bargains.Length + 1);
                _upgrades[i].Button.gameObject.SetActive(offered);
                if (!offered) continue;
                _upgrades[i].Hint.text = "";
                if (isAltar) ShowBlessing(_upgrades[i], shrine.Blessings[i]);
                else if (i == 0) ShowCard(_upgrades[i], _kit.Art.SpentIdol, "Leave it alone", UiKit.Muted, "No curse", "The idol goes back to sleep.");
                else ShowBargain(_upgrades[i], sim, i - 1);
            }

            _reroll.gameObject.SetActive(false);
            DealCards();
        }

        private void ShowBlessing(Card card, Blessing blessing) =>
            ShowCard(card, _kit.Art.Blessings[(int)blessing.Kind], blessing.Name, ShrineInfo.ColorOf(blessing.Kind),
                "For the whole party", blessing.Description);

        private void ShowBargain(Card card, CombatSim sim, int index)
        {
            Bargain bargain = sim.Config.Bargains[index];
            int curses = sim.CursesOf(bargain);
            ShowCard(card, index == 0 ? _kit.Art.Pickups[(int)PickupType.Coins] : _kit.Art.GoldenChest, bargain.Name, UiKit.Gold,
                ShrineInfo.CountCurses(curses), ShrineInfo.Describe(bargain.Gold, curses, sim.Config));
            if (curses == bargain.Curses) return;
            card.Hint.color = HeroInfo.For(HeroClass.Warlock).Color;
            card.Hint.text = "The Warlock carries one curse\nat no cost";
        }

        private static void ShowCard(Card card, Sprite picture, string title, Color color, string subtitle, string body)
        {
            card.Portrait.sprite = picture;
            card.Title.text = title;
            card.Title.color = color;
            card.Subtitle.text = subtitle;
            card.Body.text = body;
        }
    }
}
