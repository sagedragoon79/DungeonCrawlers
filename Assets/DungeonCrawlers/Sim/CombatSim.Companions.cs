using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Wolves and raised skeletons that hunt near their hero.
    public sealed partial class CombatSim
    {
        private const float CompanionRadius = 0.3f;

        private Companion[] _companions = Array.Empty<Companion>();

        public ReadOnlySpan<Companion> Companions => _companions;

        private void CallCompanions()
        {
            int count = 0;
            foreach (Hero hero in Heroes) count += hero.Stats.Companions;
            _companions = new Companion[count];
            int next = 0;
            for (int h = 0; h < PartySize; h++)
            {
                HeroStats stats = Heroes[h].Stats;
                for (int i = 0; i < stats.Companions; i++)
                {
                    Vector2 position = CompanionPost(h, next);
                    _companions[next++] = new Companion
                    {
                        Type = stats.Companion, HeroIndex = h, Position = position, PreviousPosition = position
                    };
                }
            }
        }

        /// <summary>Where a companion waits when there is nothing to hunt.</summary>
        private Vector2 CompanionPost(int heroIndex, int companionIndex)
        {
            float angle = companionIndex * 2.4f;
            return Heroes[heroIndex].Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 0.9f;
        }

        private void UpdateCompanions()
        {
            float speed = Config.CompanionSpeed * ScootSpeed * StepSeconds;
            bool someoneCrumbled = false;
            for (int c = 0; c < _companions.Length; c++)
            {
                ref Companion companion = ref _companions[c];
                Hero hero = Heroes[companion.HeroIndex];
                companion.Cooldown -= StepSeconds;
                if (companion.IsRaised && (companion.Life -= StepSeconds) <= 0f)
                {
                    someoneCrumbled = true;
                    if (companion.Type == CompanionType.Skeleton && Wears(hero, "necromancer"))
                        After(0f, companion.HeroIndex, companion.Position, Config.BonesRadius, hero.Stats.AutoDamage * Config.BonesDamage, Ailments.Hold);
                    continue;
                }

                bool strayed = Vector2.Distance(companion.Position, hero.Position) > Config.CompanionLeash;
                int prey = strayed ? -1 : NearestEnemy(companion.Position, Config.CompanionLeash);
                if (prey < 0)
                {
                    companion.Position = MoveTowards(companion.Position, CompanionPost(companion.HeroIndex, c), speed);
                    continue;
                }

                if (!Touches(_enemies[prey], companion.Position, CompanionRadius))
                {
                    companion.Position = MoveTowards(companion.Position, _enemies[prey].Position, speed);
                    continue;
                }

                if (companion.Cooldown > 0f) continue;
                companion.Cooldown = Config.CompanionCooldown;
                float strength = companion.Type == CompanionType.Mimic ? Config.TameMimicDamage : companion.IsBound ? MathF.Max(hero.Stats.CompanionDamage, Config.ServantDamage) : hero.Stats.CompanionDamage;
                float dealt = DamageEnemy(prey, hero.Stats.Damage * strength * PackStrength(hero), companion.HeroIndex);
                if (companion.IsRaised && !companion.IsBound) hero.SignatureTotal += dealt;
            }

            if (someoneCrumbled) _companions = Array.FindAll(_companions, c => !c.IsRaised || c.Life > 0f);
        }
    }
}
