using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// Everything the player owns between runs, and the rules for spending it. Buying returns false and
    /// changes nothing when it is not allowed.
    /// </summary>
    public sealed partial class Profile
    {
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        /// <summary>A new player begins with these, one for each place in the party.</summary>
        private static readonly HeroClass[] Starters = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        private const int OfferCount = 3;

        /// <summary>However deep they are found, new heroes still have most of the levels ahead of them.</summary>
        private const int MaxRecruitLevel = 15;

        private const int FirstPrestigeChange = 10000;
        private const int DearestPrestigeChange = 100000;

        /// <summary>There is one hero of every race and class to find.</summary>
        public static int HeroesInTheWorld => AllClasses.Length * Race.All.Count;

        private readonly SimRandom _random;
        private CombatSim _run;
        private HeroProgress _captive;
        private bool _captiveKept;
        private bool _offersRenewed;
        private HeroProgress[] _runHeroes;
        private int _keptGold;
        private int _keptStones;

        public readonly SaveData Data;

        /// <summary>The four heroes who enter the dungeon next. Nobody is in it twice.</summary>
        public readonly HeroProgress[] Party = new HeroProgress[CombatSim.PartySize];

        /// <param name="seed">Decides who comes to the tavern.</param>
        public Profile(SaveData data = null, int seed = 1)
        {
            bool isNew = data == null || data.Version < SaveData.CurrentVersion;
            _random = new SimRandom(seed);
            _fortune = new SimRandom(seed ^ 0x57A2);
            Data = data ?? new SaveData();
            Data.DeepestDepth = Math.Clamp(Data.DeepestDepth, 1, Depths.Max);
            Data.ChosenDepth = Math.Clamp(Data.ChosenDepth, 1, Data.DeepestDepth);
            foreach (HeroProgress hero in Data.Heroes) Recognise(hero);
            // Nobody loses a hero they could already play: old saves had the first of every class.
            foreach (HeroClass heroClass in Data.Version < SaveData.CurrentVersion ? AllClasses : Starters)
                if (!Known.Any(h => h.Type == heroClass)) AddHero(new HeroProgress { Class = heroClass.ToString(), Type = heroClass });
            foreach (HeroProgress hero in Known)
                if (string.IsNullOrEmpty(hero.Race)) SetRace(hero, RaceForVeteran(hero));
            if (!Data.HasTwelveSlots) StartOverWithGear();
            Data.Version = SaveData.CurrentVersion;

            foreach (HeroProgress offer in Data.Offers) Recognise(offer);
            Data.Offers.RemoveAll(o => !IsKnown(o) || Race.Find(o.Race) == null || IsTaken(o.Type, o.People));
            if (isNew) RenewOffers();
            LoadRules();

            for (int i = 0; i < Party.Length && i < Data.Party.Count; i++)
            {
                HeroProgress saved = Known.FirstOrDefault(h => KeyOf(h) == Data.Party[i]);
                if (!Party.Contains(saved)) Party[i] = saved;
            }

            for (int i = 0; i < Party.Length; i++)
                if (Party[i] == null)
                    Party[i] = Known.OrderBy(h => h.Type == Starters[i] ? 0 : 1).First(h => !Party.Contains(h));
            RememberParty();
        }

        public int Gold => Data.Gold;

        /// <summary>Everyone who can be trained and equipped, with the party first.</summary>
        public IEnumerable<HeroProgress> Roster =>
            Party.Concat(Known.Except(Party).OrderBy(h => h.Type).ThenBy(h => h.Number));

        public int HeroCount => Known.Count();

        public int CountOf(HeroClass heroClass) => Known.Count(h => h.Type == heroClass);

        public static string NameOf(HeroProgress hero) => hero.People.NameFor(hero.Type);

        /// <summary>Such as "Elf Ranger", or "Elf Beastmaster" after a prestige.</summary>
        public string TitleOf(HeroProgress hero) => $"{hero.People.Name} {PrestigeOf(hero)?.Name ?? hero.Class}";

        /// <summary>
        /// Who joins when a class is picked for a place: the strongest hero of that class who is not already
        /// in the party, or null. Picking the class that is there already moves on to its next hero.
        /// </summary>
        public HeroProgress Candidate(int slot, HeroClass heroClass)
        {
            HeroProgress current = Party[slot];
            HeroProgress[] free = Known.Where(h => h.Type == heroClass && (h == current || !Party.Contains(h)))
                .OrderByDescending(h => h.Level).ThenBy(h => h.Number).ToArray();
            // Someone who is not in the list has index -1, so the first is next.
            return free.Length == 0 ? null : free[(Array.IndexOf(free, current) + 1) % free.Length];
        }

        /// <returns>False when the player has no free hero of this class.</returns>
        public bool SetPartyMember(int slot, HeroClass heroClass)
        {
            HeroProgress hero = Candidate(slot, heroClass);
            if (hero == null) return false;
            Party[slot] = hero;
            RememberParty();
            return true;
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
            SkillPoints(hero) >= 1 && SkillRank(hero, skill) < Skill.RanksAt(hero.Level);

        public bool Learn(HeroProgress hero, Skill skill)
        {
            if (!CanLearn(hero, skill)) return false;
            Raise(hero.Skills, skill.Id);
            return true;
        }

        /// <summary>The run upgrades a class can learn to start every run with.</summary>
        public static IEnumerable<Upgrade> Talents(HeroClass heroClass) =>
            Upgrade.All.Where(u => u.Class == heroClass && !u.IsQuestCard);

        /// <summary>The level of a run upgrade this hero starts with, or 0.</summary>
        public int TalentRank(HeroProgress hero, Upgrade talent) => hero.Talents.Count(t => t == talent.Name);

        public bool CanLearnTalent(HeroProgress hero, Upgrade talent) =>
            talent.Class == hero.Type && TalentRank(hero, talent) < Skill.TalentRanksAt(hero.Level) &&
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

        /// <returns>Null until the hero has chosen a second one.</returns>
        public PrestigeClass SecondPrestigeOf(HeroProgress hero)
        {
            PrestigeClass first = PrestigeOf(hero), second = PrestigeClass.Find(hero.SecondPrestige);
            return first != null && second != null && second.Class == hero.Type && second.GoesWith(first) ? second : null;
        }

        /// <summary>True when there is a prestige class this hero can take now.</summary>
        public bool CanPrestige(HeroProgress hero) => PrestigeClass.For(hero.Type).Any(p => CanChoose(hero, p));

        public bool CanChoose(HeroProgress hero, PrestigeClass prestige)
        {
            if (prestige.Class != hero.Type) return false;
            PrestigeClass first = PrestigeOf(hero);
            return first == null
                ? hero.Level >= HeroLevels.PrestigeLevel
                : hero.Level >= HeroLevels.SecondPrestigeLevel && SecondPrestigeOf(hero) == null && prestige.GoesWith(first);
        }

        /// <summary>Takes a first or a second prestige class, for free. Another one later costs gold.</summary>
        public bool ChoosePrestige(HeroProgress hero, PrestigeClass prestige)
        {
            if (!CanChoose(hero, prestige)) return false;
            if (PrestigeOf(hero) == null) hero.Prestige = prestige.Id;
            else hero.SecondPrestige = prestige.Id;
            return true;
        }

        /// <summary>What this hero pays for the next change of prestige class: twice as much as for the one before, up to a limit.</summary>
        public static int PrestigeChangeCost(HeroProgress hero) => PrestigeChangeCostAfter(hero.PrestigeChanges);

        public static int PrestigeChangeCostAfter(int changes)
        {
            int cost = FirstPrestigeChange;
            for (int i = 0; i < changes && cost < DearestPrestigeChange; i++) cost *= 2;
            return Math.Min(cost, DearestPrestigeChange);
        }

        /// <summary>True when starting over with this prestige class would change anything, whatever it costs.</summary>
        public bool IsPrestigeChange(HeroProgress hero, PrestigeClass prestige)
        {
            PrestigeClass first = PrestigeOf(hero);
            return first != null && prestige.Class == hero.Type && (prestige != first || SecondPrestigeOf(hero) != null);
        }

        public bool CanChangePrestige(HeroProgress hero, PrestigeClass prestige) =>
            IsPrestigeChange(hero, prestige) && Gold >= PrestigeChangeCost(hero);

        /// <summary>
        /// Makes this the hero's first prestige class. A second one is given up, and can be chosen again for free.
        /// </summary>
        public bool ChangePrestige(HeroProgress hero, PrestigeClass prestige)
        {
            if (!CanChangePrestige(hero, prestige)) return false;
            Data.Gold -= PrestigeChangeCost(hero);
            hero.PrestigeChanges++;
            hero.Prestige = prestige.Id;
            hero.SecondPrestige = "";
            return true;
        }

        /// <summary>True when the training hall has something new to offer this hero.</summary>
        public bool CanTrain(HeroProgress hero) =>
            CanPrestige(hero) || Skill.All.Any(s => CanLearn(hero, s)) || Talents(hero.Type).Any(t => CanLearnTalent(hero, t));

        // Runes

        public int RuneStones(Rune rune) => RankOf(Data.RuneStones, rune.Id);

        public int RuneRank(HeroProgress hero, Rune rune) => RankOf(hero.Runes, rune.Id);

        public bool CanCarve(HeroProgress hero, Rune rune)
        {
            int rank = RuneRank(hero, rune);
            return rank < Rune.MaxRank && Gold >= Rune.CostAfter(rank) && RuneStones(rune) >= Rune.StonesAfter(rank);
        }

        /// <summary>Uses up stones and gold. A new rune goes into the weapon at once if there is a free socket.</summary>
        public bool Carve(HeroProgress hero, Rune rune)
        {
            if (!CanCarve(hero, rune)) return false;
            int rank = RuneRank(hero, rune);
            Data.Gold -= Rune.CostAfter(rank);
            Data.RuneStones.Find(r => r.Id == rune.Id).Value -= Rune.StonesAfter(rank);
            Raise(hero.Runes, rune.Id);
            if (rank == 0 && SetRunes(hero).Count() < Sockets(hero)) hero.SetRunes.Add(rune.Id);
            return true;
        }

        /// <summary>How many runes the hero's weapon can hold.</summary>
        public int Sockets(HeroProgress hero) =>
            WornBy(hero, ItemSlot.Weapon) is Item weapon ? weapon.Sockets + WorkRank(GreatWork.RunicAnvil) : 0;

        /// <summary>The runes in the hero's weapon.</summary>
        public IEnumerable<Rune> SetRunes(HeroProgress hero) =>
            hero.SetRunes.Select(Rune.Find).Where(r => r != null && RuneRank(hero, r) > 0).Take(Sockets(hero));

        /// <summary>Puts a carved rune into the weapon or takes it out, for free. In a full weapon it replaces the oldest.</summary>
        public bool SwitchRune(HeroProgress hero, Rune rune)
        {
            if (RuneRank(hero, rune) == 0 || Sockets(hero) == 0) return false;
            List<Rune> set = SetRunes(hero).ToList();
            if (!set.Remove(rune))
            {
                if (set.Count == Sockets(hero)) set.RemoveAt(0);
                set.Add(rune);
            }

            hero.SetRunes.Clear();
            hero.SetRunes.AddRange(set.Select(r => r.Id));
            return true;
        }

        // Trinkets

        public int TrinketRank(HeroProgress hero, Trinket trinket) => RankOf(hero.Trinkets, trinket.Id);

        public bool CanBuyTrinket(HeroProgress hero, Trinket trinket)
        {
            int rank = TrinketRank(hero, trinket);
            return rank < Trinket.MaxRank && Gold >= Trinket.CostAfter(rank);
        }

        /// <summary>Buys a trinket or makes it stronger. The hero puts on a first one at once.</summary>
        public bool BuyTrinket(HeroProgress hero, Trinket trinket)
        {
            if (!CanBuyTrinket(hero, trinket)) return false;
            Data.Gold -= Trinket.CostAfter(TrinketRank(hero, trinket));
            Raise(hero.Trinkets, trinket.Id);
            if (hero.Trinkets.Count(t => t.Value > 0) == 1) hero.Trinket = trinket.Id;
            return true;
        }

        /// <returns>Null for a hero who wears none.</returns>
        public Trinket WornTrinket(HeroProgress hero) => OwnedTrinket(hero, hero.Trinket);

        /// <returns>Null for a hero without a Double Buckle, or with nothing else on it.</returns>
        public Trinket SecondTrinket(HeroProgress hero) =>
            HoldsTwoTrinkets(hero) && hero.SecondTrinket != hero.Trinket ? OwnedTrinket(hero, hero.SecondTrinket) : null;

        public bool HoldsTwoTrinkets(HeroProgress hero) => WornItems(hero).Any(i => i.LegendaryPower?.Kind == PowerKind.DoubleBuckle);

        private Trinket OwnedTrinket(HeroProgress hero, string id)
        {
            Trinket trinket = Trinket.Find(id);
            return trinket != null && TrinketRank(hero, trinket) > 0 ? trinket : null;
        }

        /// <summary>Puts on a trinket the hero owns, or takes it off, for free.</summary>
        public bool SwitchTrinket(HeroProgress hero, Trinket trinket)
        {
            if (TrinketRank(hero, trinket) == 0) return false;
            if (SecondTrinket(hero) == trinket)
            {
                hero.SecondTrinket = "";
            }
            else if (WornTrinket(hero) == trinket)
            {
                hero.Trinket = SecondTrinket(hero)?.Id ?? "";
                hero.SecondTrinket = "";
            }
            else if (HoldsTwoTrinkets(hero) && WornTrinket(hero) != null)
            {
                hero.SecondTrinket = trinket.Id;
            }
            else
            {
                hero.Trinket = trinket.Id;
            }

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

        // Great works

        public int WorkRank(GreatWork work) => RankOf(Data.Guild, work.Id);

        public bool CanBuild(GreatWork work)
        {
            int rank = WorkRank(work);
            return rank < work.MaxRank && Gold >= work.CostAfter(rank);
        }

        public bool Build(GreatWork work)
        {
            if (!CanBuild(work)) return false;
            Data.Gold -= work.CostAfter(WorkRank(work));
            Raise(Data.Guild, work.Id);
            return true;
        }

        // Tavern

        public int HirePrice => Prices.HeroAfter(HeroCount);

        public bool CanHire(HeroProgress offer) => Data.Offers.Contains(offer) && Gold >= HirePrice;

        public bool Hire(HeroProgress offer)
        {
            if (!CanHire(offer)) return false;
            Data.Gold -= HirePrice;
            Data.Offers.Remove(offer);
            AddHero(offer);
            return true;
        }

        public static int NewOffersPrice => Prices.NewOffers;

        public bool CanBuyNewOffers => Gold >= NewOffersPrice && HeroCount < HeroesInTheWorld;

        /// <summary>Buys a round for the tavern, which brings in other adventurers.</summary>
        public bool BuyNewOffers()
        {
            if (!CanBuyNewOffers) return false;
            Data.Gold -= NewOffersPrice;
            RenewOffers();
            return true;
        }

        private void RenewOffers()
        {
            Data.Offers.Clear();
            for (int i = 0; i < OfferCount; i++)
            {
                HeroProgress offer = FindStranger(_random, (Data.DeepestDepth + 1) / 2, true);
                if (offer != null) Data.Offers.Add(offer);
            }
        }

        /// <summary>
        /// Someone the player has not met, or null when there is nobody left. Classes the player does not
        /// have come first, so a new player can soon choose between all of them.
        /// </summary>
        /// <param name="forTavern">Prefers a class that is not on offer yet.</param>
        private HeroProgress FindStranger(SimRandom random, int level, bool forTavern)
        {
            var strangers = (from heroClass in AllClasses
                from race in Race.All
                where !IsTaken(heroClass, race) && !Data.Offers.Any(o => o.Type == heroClass && o.People == race)
                select (Class: heroClass, Race: race)).ToList();
            if (forTavern)
            {
                var otherClasses = strangers.Where(s => Data.Offers.All(o => o.Type != s.Class)).ToList();
                if (otherClasses.Count > 0) strangers = otherClasses;
            }

            var newClasses = strangers.Where(s => CountOf(s.Class) == 0).ToList();
            if (newClasses.Count > 0) strangers = newClasses;
            if (strangers.Count == 0) return null;

            var stranger = strangers[(int)(random.Next() * strangers.Count)];
            var hero = new HeroProgress
            {
                Class = stranger.Class.ToString(), Type = stranger.Class, Level = Math.Clamp(level, 1, MaxRecruitLevel)
            };
            SetRace(hero, stranger.Race);
            return hero;
        }

        // Runs

        private const int PuzzlesToRemember = 8;

        /// <summary>Starts a run with the chosen party and depth.</summary>
        /// <param name="config">Changed by this call, so pass a new one each time.</param>
        public CombatSim StartRun(SimConfig config, int seed)
        {
            Depths.ApplyTo(config, Data.ChosenDepth);
            foreach (GuildUpgrade upgrade in GuildUpgrade.All) upgrade.ApplyTo(config, GuildRank(upgrade));
            config.FreeCards += WorkRank(GreatWork.WarRoom);
            config.SecondChances += WorkRank(GreatWork.PhoenixStatue);
            FollowRules(config);
            BeginQuests(config);
            // Every run until all classes are found. After that, a rescue is followed by a run without a captive.
            bool meetsCaptive = Data.CaptiveDue || AllClasses.Any(c => CountOf(c) == 0);
            _captive = meetsCaptive ? FindStranger(new SimRandom(seed), Data.ChosenDepth, false) : null;
            config.Captive = _captive == null ? null : new Captive(_captive.Type, _captive.People);
            config.Surprises ??= Surprise.Draw(Data.ChosenDepth, new SimRandom(seed ^ 0x51B7), !config.Rules.Contains(RunRule.Poverty));
            _captiveKept = _offersRenewed = false;
            _runHeroes = Party.ToArray();
            _keptGold = _keptStones = _keptItems = 0;
            config.Luck *= LuckOfParty;
            config.Wishes.AddRange(WishesAt(Data.ChosenDepth));
            config.RiddlesHeard = Data.Riddles.ToArray();
            config.PuzzlesMet = Data.Puzzles.ToArray();
            return _run = new CombatSim(config, seed, Party.Select(h => Prepare(h, config)).ToArray());
        }

        public HeroSetup Prepare(HeroProgress hero, SimConfig config)
        {
            HeroStats stats = config.StatsFor(hero.Type).Clone();
            PrestigeClass prestige = PrestigeOf(hero);
            PrestigeClass second = SecondPrestigeOf(hero);
            ItemSet set = FullSetOf(hero, false);
            // The set of a prestige class brings the abilities of that class along.
            if (second != null && set?.Prestige == second) PrestigeClass.ApplyTo(stats, second, prestige);
            else PrestigeClass.ApplyTo(stats, prestige, second);
            hero.People.ApplyTo(stats);
            HeroLevels.Grow(stats, 1, hero.Level);
            foreach (Skill skill in Skill.All) skill.ApplyTo(stats, SkillRank(hero, skill));
            WearItems(stats, hero);
            float strength = GreatWork.HallStrength(WorkRank(GreatWork.HallOfHeroes));
            stats.ScaleHealth(strength);
            stats.ScalePower(strength);

            var setup = new HeroSetup(hero.Type, stats, prestige)
            {
                Race = hero.People, AutoCast = !hero.ManualCast, Level = hero.Level, Experience = hero.Experience
            };
            foreach (Rune rune in SetRunes(hero)) setup.Runes.Add((rune, RuneRank(hero, rune)));
            setup.Powers.AddRange(WornItems(hero).Select(i => i.LegendaryPower).Where(p => p != null));
            setup.Set = set;
            setup.RoleSet = FullSetOf(hero, true);
            setup.SecondPrestige = second;
            setup.Trinket = WornTrinket(hero);
            if (setup.Trinket != null) setup.TrinketRank = TrinketRank(hero, setup.Trinket);
            setup.SecondTrinket = SecondTrinket(hero);
            if (setup.SecondTrinket != null) setup.SecondTrinketRank = TrinketRank(hero, setup.SecondTrinket);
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
            for (; _keptStones < run.RuneStones.Count; _keptStones++) Raise(Data.RuneStones, run.RuneStones[_keptStones].Id);
            KeepItems(run);
            KeepPuzzles(run);

            for (int i = 0; i < _runHeroes.Length; i++)
            {
                _runHeroes[i].Level = run.Heroes[i].Level;
                _runHeroes[i].Experience = (int)run.Heroes[i].Experience;
            }

            if (run.Cage?.IsOpen == true)
            {
                if (!_captiveKept) AddHero(_captive);
                _captiveKept = true;
                Data.CaptiveDue = false;
            }
            else if (run.IsOver && _captive == null) Data.CaptiveDue = true;

            KeepQuests(run);
            SpendOmen(run);
            // Falling on the way out costs the hoard, not the victory over the boss.
            if (run.BossesBeaten > 0)
                Data.DeepestDepth = Math.Clamp(run.Config.Depth + 1, Data.DeepestDepth, Depths.Max);

            if (!run.IsOver || _offersRenewed) return;
            _offersRenewed = true;
            TidyUp();
            RenewOffers();
        }

        /// <summary>So that the next runs bring other ones.</summary>
        private void KeepPuzzles(CombatSim run)
        {
            Data.Riddles = new List<string>(run.RiddlesHeard);
            Data.Puzzles = run.Config.PuzzlesMet.Concat(run.Puzzles.Where(p => p.IsFound).Select(p => p.Kind.ToString())).TakeLast(PuzzlesToRemember).ToList();
        }

        /// <summary>Gives a hero the next number of their class and a place in town.</summary>
        private void AddHero(HeroProgress hero)
        {
            // Counts heroes of every version of the game, so a number is never used twice.
            hero.Number = Data.Heroes.Where(h => h.Class == hero.Class).Select(h => h.Number).DefaultIfEmpty(0).Max() + 1;
            Data.Heroes.Add(hero);
        }

        /// <summary>Links the names in a save to what they mean in this version of the game.</summary>
        private static void Recognise(HeroProgress hero)
        {
            Enum.TryParse(hero.Class, out hero.Type);
            // An unknown race stays in the save, for a version that knows it.
            hero.People = Race.Find(hero.Race) ?? Race.Human;
            hero.Prestige = Successor(hero.Prestige);
            hero.SecondPrestige = Successor(hero.SecondPrestige);
            // Someone who was both is free to choose a second one again.
            if (hero.SecondPrestige == hero.Prestige) hero.SecondPrestige = "";
        }

        /// <summary>The Blademaster took over the Rally of the Warlord, a prestige class that is gone.</summary>
        private static string Successor(string prestige) => prestige == "warlord" ? "blademaster" : prestige;

        private static void SetRace(HeroProgress hero, Race race)
        {
            hero.Race = race.Id;
            hero.People = race;
        }

        /// <summary>For a hero from before there were races: the classic one, or another if that is taken.</summary>
        private Race RaceForVeteran(HeroProgress hero)
        {
            Race classic = Race.ClassicFor(hero.Type);
            return Race.All.OrderBy(r => r == classic ? 0 : 1).FirstOrDefault(r => !IsTaken(hero.Type, r)) ?? classic;
        }

        /// <summary>True when the player already has this hero.</summary>
        private bool IsTaken(HeroClass heroClass, Race race) =>
            Known.Any(h => h.Type == heroClass && h.Race == race.Id);

        private IEnumerable<Upgrade> KnownTalents(HeroProgress hero) =>
            Talents(hero.Type).SelectMany(t => Enumerable.Repeat(t, TalentRank(hero, t)));

        /// <summary>Leaves out heroes of a class this version of the game does not have. Their save data stays.</summary>
        private IEnumerable<HeroProgress> Known => Data.Heroes.Where(IsKnown);

        private static bool IsKnown(HeroProgress hero) => hero.Class == hero.Type.ToString();

        private static string KeyOf(HeroProgress hero) => $"{hero.Class} {hero.Number}";

        private void RememberParty()
        {
            Data.Party.Clear();
            Data.Party.AddRange(Party.Select(KeyOf));
        }

        private static int RankOf(List<Rank> ranks, string id) => ranks.Find(r => r.Id == id)?.Value ?? 0;

        private static void Raise(List<Rank> ranks, string id, int by = 1)
        {
            Rank rank = ranks.Find(r => r.Id == id);
            if (rank == null) ranks.Add(rank = new Rank { Id = id });
            rank.Value += by;
        }
    }
}
