using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What omens, oaths and the cards of patron gods do beyond changing numbers.
    public sealed partial class CombatSim
    {
        private const float MoonTickSeconds = 0.5f;
        private const float MoonRadius = 2.4f;

        /// <summary>Damage for each point of health restored under a Blood Moon.</summary>
        private const float MoonDamage = 2f;
        private const float MoonUndeadDamage = 4f;

        private const float StarSeconds = 3.5f;
        private const float StarReach = 6.5f;
        private const float StarRadius = 1.8f;

        /// <summary>Shares of an enemy's full health, so stars matter at every depth.</summary>
        private const float StarDamage = 0.5f;
        private const float StarBossDamage = 0.012f;

        /// <summary>A patron has one card on every second level-up.</summary>
        private const int LevelsPerPatronCard = 2;

        /// <summary>Separate, so rules do not change which enemies come.</summary>
        private readonly SimRandom _ruleRandom;
        private readonly int[] _patronLevels = new int[PatronCard.All.Count];
        private readonly List<PatronCard> _patronDraw = new List<PatronCard>();
        private readonly float[] _moonlight = new float[PartySize];

        // The dead do their work in the next step, when enemies can be looked up again.
        private readonly List<Vector2> _chills = new List<Vector2>();
        private readonly List<Vector2> _corpseBursts = new List<Vector2>();
        private readonly List<Vector2> _landedStars = new List<Vector2>();
        private Formation _formation;
        private bool _drillWaiting;
        private float _drillWait;
        private float _notYetWait;
        private float _nextMoonTick;
        private float _nextStar;
        private int _bloodlust;
        private float _bloodlustTime;
        private int _sinceBurst;
        private int _sinceHarvest;

        /// <summary>The omen, patron and oaths this run was started with.</summary>
        public IReadOnlyList<RunRule> Rules => Config.Rules;

        /// <summary>The god the party prays to, or null.</summary>
        public RunRule Patron { get; }

        /// <summary>0 for a card the party does not have.</summary>
        public int LevelOf(PatronCard card) => _patronLevels[(int)card.Kind];

        /// <summary>Can change at any moment; heroes walk to their new places. An oath can forbid all but one.</summary>
        public Formation Formation
        {
            get => Follows(RunRule.LongRoad) ? Formation.Snake : _formation;
            set
            {
                Formation before = Formation;
                _formation = value;
                if (Formation != before && LevelOf(PatronCardKind.BattleDrill) > 0) _drillWaiting = true;
            }
        }

        private bool Follows(RunRule rule) => Config.Rules.Contains(rule);

        private int LevelOf(PatronCardKind card) => _patronLevels[(int)card];

        /// <summary>Changes the heroes at the start of the run.</summary>
        private void BeginRules()
        {
            foreach (Hero hero in Heroes)
            {
                foreach (RunRule rule in Config.Rules) rule.ApplyTo(hero.Stats);
                hero.Health = hero.Stats.MaxHealth;
                KeepSilent(hero);
            }

            _nextStar = StarSeconds;
        }

        /// <summary>Shows the ability as never ready.</summary>
        private void KeepSilent(Hero hero)
        {
            if (Follows(RunRule.Silence)) hero.SignatureWait = hero.Stats.SignatureCooldown;
        }

        private void UpdateRules()
        {
            _notYetWait = MathF.Max(0f, _notYetWait - StepSeconds);
            _bloodlustTime -= StepSeconds;
            if (_bloodlustTime <= 0f) _bloodlust = 0;
            UseBattleDrill();
            UseCorpses();
            LandStars();
            if (Follows(RunRule.FallingStars)) CallStar();
            if (Follows(RunRule.BloodMoon)) ShineMoon();
        }

        // Omens

        /// <summary>A star aims at an enemy near the party, and otherwise at nothing much.</summary>
        private void CallStar()
        {
            _nextStar -= StepSeconds;
            if (_nextStar > 0f) return;
            _nextStar += StarSeconds;
            Vector2 aim = PartyPosition;
            int seen = 0;
            _grid.Query(PartyPosition, StarReach, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || Vector2.Distance(_enemies[i].Position, PartyPosition) > StarReach) continue;
                // Every enemy in reach is equally likely.
                if (_ruleRandom.Next() * ++seen < 1f) aim = _enemies[i].Position;
            }

            if (seen == 0) return;
            float damage = Config.EruptionDamage * (1f + Config.EnemyDamageGrowthPerWave * (Wave - 1));
            AddEruption(aim, StarRadius, damage, Config.EruptionWarningSeconds, HurtBy.Dungeon, DamageKind.Fire);
            _hazards[_hazardCount - 1].IsStar = true;
        }

        private void LandStars()
        {
            foreach (Vector2 star in _landedStars)
            {
                Emit(SimEventType.RuleStruck, star, Vector2.Zero, StarRadius, RuleIndex(RunRule.FallingStars));
                _grid.Query(star, StarRadius + MaxEnemyRadius, _nearby);
                foreach (int i in _nearby)
                    if (Touches(_enemies[i], star, StarRadius)) Smite(i, _enemies[i].MaxHealth * (_enemies[i].IsBoss ? StarBossDamage : StarDamage));
            }

            _landedStars.Clear();
        }

        private void ShineMoon()
        {
            _nextMoonTick -= StepSeconds;
            if (_nextMoonTick > 0f) return;
            _nextMoonTick += MoonTickSeconds;
            for (int h = 0; h < PartySize; h++)
            {
                float healed = _moonlight[h];
                _moonlight[h] = 0f;
                if (healed <= 0f) continue;
                bool burned = false;
                Vector2 centre = Heroes[h].Position;
                _grid.Query(centre, MoonRadius + MaxEnemyRadius, _nearby);
                foreach (int i in _nearby)
                {
                    if (_enemies[i].Health <= 0f || !Touches(_enemies[i], centre, MoonRadius)) continue;
                    Smite(i, healed * (Config.StatsFor(_enemies[i].Type).IsUndead ? MoonUndeadDamage : MoonDamage));
                    burned = true;
                }

                if (burned) Emit(SimEventType.RuleStruck, centre, Vector2.Zero, MoonRadius, RuleIndex(RunRule.BloodMoon));
            }
        }

        // Patron cards

        /// <summary>Puts a card of the patron in place of one of the others.</summary>
        /// <param name="spared">The card that leads to a team technique, or -1. The gods do not come between friends.</param>
        private void OfferPatronCard(int spared)
        {
            if (Patron == null || Level % LevelsPerPatronCard != 0) return;
            _patronDraw.Clear();
            foreach (PatronCard card in PatronCard.All)
                if (card.Patron == Patron && LevelOf(card) < PatronCard.MaxLevel && card.WorksUnder(Config.Rules)) _patronDraw.Add(card);
            if (_patronDraw.Count == 0) return;

            PatronCard drawn = _patronDraw[(int)(_ruleRandom.Next() * _patronDraw.Count)];
            var choice = new UpgradeChoice(drawn, LevelOf(drawn) + 1);
            if (_choices.Count < Config.ChoicesPerLevel)
            {
                _choices.Add(choice);
                return;
            }

            int place = (int)(_ruleRandom.Next() * (spared < 0 ? _choices.Count : _choices.Count - 1));
            if (spared >= 0 && place >= spared) place++;
            if (place < _choices.Count) _choices[place] = choice;
        }

        /// <summary>Gives the party one more level of a card right away.</summary>
        public void Receive(PatronCard card)
        {
            int before = LevelOf(card), after = Math.Min(PatronCard.MaxLevel, before + 1);
            _patronLevels[(int)card.Kind] = after;
            if (card.Kind == PatronCardKind.StickyFingers)
                Config.GoldScale *= (1f + PatronCard.StickyGold(after)) / (1f + PatronCard.StickyGold(before));
        }

        private void CountKill(in Enemy dead)
        {
            if (Follows(RunRule.Giants) && dead.Trait != ChampionTrait.None) Drop(PickupType.Coins, dead.Position);

            int lust = LevelOf(PatronCardKind.Bloodlust);
            if (lust > 0)
            {
                _bloodlust = Math.Min(_bloodlust + 1, PatronCard.BloodlustKills(lust));
                _bloodlustTime = PatronCard.BloodlustSeconds;
            }

            if (LevelOf(PatronCardKind.GraveChill) > 0) _chills.Add(dead.Position);
            int burst = LevelOf(PatronCardKind.CorpseBurst);
            if (burst > 0 && ++_sinceBurst >= PatronCard.BurstEvery(burst))
            {
                _sinceBurst = 0;
                _corpseBursts.Add(dead.Position);
            }

            int harvest = LevelOf(PatronCardKind.SoulHarvest);
            if (harvest == 0 || ++_sinceHarvest < PatronCard.HarvestEvery) return;
            _sinceHarvest = 0;
            foreach (Hero hero in Heroes) Heal(hero, hero.Stats.MaxHealth * PatronCard.HarvestShare(harvest));
            Emit(SimEventType.PatronHelped, PartyPosition, Vector2.Zero, 2f, (int)PatronCardKind.SoulHarvest);
        }

        private void UseCorpses()
        {
            float seconds = PatronCard.ChillSeconds(LevelOf(PatronCardKind.GraveChill));
            foreach (Vector2 corpse in _chills)
            {
                _grid.Query(corpse, PatronCard.ChillRadius + MaxEnemyRadius, _nearby);
                foreach (int i in _nearby)
                    if (Touches(_enemies[i], corpse, PatronCard.ChillRadius)) _enemies[i].SlowTime = MathF.Max(_enemies[i].SlowTime, seconds);
            }

            foreach (Vector2 corpse in _corpseBursts)
            {
                Emit(SimEventType.PatronHelped, corpse, Vector2.Zero, PatronCard.BurstRadius, (int)PatronCardKind.CorpseBurst);
                SmiteAround(corpse, PatronCard.BurstRadius, PatronCard.BurstDamage * PartyPower, 0f);
            }

            _chills.Clear();
            _corpseBursts.Clear();
        }

        private void UseBattleDrill()
        {
            _drillWait = MathF.Max(0f, _drillWait - StepSeconds);
            if (!_drillWaiting) return;
            _drillWaiting = false;
            if (_drillWait > 0f) return;
            _drillWait = PatronCard.DrillSeconds;
            Emit(SimEventType.PatronHelped, PartyPosition, Vector2.Zero, PatronCard.DrillRadius, (int)PatronCardKind.BattleDrill);
            SmiteAround(PartyPosition, PatronCard.DrillRadius,
                PatronCard.DrillDamage(LevelOf(PatronCardKind.BattleDrill)) * PartyPower, PatronCard.DrillPush);
        }

        /// <returns>True if the blow hits nothing but smoke.</returns>
        private bool Misses(int heroIndex)
        {
            int level = LevelOf(PatronCardKind.SmokeAndMirrors);
            if (level == 0 || _ruleRandom.Next() >= PatronCard.SmokeChance(level)) return false;
            Emit(SimEventType.PatronHelped, Heroes[heroIndex].Position, Vector2.Zero, 0.7f, (int)PatronCardKind.SmokeAndMirrors);
            return true;
        }

        /// <returns>True if the hero stays on their feet after a deadly blow.</returns>
        private bool CheatsDeath(int heroIndex)
        {
            int level = LevelOf(PatronCardKind.NotYet);
            if (level == 0 || _notYetWait > 0f) return false;
            _notYetWait = PatronCard.NotYetSeconds(level);
            Hero hero = Heroes[heroIndex];
            hero.Health = hero.Stats.MaxHealth * PatronCard.NotYetHealth;
            Emit(SimEventType.DeathCheated, hero.Position, Vector2.Zero, 1.5f, heroIndex);
            return true;
        }

        private static bool IsAtBay(Hero hero) => hero.Health < hero.Stats.MaxHealth * PatronCard.LastStandBelow;

        private float LastStand(Hero hero) => IsAtBay(hero) ? PatronCard.LastStandShare(LevelOf(PatronCardKind.LastStand)) : 0f;

        /// <summary>How much more damage the patron's cards let a hero do to an enemy.</summary>
        private float PatronDamage(Hero hero, in Enemy enemy) => 1f + LastStand(hero) +
            (enemy.Health > enemy.MaxHealth * PatronCard.Unhurt ? PatronCard.FirstBloodDamage(LevelOf(PatronCardKind.FirstBlood)) : 0f);

        private void MaybeDouble(Hero hero)
        {
            int level = LevelOf(PatronCardKind.DoubleOrNothing);
            if (level == 0 || _ruleRandom.Next() >= PatronCard.DoubleChance(level)) return;
            hero.SignatureWait = 0f;
            Emit(SimEventType.PatronHelped, hero.Position, Vector2.Zero, 1.2f, (int)PatronCardKind.DoubleOrNothing);
        }

        // Shared

        /// <summary>The average strength of the heroes, for things that belong to nobody.</summary>
        private float PartyPower
        {
            get
            {
                float power = 0f;
                foreach (Hero hero in Heroes) power += hero.Stats.Power;
                return power / PartySize;
            }
        }

        private void SmiteAround(Vector2 centre, float radius, float damage, float push)
        {
            _grid.Query(centre, radius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || !Touches(_enemies[i], centre, radius)) continue;
                if (push > 0f) Push(ref _enemies[i], centre, push);
                Smite(i, damage);
            }
        }

        /// <summary>Hurts an enemy without a hero to thank for it, so nothing of a hero's adds to the damage.</summary>
        private void Smite(int index, float damage)
        {
            ref Enemy enemy = ref _enemies[index];
            if (enemy.Health <= 0f) return;
            enemy.Health -= damage * BossOpenness(enemy);
            if (enemy.Health > 0f) Emit(SimEventType.EnemyHit, enemy.Position, Vector2.Zero, 0f, enemy.Id);
        }

        private static int RuleIndex(RunRule rule)
        {
            for (int i = 0; i < RunRule.All.Count; i++)
                if (RunRule.All[i] == rule) return i;
            return -1;
        }
    }
}
