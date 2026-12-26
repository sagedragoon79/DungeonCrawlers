using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// Everything the player owns between runs, and the rules for spending it. Buying returns false and
    /// changes nothing when it is not allowed.
    /// </summary>
    public sealed class Profile
    {
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        private readonly Dictionary<HeroClass, HeroProgress> _heroes = new Dictionary<HeroClass, HeroProgress>();
        private CombatSim _keptRun;
        private int _keptGold;

        public readonly SaveData Data;

        /// <summary>The four classes that enter the dungeon next.</summary>
        public readonly HeroClass[] Party = AllClasses.Take(CombatSim.PartySize).ToArray();

        public Profile(SaveData data = null)
        {
            Data = data ?? new SaveData();
            Data.DeepestDepth = Math.Clamp(Data.DeepestDepth, 1, Depths.Max);
            Data.ChosenDepth = Math.Clamp(Data.ChosenDepth, 1, Data.DeepestDepth);
            foreach (HeroClass heroClass in AllClasses)
            {
                HeroProgress progress = Data.Heroes.Find(h => h.Class == heroClass.ToString());
                if (progress == null)
                {
                    progress = new HeroProgress { Class = heroClass.ToString() };
                    Data.Heroes.Add(progress);
                }

                _heroes[heroClass] = progress;
            }

            for (int i = 0; i < Party.Length && i < Data.Party.Count; i++)
                if (Enum.TryParse(Data.Party[i], out HeroClass saved) && _heroes.ContainsKey(saved)) Party[i] = saved;
            RememberParty();
        }

        public int Gold => Data.Gold;

        public HeroProgress ProgressOf(HeroClass heroClass) => _heroes[heroClass];

        public void SetPartyMember(int slot, HeroClass heroClass)
        {
            Party[slot] = heroClass;
            RememberParty();
        }

        public void ChangeDepth(int change) =>
            Data.ChosenDepth = Math.Clamp(Data.ChosenDepth + change, 1, Data.DeepestDepth);

        // Training hall

        public int SkillPoints(HeroClass heroClass)
        {
            HeroProgress hero = ProgressOf(heroClass);
            // Only what still exists counts as spent, so removing a skill from the game refunds it.
            return hero.Level - 1 - Skill.All.Sum(s => RankOf(hero.Skills, s.Id)) - Skill.TalentPoints * KnownTalents(heroClass).Count();
        }

        public int SkillRank(HeroClass heroClass, Skill skill) => RankOf(ProgressOf(heroClass).Skills, skill.Id);

        public bool CanLearn(HeroClass heroClass, Skill skill) =>
            SkillPoints(heroClass) >= 1 && SkillRank(heroClass, skill) < skill.MaxRank;

        public bool Learn(HeroClass heroClass, Skill skill)
        {
            if (!CanLearn(heroClass, skill)) return false;
            Raise(ProgressOf(heroClass).Skills, skill.Id);
            return true;
        }

        /// <summary>The run upgrades a class can learn to start every run with.</summary>
        public static IEnumerable<Upgrade> Talents(HeroClass heroClass) => Upgrade.All.Where(u => u.Class == heroClass);

        public bool KnowsTalent(Upgrade talent) => ProgressOf(talent.Class).Talents.Contains(talent.Name);

        public bool CanLearnTalent(Upgrade talent) =>
            !KnowsTalent(talent) && ProgressOf(talent.Class).Level >= Skill.TalentLevel &&
            SkillPoints(talent.Class) >= Skill.TalentPoints;

        public bool LearnTalent(Upgrade talent)
        {
            if (!CanLearnTalent(talent)) return false;
            ProgressOf(talent.Class).Talents.Add(talent.Name);
            return true;
        }

        /// <summary>Gives back every skill point, for free, so trying something out is never a mistake.</summary>
        public void ForgetSkills(HeroClass heroClass)
        {
            ProgressOf(heroClass).Skills.Clear();
            ProgressOf(heroClass).Talents.Clear();
        }

        /// <returns>Null until the hero has chosen one.</returns>
        public PrestigeClass PrestigeOf(HeroClass heroClass)
        {
            PrestigeClass prestige = PrestigeClass.Find(ProgressOf(heroClass).Prestige);
            return prestige != null && prestige.Class == heroClass ? prestige : null;
        }

        public bool CanPrestige(HeroClass heroClass) =>
            ProgressOf(heroClass).Level >= HeroLevels.PrestigeLevel && PrestigeOf(heroClass) == null &&
            PrestigeClass.For(heroClass).Count > 0;

        /// <summary>There is no way back from this choice.</summary>
        public bool ChoosePrestige(PrestigeClass prestige)
        {
            if (!CanPrestige(prestige.Class)) return false;
            ProgressOf(prestige.Class).Prestige = prestige.Id;
            return true;
        }

        /// <summary>True when the training hall has something new to offer this hero.</summary>
        public bool CanTrain(HeroClass heroClass) =>
            CanPrestige(heroClass) || Skill.All.Any(s => CanLearn(heroClass, s)) || Talents(heroClass).Any(CanLearnTalent);

        // Blacksmith

        public int GearRank(HeroClass heroClass, Gear gear) => RankOf(ProgressOf(heroClass).Gear, gear.Id);

        public bool CanForge(HeroClass heroClass, Gear gear)
        {
            int rank = GearRank(heroClass, gear);
            return rank < gear.MaxRank && Gold >= Gear.CostAfter(rank);
        }

        public bool Forge(HeroClass heroClass, Gear gear)
        {
            if (!CanForge(heroClass, gear)) return false;
            Data.Gold -= Gear.CostAfter(GearRank(heroClass, gear));
            Raise(ProgressOf(heroClass).Gear, gear.Id);
            return true;
        }

        // Guild hall

        public int GuildRank(GuildUpgrade upgrade) => RankOf(Data.Guild, upgrade.Id);

        public bool CanBuy(GuildUpgrade upgrade)
        {
            int rank = GuildRank(upgrade);
            return rank < upgrade.MaxRank && Gold >= GuildUpgrade.CostAfter(rank);
        }

        public bool Buy(GuildUpgrade upgrade)
        {
            if (!CanBuy(upgrade)) return false;
            Data.Gold -= GuildUpgrade.CostAfter(GuildRank(upgrade));
            Raise(Data.Guild, upgrade.Id);
            return true;
        }

        // Runs

        /// <summary>Starts a run with the chosen party and depth.</summary>
        /// <param name="config">Changed by this call, so pass a new one each time.</param>
        public CombatSim StartRun(SimConfig config, int seed)
        {
            Depths.ApplyTo(config, Data.ChosenDepth);
            foreach (GuildUpgrade upgrade in GuildUpgrade.All) upgrade.ApplyTo(config, GuildRank(upgrade));
            return new CombatSim(config, seed, Party.Select(c => Prepare(c, config)).ToArray());
        }

        public HeroSetup Prepare(HeroClass heroClass, SimConfig config)
        {
            HeroProgress hero = ProgressOf(heroClass);
            HeroStats stats = config.StatsFor(heroClass).Clone();
            PrestigeClass prestige = PrestigeOf(heroClass);
            prestige?.ApplyTo(stats);
            HeroLevels.Grow(stats, 1, hero.Level);
            foreach (Skill skill in Skill.All) skill.ApplyTo(stats, SkillRank(heroClass, skill));
            foreach (Gear gear in Gear.All) gear.ApplyTo(stats, GearRank(heroClass, gear));

            var setup = new HeroSetup(heroClass, stats, prestige) { Level = hero.Level, Experience = hero.Experience };
            foreach (Upgrade talent in KnownTalents(heroClass))
            {
                talent.ApplyTo(stats);
                setup.KnownUpgrades.Add(talent);
            }

            return setup;
        }

        /// <summary>
        /// Keeps what a run has earned so far. Safe to call at any time and as often as needed, because
        /// each call only adds what is new.
        /// </summary>
        public void Keep(CombatSim run)
        {
            if (run.IsPractice) return;
            if (run != _keptRun)
            {
                _keptRun = run;
                _keptGold = 0;
            }

            int gold = (int)run.Gold;
            Data.Gold += gold - _keptGold;
            _keptGold = gold;

            foreach (Hero hero in run.Heroes)
            {
                HeroProgress progress = ProgressOf(hero.Class);
                progress.Level = hero.Level;
                progress.Experience = (int)hero.Experience;
            }

            if (run.Outcome == RunOutcome.Won)
                Data.DeepestDepth = Math.Clamp(run.Config.Depth + 1, Data.DeepestDepth, Depths.Max);
        }

        private IEnumerable<Upgrade> KnownTalents(HeroClass heroClass) => Talents(heroClass).Where(KnowsTalent);

        private void RememberParty()
        {
            Data.Party.Clear();
            Data.Party.AddRange(Party.Select(c => c.ToString()));
        }

        private static int RankOf(List<Rank> ranks, string id) => ranks.Find(r => r.Id == id)?.Value ?? 0;

        private static void Raise(List<Rank> ranks, string id)
        {
            Rank rank = ranks.Find(r => r.Id == id);
            if (rank == null) ranks.Add(rank = new Rank { Id = id });
            rank.Value++;
        }
    }
}
