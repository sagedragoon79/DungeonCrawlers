using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>What a Loaded Die shows. It lasts for one floor.</summary>
    public enum DieFace
    {
        Damage,
        Speed,
        Crits,
        Guard
    }

    // Charms, the wild cards among the gear.
    public sealed partial class CombatSim
    {
        /// <summary>Looking for a good moment costs time, so a shell only tries now and then.</summary>
        private const float CopycatPause = 0.5f;

        private float _goldAtStairs;
        private bool _mapIsRead;

        /// <summary>Below one while a shell repeats an ability. What the ability leaves on the floor keeps it.</summary>
        private float _castStrength = 1f;

        private void BeginFloorCharms()
        {
            _goldAtStairs = Gold;
            _floorTime = 0f;
            _cinders.Clear();
            _mapIsRead = false;
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.Stats.LoadedDie <= 0f) continue;
                hero.Die = (DieFace)(int)(_gearRandom.Next() * 4f);
                hero.DieIsNew = true;
            }
        }

        private void UpdateCharms()
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.DieIsNew)
                {
                    hero.DieIsNew = false;
                    Emit(SimEventType.DieRolled, hero.Position, Vector2.Zero, 1f, i);
                }

                if (hero.IsDown)
                {
                    hero.GhostTime = MathF.Max(0f, hero.GhostTime - StepSeconds);
                    continue;
                }

                hero.GhostTime = 0f;
                if (hero.Stats.FrogsPerMinute > 0f && (hero.FrogWait -= StepSeconds) <= 0f && MakeFrog(i)) hero.FrogWait = 60f / hero.Stats.FrogsPerMinute;
                if (hero.Stats.Copycat <= 0f || (hero.CopycatWait -= StepSeconds) > 0f) continue;
                hero.CopycatWait = Repeat(i) ? Config.CopycatSeconds : CopycatPause;
            }
        }

        // What makes a hero stronger

        private bool DieShows(Hero hero, DieFace face) => hero.Stats.LoadedDie > 0f && hero.Die == face;

        private float CharmDamage(Hero hero)
        {
            HeroStats stats = hero.Stats;
            float factor = 1f + stats.CursedDoll;
            if (DieShows(hero, DieFace.Damage)) factor *= 1f + stats.LoadedDie;
            if (stats.GreedyCoin > 0f) factor *= 1f + stats.GreedyCoin * Greed;
            if (stats.Momentum > 0f && _isWalking) factor *= 1f + stats.Momentum;
            return factor;
        }

        /// <summary>From 0 to 1 with the gold of this floor.</summary>
        public float Greed => Math.Clamp((Gold - _goldAtStairs) / (Config.GreedyGold * Config.GoldScale), 0f, 1f);

        private float CharmHaste(Hero hero) => DieShows(hero, DieFace.Speed) ? hero.Stats.LoadedDie : 0f;

        private float CharmCrits(Hero hero) => DieShows(hero, DieFace.Crits) ? hero.Stats.LoadedDie * Config.DieCritShare : 0f;

        private float ShieldFromDie(Hero hero, float damage) =>
            DieShows(hero, DieFace.Guard) ? Block(hero, damage, 1f - hero.Stats.LoadedDie * Config.DieGuardShare) : damage;

        private float TornMapGold
        {
            get
            {
                float best = 0f;
                foreach (Hero hero in Heroes) best = MathF.Max(best, hero.Stats.TornMap);
                return 1f + best;
            }
        }

        // What they do by themselves

        private bool MakeFrog(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            int prey = -1;
            _grid.Query(hero.Position, Config.FrogReach, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.Health <= 0f || enemy.IsBig || enemy.IsAsleep || enemy.FrogTime > 0f || enemy.Trait != ChampionTrait.None) continue;
                if (!Touches(enemy, hero.Position, Config.FrogReach)) continue;
                // The most dangerous one. A harmless frog out of a slime would be a waste.
                if (prey < 0 || enemy.Damage > _enemies[prey].Damage) prey = i;
            }

            if (prey < 0) return false;
            _enemies[prey].FrogTime = Config.FrogSeconds;
            _enemies[prey].Action = EnemyAction.Walk;
            Emit(SimEventType.FrogMade, _enemies[prey].Position, Vector2.Zero, _enemies[prey].Radius, heroIndex);
            return true;
        }

        /// <summary>Uses the button of another hero for them, with less strength and without making them wait.</summary>
        private bool Repeat(int wearer)
        {
            if (Follows(RunRule.Silence)) return false;
            int first = (int)(_gearRandom.Next() * PartySize);
            for (int i = 0; i < PartySize; i++)
            {
                int index = (first + i) % PartySize;
                Hero hero = Heroes[index];
                // Someone who is still busy with their ability would lose the rest of it, and nobody likes to leap without warning.
                if (index == wearer || hero.IsDown || hero.LeapTime > 0f || hero.SignatureTime > 0f) continue;
                if (hero.Stats.Signature == Signature.Leap || hero.Stats.Signature == Signature.Encore || !WorthCasting(hero)) continue;
                float share = MathF.Min(1f, Heroes[wearer].Stats.Copycat), total = hero.SignatureTotal;
                bool done = CastWeaker(index, share);
                hero.SignatureTotal = total;
                if (!done) continue;
                Emit(SimEventType.AbilityCopied, Heroes[wearer].Position, hero.Position - Heroes[wearer].Position, 1f, wearer);
                return true;
            }

            return false;
        }

        /// <returns>False if there was nothing to use the ability on.</returns>
        private bool CastWeaker(int heroIndex, float share)
        {
            HeroStats stats = Heroes[heroIndex].Stats;
            float damage = stats.SignatureDamage, heal = stats.SignatureHeal, seconds = stats.SignatureDuration;
            // Whatever neither hurts nor heals is shorter instead.
            if (damage <= 0f && heal <= 0f) stats.SignatureDuration *= share;
            stats.SignatureDamage *= share;
            stats.SignatureHeal *= share;
            _castStrength = share;
            bool done = Cast(heroIndex);
            _castStrength = 1f;
            stats.SignatureDamage = damage;
            stats.SignatureHeal = heal;
            stats.SignatureDuration = seconds;
            return done;
        }

        private void MaybeTame(Chest chest)
        {
            for (int i = 0; i < PartySize; i++)
            {
                if (Heroes[i].IsDown || Heroes[i].Stats.TameMimic <= 0f || _gearRandom.Next() >= Heroes[i].Stats.TameMimic) continue;
                Array.Resize(ref _companions, _companions.Length + 1);
                _companions[_companions.Length - 1] = new Companion
                {
                    Type = CompanionType.Mimic, HeroIndex = i, Position = chest.Position, PreviousPosition = chest.Position,
                    IsRaised = true, IsBound = true, Life = Config.TameMimicSeconds
                };
                Emit(SimEventType.MimicTamed, chest.Position, Vector2.Zero, 1f, i);
                return;
            }
        }

        private void MaybePop(Vector2 position)
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.IsDown || hero.Stats.PopperSeconds <= 0f || ++hero.PopperKills < Config.PopperKills) continue;
                hero.PopperKills = 0;
                StopTime(position, Config.PopperRadius, hero.Stats.PopperSeconds);
                Emit(SimEventType.PopperBurst, position, Vector2.Zero, Config.PopperRadius, i);
            }
        }

        /// <summary>A Torn Map shows the way into one hidden room of the floor.</summary>
        private void ReadTornMap()
        {
            if (_mapIsRead || Map == null) return;
            _mapIsRead = true;
            if (!Array.Exists(Heroes, h => h.Stats.TornMap > 0f)) return;
            for (int i = 0; i < Map.Doors.Count; i++)
            {
                MapDoor door = Map.Doors[i];
                if (!door.IsSecret || door.IsFound) continue;
                door.IsFound = door.OtherEnd.IsFound = true;
                SecretsFound++;
                Emit(SimEventType.SecretFound, door.Position, Vector2.Zero, 1f, i);
                return;
            }
        }

        /// <summary>
        /// A Red String ties its wearer to the next hero, and a blow against either of them hurts both. It never kills the
        /// one who only shares the blow.
        /// </summary>
        /// <returns>What is left for the hero who was hit.</returns>
        private float ShareBlow(int heroIndex, float damage, HurtBy source)
        {
            for (int i = 0; i < PartySize; i++)
            {
                if (Heroes[i].IsDown || Heroes[i].Stats.RedString <= 0f) continue;
                int next = NextStanding(i);
                if (next == i || i != heroIndex && next != heroIndex) continue;
                Hero other = Heroes[i == heroIndex ? next : i];
                damage = Block(Heroes[i], damage, 1f - MathF.Min(0.5f, Heroes[i].Stats.RedString));
                float taken = Math.Clamp(damage * 0.5f, 0f, MathF.Max(0f, other.Health - 1f));
                other.LoseHealth(taken, source);
                return damage - taken;
            }

            return damage;
        }

        private int NextStanding(int heroIndex)
        {
            for (int i = 1; i < PartySize; i++)
                if (!Heroes[(heroIndex + i) % PartySize].IsDown) return (heroIndex + i) % PartySize;
            return heroIndex;
        }
    }
}
