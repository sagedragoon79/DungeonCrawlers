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

        private CombatSim _run;
        private HeroProgress[] _runHeroes;
        private int _keptGold;

        public readonly SaveData Data;

        /// <summary>The four heroes who enter the dungeon next. Nobody is in it twice.</summary>
        public readonly HeroProgress[] Party = new HeroProgress[CombatSim.PartySize];

        public Profile(SaveData data = null)
        {
            Data = data ?? new SaveData();
            Data.DeepestDepth = Math.Clamp(Data.DeepestDepth, 1, Depths.Max);
            Data.ChosenDepth = Math.Clamp(Data.ChosenDepth, 1, Data.DeepestDepth);
            foreach (HeroProgress hero in Data.Heroes) Enum.TryParse(hero.Class, out hero.Type);
            foreach (HeroClass heroClass in AllClasses)
                if (Find(heroClass, 1) == null) Data.Heroes.Add(NewHero(heroClass, 1));

            for (int i = 0; i < Party.Length && i < Data.Party.Count; i++)
            {
                HeroProgress saved = Known.FirstOrDefault(h => KeyOf(h) == Data.Party[i]);
                if (!Party.Contains(saved)) Party[i] = saved;
            }

            for (int i = 0; i < Party.Length; i++)
                if (Party[i] == null) Join(i, AllClasses[i]);
            RememberParty();
        }

        public int Gold => Data.Gold;

        /// <summary>Everyone who can be trained and equipped, with the party first.</summary>
        public IEnumerable<HeroProgress> Roster =>
            Party.Concat(Known.Except(Party).OrderBy(h => h.Type).ThenBy(h => h.Number));

        public string NameOf(HeroProgress hero)
        {
            string name = PrestigeOf(hero)?.Name ?? hero.Class;
            return hero.Number == 1 ? name : $"{name} {hero.Number}";
        }

        /// <summary>
        /// Who joins when a class is picked for a place: the first hero of that class who is not already in
        /// the party, or a new one. Picking the class that is there already moves on to its next hero.
        /// </summary>
        public HeroProgress Candidate(int slot, HeroClass heroClass)
        {
            HeroProgress current = Party[slot];
            if (current != null && current.Type == heroClass)
            {
                HeroProgress[] free = Known.Where(h => h.Type == heroClass && (h == current || !Party.Contains(h)))
                    .OrderBy(h => h.Number).ToArray();
                return free[(Array.IndexOf(free, current) + 1) % free.Length];
            }

            int number = 1;
            while (Party.Any(h => h != null && h.Type == heroClass && h.Number == number)) number++;
            return Find(heroClass, number) ?? NewHero(heroClass, number);
        }

        public void SetPartyMember(int slot, HeroClass heroClass)
        {
            Join(slot, heroClass);
            // Trying out parties must not fill the roster with heroes who never did anything.
            Data.Heroes.RemoveAll(h => h.Number > 1 && IsUntouched(h) && !Party.Contains(h));
            RememberParty();
        }

        public void ChangeDepth(int change) =>
            Data.ChosenDepth = Math.Clamp(Data.ChosenDepth + change, 1, Data.DeepestDepth);

        // Training hall

        public int SkillPoints(HeroProgress hero)
        {
            // Only what still exists counts as spent, so removing a skill from the game refunds it.
            return hero.Level - 1 - Skill.All.Sum(s => RankOf(hero.Skills, s.Id)) - Skill.TalentPoints * KnownTalents(hero).Count();
        }

        public int SkillRank(HeroProgress hero, Skill skill) => RankOf(hero.Skills, skill.Id);

        public bool CanLearn(HeroProgress hero, Skill skill) =>
            SkillPoints(hero) >= 1 && SkillRank(hero, skill) < skill.MaxRank;

        public bool Learn(HeroProgress hero, Skill skill)
        {
            if (!CanLearn(hero, skill)) return false;
            Raise(hero.Skills, skill.Id);
            return true;
        }

        /// <summary>The run upgrades a class can learn to start every run with.</summary>
        public static IEnumerable<Upgrade> Talents(HeroClass heroClass) => Upgrade.All.Where(u => u.Class == heroClass);

        public bool KnowsTalent(HeroProgress hero, Upgrade talent) => hero.Talents.Contains(talent.Name);

        public bool CanLearnTalent(HeroProgress hero, Upgrade talent) =>
            talent.Class == hero.Type && !KnowsTalent(hero, talent) && hero.Level >= Skill.TalentLevel &&
            SkillPoints(hero) >= Skill.TalentPoints;

        public bool LearnTalent(HeroProgress hero, Upgrade talent)
        {
            if (!CanLearnTalent(hero, talent)) return false;
            hero.Talents.Add(talent.Name);
            return true;
        }

        /// <summary>Gives back every skill point, for free, so trying something out is never a mistake.</summary>
        public void ForgetSkills(HeroProgress hero)
        {
            hero.Skills.Clear();
            hero.Talents.Clear();
        }

        /// <returns>Null until the hero has chosen one.</returns>
        public PrestigeClass PrestigeOf(HeroProgress hero)
        {
            PrestigeClass prestige = PrestigeClass.Find(hero.Prestige);
            return prestige != null && prestige.Class == hero.Type ? prestige : null;
        }

        public bool CanPrestige(HeroProgress hero) =>
            hero.Level >= HeroLevels.PrestigeLevel && PrestigeOf(hero) == null &&
            PrestigeClass.For(hero.Type).Count > 0;

        /// <summary>There is no way back from this choice.</summary>
        public bool ChoosePrestige(HeroProgress hero, PrestigeClass prestige)
        {
            if (prestige.Class != hero.Type || !CanPrestige(hero)) return false;
            hero.Prestige = prestige.Id;
            return true;
        }

        /// <summary>True when the training hall has something new to offer this hero.</summary>
        public bool CanTrain(HeroProgress hero) =>
            CanPrestige(hero) || Skill.All.Any(s => CanLearn(hero, s)) || Talents(hero.Type).Any(t => CanLearnTalent(hero, t));

        // Blacksmith

        public int GearRank(HeroProgress hero, Gear gear) => RankOf(hero.Gear, gear.Id);

        public bool CanForge(HeroProgress hero, Gear gear)
        {
            int rank = GearRank(hero, gear);
            return rank < gear.MaxRank && Gold >= Gear.CostAfter(rank);
        }

        public bool Forge(HeroProgress hero, Gear gear)
        {
            if (!CanForge(hero, gear)) return false;
            Data.Gold -= Gear.CostAfter(GearRank(hero, gear));
            Raise(hero.Gear, gear.Id);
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
            _runHeroes = Party.ToArray();
            _keptGold = 0;
            return _run = new CombatSim(config, seed, Party.Select(h => Prepare(h, config)).ToArray());
        }

        public HeroSetup Prepare(HeroProgress hero, SimConfig config)
        {
            HeroStats stats = config.StatsFor(hero.Type).Clone();
            PrestigeClass prestige = PrestigeOf(hero);
            prestige?.ApplyTo(stats);
            HeroLevels.Grow(stats, 1, hero.Level);
            foreach (Skill skill in Skill.All) skill.ApplyTo(stats, SkillRank(hero, skill));
            foreach (Gear gear in Gear.All) gear.ApplyTo(stats, GearRank(hero, gear));

            var setup = new HeroSetup(hero.Type, stats, prestige)
            {
                AutoCast = !hero.ManualCast, Level = hero.Level, Experience = hero.Experience
            };
            foreach (Upgrade talent in KnownTalents(hero))
            {
                talent.ApplyTo(stats);
                setup.KnownUpgrades.Add(talent);
            }

            return setup;
        }

        /// <summary>Turns auto-cast on or off for one hero, in the run and in every run after it.</summary>
        /// <param name="run">The latest run this profile started.</param>
        public void SetAutoCast(CombatSim run, int heroIndex, bool isOn)
        {
            if (run != _run) throw new ArgumentException("Only the latest run can be changed.", nameof(run));
            run.Heroes[heroIndex].AutoCast = isOn;
            _runHeroes[heroIndex].ManualCast = !isOn;
        }

        /// <summary>
        /// Keeps what a run has earned so far. Safe to call at any time and as often as needed, because
        /// each call only adds what is new.
        /// </summary>
        /// <param name="run">The latest run this profile started.</param>
        public void Keep(CombatSim run)
        {
            if (run != _run) throw new ArgumentException("Only the latest run can be kept.", nameof(run));
            if (run.IsPractice) return;

            int gold = (int)run.Gold;
            Data.Gold += gold - _keptGold;
            _keptGold = gold;

            for (int i = 0; i < _runHeroes.Length; i++)
            {
                _runHeroes[i].Level = run.Heroes[i].Level;
                _runHeroes[i].Experience = (int)run.Heroes[i].Experience;
            }

            if (run.Outcome == RunOutcome.Won)
                Data.DeepestDepth = Math.Clamp(run.Config.Depth + 1, Data.DeepestDepth, Depths.Max);
        }

        private void Join(int slot, HeroClass heroClass)
        {
            Party[slot] = Candidate(slot, heroClass);
            if (!Data.Heroes.Contains(Party[slot])) Data.Heroes.Add(Party[slot]);
        }

        private IEnumerable<Upgrade> KnownTalents(HeroProgress hero) => Talents(hero.Type).Where(t => KnowsTalent(hero, t));

        /// <summary>Leaves out heroes of a class this version of the game does not have. Their save data stays.</summary>
        private IEnumerable<HeroProgress> Known => Data.Heroes.Where(h => h.Class == h.Type.ToString());

        private HeroProgress Find(HeroClass heroClass, int number) =>
            Known.FirstOrDefault(h => h.Type == heroClass && h.Number == number);

        private static HeroProgress NewHero(HeroClass heroClass, int number) =>
            new HeroProgress { Class = heroClass.ToString(), Type = heroClass, Number = number };

        private static bool IsUntouched(HeroProgress hero) => hero.Level == 1 && hero.Experience == 0 && hero.Gear.Count == 0;

        private static string KeyOf(HeroProgress hero) => $"{hero.Class} {hero.Number}";

        private void RememberParty()
        {
            Data.Party.Clear();
            Data.Party.AddRange(Party.Select(KeyOf));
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
