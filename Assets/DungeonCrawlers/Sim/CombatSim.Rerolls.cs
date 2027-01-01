using System;
using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    // Paying for other upgrade cards with the gold of this run.
    public sealed partial class CombatSim
    {
        /// <summary>Cards of this hero and upgrade were on offer already since the last choice.</summary>
        private readonly HashSet<(int hero, Upgrade upgrade)> _seenCards = new HashSet<(int hero, Upgrade upgrade)>();

        /// <summary>How many times upgrade cards were dealt, re-rolls included. Tells new cards from those already shown.</summary>
        public int CardsDealt { get; private set; }

        /// <summary>What every re-roll of the cards on offer costs. Stays the same until one of them is taken.</summary>
        public float RerollCost { get; private set; }

        /// <summary>For the cards on offer.</summary>
        public int RerollsLeft { get; private set; }

        /// <summary>In the whole run.</summary>
        public int Rerolls { get; private set; }

        /// <summary>In the whole run.</summary>
        public float GoldSpent { get; private set; }

        public bool CanReroll => _choices.Count > 0 && Offer == null && Question == null && RerollsLeft > 0 && RerollCost >= 1f;

        /// <summary>Swaps the upgrade cards on offer for others. The gold in town is never touched.</summary>
        /// <returns>False if the party cannot do that now.</returns>
        public bool Reroll()
        {
            if (!CanReroll) return false;
            RerollsLeft--;
            Rerolls++;
            // The last one takes what rounding would leave.
            float cost = RerollsLeft == 0 ? Gold : RerollCost;
            Gold -= cost;
            GoldSpent += cost;
            // Or the next coins would have to make up for it before they please a greedy charm.
            _goldAtStairs = Math.Min(_goldAtStairs, Gold);
            DealCards();
            return true;
        }

        /// <summary>Cards for a new level, or a free one.</summary>
        private void OfferChoices()
        {
            _seenCards.Clear();
            RerollsLeft = Config.RerollsPerOffer;
            RerollCost = Gold / Config.RerollsPerOffer;
            DealCards();
        }

        private void DealCards()
        {
            CardsDealt++;
            _choices.Clear();
            _available.Clear();
            for (int h = 0; h < PartySize; h++)
            {
                foreach (Upgrade upgrade in Upgrade.All)
                {
                    if (upgrade.Class != Heroes[h].Class || upgrade.IsQuestCard && !Config.UnlockedCards.Contains(upgrade)) continue;
                    Heroes[h].Upgrades.TryGetValue(upgrade, out int level);
                    if (level < Upgrade.MaxLevel) _available.Add(new UpgradeChoice(h, upgrade, level + 1));
                }
            }

            // Nobody pays for the same cards again, unless there are no others.
            List<UpgradeChoice> seen = _available.FindAll(c => _seenCards.Contains((c.HeroIndex, c.Upgrade)));
            _available.RemoveAll(c => _seenCards.Contains((c.HeroIndex, c.Upgrade)));
            DrawFrom(_available);
            DrawFrom(seen);
            OfferPatronCard(OfferTechniqueCard());
            foreach (UpgradeChoice choice in _choices)
                if (choice.Upgrade != null) _seenCards.Add((choice.HeroIndex, choice.Upgrade));
        }

        private void DrawFrom(List<UpgradeChoice> cards)
        {
            while (_choices.Count < Config.ChoicesPerLevel && cards.Count > 0)
            {
                int pick = (int)(_random.Next() * cards.Count);
                _choices.Add(cards[pick]);
                cards.RemoveAt(pick);
            }
        }
    }
}
