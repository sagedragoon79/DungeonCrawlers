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

        /// <summary>Gold earned so far. The party keeps it whether it wins or loses.</summary>
        public float Gold { get; private set; }

        public int GemCount { get; private set; }
        public ReadOnlySpan<Gem> Gems => new ReadOnlySpan<Gem>(_gems, 0, GemCount);

        /// <summary>The upgrade cards on offer. They wait while a shrine has an <see cref="Offer"/>.</summary>
        public IReadOnlyList<UpgradeChoice> Choices => _choices;

        /// <summary>The run waits for <see cref="Choose"/>, because of upgrade cards, a shrine or a riddle.</summary>
        public bool IsChoosing => _choices.Count > 0 || Offer != null || Question != null;

        /// <summary>Answers a shrine or a riddle if one is waiting, and otherwise takes one of the <see cref="Choices"/>.</summary>
        public void Choose(int choiceIndex)
        {
            if (Offer != null)
            {
                Answer(choiceIndex);
                return;
            }

            if (Question != null)
            {
                AnswerRiddle(choiceIndex);
                return;
            }

            UpgradeChoice choice = _choices[choiceIndex];
            _choices.Clear();
            if (choice.PatronCard != null) Receive(choice.PatronCard);
            else Improve(choice);
            LevelUpIfReady();
        }

        private void Improve(in UpgradeChoice choice)
        {
            Hero hero = Heroes[choice.HeroIndex];
            float healthBefore = hero.Stats.MaxHealth;
            choice.Upgrade.ApplyTo(hero.Stats);
            hero.Upgrades[choice.Upgrade] = choice.NextLevel;
            GrowInto(hero, healthBefore);
            LearnFrom(choice.Upgrade);
        }

        private void DropGem(Vector2 position, int value)
        {
            // Ghosts can die inside a wall.
            if (Map != null) position = ClampToRoom(position, 0.3f);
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
                TeachHeroes(gem.Value);
                Emit(SimEventType.GemTaken, PartyPosition, Vector2.Zero, 0f, gem.Value);
                _gems[i] = _gems[--GemCount];
            }

            LevelUpIfReady();
        }

        /// <summary>Every standing hero learns the same. A fallen hero learns nothing until revived.</summary>
        private void TeachHeroes(int experience)
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.IsDown || hero.Level >= HeroLevels.Max) continue;
                hero.Experience += experience * Config.HeroExperienceScale * hero.Stats.Learning;
                while (hero.Level < HeroLevels.Max && hero.Experience >= HeroLevels.ExperienceForNext(hero.Level))
                {
                    hero.Experience -= HeroLevels.ExperienceForNext(hero.Level);
                    float healthBefore = hero.Stats.MaxHealth;
                    HeroLevels.Grow(hero.Stats, hero.Level, hero.Level + 1);
                    hero.Level++;
                    GrowInto(hero, healthBefore);
                    Emit(SimEventType.HeroLevelUp, hero.Position, Vector2.Zero, 1f, i);
                }

                if (hero.Level >= HeroLevels.Max) hero.Experience = 0f;
            }
        }

        private void LevelUpIfReady()
        {
            if (_freeCards > 0)
            {
                _freeCards--;
                OfferChoices();
                return;
            }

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
                    if (upgrade.Class != Heroes[h].Class || upgrade.IsQuestCard && !Config.UnlockedCards.Contains(upgrade)) continue;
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

            OfferPatronCard(OfferTechniqueCard());
        }
    }
}
