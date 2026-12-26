using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Gems, levels and the choice of upgrades.
    public sealed partial class CombatSim
    {
        private const float GemSpeed = 13f;
        private const float GemCollectDistance = 0.5f;

        private readonly Gem[] _gems;
        private readonly List<UpgradeChoice> _choices = new List<UpgradeChoice>();
        private readonly List<UpgradeChoice> _available = new List<UpgradeChoice>();

        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public int ExperienceForNextLevel => Config.FirstLevelExperience + Config.ExtraExperiencePerLevel * (Level - 1);

        public int GemCount { get; private set; }
        public ReadOnlySpan<Gem> Gems => new ReadOnlySpan<Gem>(_gems, 0, GemCount);

        /// <summary>The cards on offer. While there are any, the run waits for <see cref="Choose"/>.</summary>
        public IReadOnlyList<UpgradeChoice> Choices => _choices;
        public bool IsChoosing => _choices.Count > 0;

        public void Choose(int choiceIndex)
        {
            UpgradeChoice choice = _choices[choiceIndex];
            Hero hero = Heroes[choice.HeroIndex];
            float healthBefore = hero.Stats.MaxHealth;
            choice.Upgrade.ApplyTo(hero.Stats);
            hero.Upgrades[choice.Upgrade] = choice.NextLevel;
            Heal(hero, hero.Stats.MaxHealth - healthBefore);

            _choices.Clear();
            LevelUpIfReady();
        }

        private void DropGem(Vector2 position, int value)
        {
            if (GemCount == _gems.Length)
            {
                // Too many on the floor: enrich one instead of losing the experience.
                _gems[(int)(_random.Next() * GemCount)].Value += value;
                return;
            }

            _gems[GemCount++] = new Gem { Position = position, PreviousPosition = position, Value = value };
        }

        private void CollectGems()
        {
            for (int i = GemCount - 1; i >= 0; i--)
            {
                ref Gem gem = ref _gems[i];
                float distance = Vector2.Distance(gem.Position, PartyPosition);
                gem.IsPulled |= distance <= Config.PickupRadius;
                if (!gem.IsPulled) continue;

                gem.Position = MoveTowards(gem.Position, PartyPosition, GemSpeed * StepSeconds);
                if (distance > GemCollectDistance) continue;
                Experience += gem.Value;
                _gems[i] = _gems[--GemCount];
            }

            LevelUpIfReady();
        }

        private void LevelUpIfReady()
        {
            if (Experience < ExperienceForNextLevel) return;
            Experience -= ExperienceForNextLevel;
            Level++;
            Emit(SimEventType.LevelUp, PartyPosition, Vector2.Zero, 2f, 0);
            OfferChoices();
        }

        private void OfferChoices()
        {
            _available.Clear();
            for (int h = 0; h < PartySize; h++)
            {
                foreach (Upgrade upgrade in Upgrade.All)
                {
                    if (upgrade.Class != Heroes[h].Class) continue;
                    Heroes[h].Upgrades.TryGetValue(upgrade, out int level);
                    if (level < Upgrade.MaxLevel) _available.Add(new UpgradeChoice(h, upgrade, level + 1));
                }
            }

            while (_choices.Count < Config.ChoicesPerLevel && _available.Count > 0)
            {
                int pick = (int)(_random.Next() * _available.Count);
                _choices.Add(_available[pick]);
                _available.RemoveAt(pick);
            }
        }
    }
}
