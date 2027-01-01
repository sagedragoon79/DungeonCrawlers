using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>What happened in one run, kept so the balance can be checked against real play.</summary>
    [Serializable]
    public sealed class RunRecord
    {
        public string EndedAt;

        /// <summary>The save that was played, counting from 1. Runs from before there were three have none.</summary>
        public int Slot;

        /// <summary>"Won", "Lost" or "Quit".</summary>
        public string Result;

        public int Depth;
        public string Dungeon;
        public float Seconds;
        public int RunLevel;
        public int Kills;
        public int Gold;
        public int ChestsOpened;
        public int SecretsFound;
        public int TrapsDisarmed;

        /// <summary>Those of the disarmed traps that were on chests. Runs before 2026-12-29 do not have these three.</summary>
        public int ChestTrapsDisarmed;
        public int ChestTrapsSprung;
        public int MimicsMet;
        public int DoorsOpened;

        /// <summary>One for each floor, such as "Mirrors: solved", "found", "lost" or "not found". A riddle comes with its kind and question.</summary>
        public List<string> Puzzles = new List<string>();

        /// <summary>How far down the run went, and what came of it. The hoard only counts in a run that was won.</summary>
        public int Floors;
        public int BossesBeaten;

        /// <summary>The boss of the first floor. Runs before 2026-12-30 do not have this.</summary>
        public string Boss = "";
        public int Hoard;

        /// <summary>The share of enemies that the loot drew on top at the end, such as 0.35. Runs before 2026-12-31 do not have this.</summary>
        public float Crowd;
        public bool WardenCame;
        public bool WardenBeaten;
        public int BoostsTaken;

        /// <summary>How often the party scooted. Runs before 2026-12-31 do not have this.</summary>
        public int Scoots;

        /// <summary>How often upgrade cards were swapped for others, and the gold that took. Runs before 2027-01-01 do not have these.</summary>
        public int Rerolls;
        public int GoldSpent;

        /// <summary>The phoenix raised the party after all of them had fallen.</summary>
        public bool PhoenixRose;

        /// <summary>From an altar, or empty.</summary>
        public string Blessing = "";

        /// <summary>How many the party took from an idol. A Warlock's own is not counted.</summary>
        public int Curses;

        /// <summary>Who was set free, such as "Pip, Halfling Rogue", or empty.</summary>
        public string Rescued = "";

        /// <summary>Share of the boss's health left on the last floor, or -1 if it never arrived there.</summary>
        public float BossHealth;

        /// <summary>As it was when the run ended.</summary>
        public string Formation;

        /// <summary>Stress tests are kept apart from normal play.</summary>
        public bool Practice;

        /// <summary>The surprises that were planned for the run, and what came of them.</summary>
        public List<string> Surprises = new List<string>();
        public int GoblinsCaught;
        public int SoulsFreed;
        public bool VaultOpened;
        public int TimesWoken;

        /// <summary>The party traits that were on.</summary>
        public List<string> Traits = new List<string>();

        /// <summary>The rune stones found, one name for each.</summary>
        public List<string> RuneStones = new List<string>();

        /// <summary>Such as "Magic Swift Bow 12", which ends with the level of the item.</summary>
        public List<string> ItemsFound = new List<string>();

        public List<HeroRecord> Heroes = new List<HeroRecord>();

        /// <summary>The omen and the patron of the run, or empty.</summary>
        public string Omen = "";
        public string Patron = "";

        /// <summary>The oaths the party had sworn.</summary>
        public List<string> Oaths = new List<string>();

        /// <summary>The patron's cards, such as "Bloodlust 2".</summary>
        public List<string> PatronCards = new List<string>();

        /// <summary>The team techniques learned during the run.</summary>
        public List<TechniqueRecord> Techniques = new List<TechniqueRecord>();

        /// <param name="profile">The profile that started the run, before its next depth is chosen.</param>
        public static RunRecord Of(CombatSim run, Profile profile, DateTime endedAt, int slot = 1)
        {
            var record = new RunRecord
            {
                EndedAt = endedAt.ToString("s"),
                Slot = slot,
                Result = run.IsOver ? run.Outcome.ToString() : "Quit",
                Depth = profile.Data.ChosenDepth,
                Dungeon = run.Config.Dungeon.Name,
                Seconds = run.Time,
                RunLevel = run.Level,
                Kills = run.Kills,
                Gold = (int)run.Gold,
                ChestsOpened = run.ChestsOpened,
                SecretsFound = run.SecretsFound,
                TrapsDisarmed = run.TrapsDisarmed,
                ChestTrapsDisarmed = run.ChestTrapsDisarmed,
                ChestTrapsSprung = run.ChestTrapsSprung,
                MimicsMet = run.MimicsMet,
                DoorsOpened = run.DoorsOpened,
                Puzzles = run.Puzzles.Select(Describe).ToList(),
                BoostsTaken = run.BoostsTaken,
                Scoots = run.Scoots,
                Rerolls = run.Rerolls,
                GoldSpent = (int)run.GoldSpent,
                PhoenixRose = run.SecondChances < run.Config.SecondChances,
                Floors = run.Floor,
                BossesBeaten = run.BossesBeaten,
                Boss = run.FirstBoss.Name,
                Hoard = (int)run.Sack,
                Crowd = run.Crowd,
                WardenCame = run.WardenCame,
                WardenBeaten = run.WardenBeaten,
                Blessing = string.Join(", ", run.Blessings.Select(b => b.Name)),
                Curses = run.Curses,
                Rescued = run.Cage?.IsOpen == true ? $"{run.Cage.Captive.Name}, {run.Cage.Captive.Race.Name} {run.Cage.Captive.Class}" : "",
                BossHealth = run.BossHealth,
                Formation = run.Formation.ToString(),
                Practice = run.IsPractice,
                Surprises = run.Config.Surprises?.Select(s => s.ToString()).ToList() ?? new List<string>(),
                GoblinsCaught = run.GoblinsCaught,
                SoulsFreed = run.SoulsFreed,
                VaultOpened = run.VaultOpened,
                TimesWoken = run.TimesWoken,
                Traits = run.Traits.Active.Select(t => t.Name).ToList(),
                RuneStones = run.RuneStones.Select(r => r.Name).ToList(),
                ItemsFound = run.FoundItems.Select(Describe).ToList(),
                Omen = run.Rules.FirstOrDefault(r => r.Kind == RunRuleKind.Omen)?.Name ?? "",
                Patron = run.Patron?.Name ?? "",
                Oaths = run.Rules.Where(r => r.Kind == RunRuleKind.Oath).Select(r => r.Name).ToList(),
                PatronCards = PatronCard.All.Where(c => run.LevelOf(c) > 0).Select(c => $"{c.Name} {run.LevelOf(c)}").ToList()
            };
            for (int i = 0; i < run.Heroes.Length; i++)
            {
                Hero hero = run.Heroes[i];
                HeroProgress progress = profile.Party[i];
                record.Heroes.Add(new HeroRecord
                {
                    Name = Profile.NameOf(progress),
                    Class = hero.Class.ToString(),
                    Race = progress.People.Name,
                    Prestige = hero.Prestige?.Name ?? "",
                    SecondPrestige = profile.SecondPrestigeOf(progress)?.Name ?? "",
                    StartingLevel = hero.StartingLevel,
                    Level = hero.Level,
                    Items = Profile.WornItems(progress).Select(Describe).ToList(),
                    Runes = hero.Runes.Select(r => $"{r.Rune.Name} {r.Rank}").ToList(),
                    Trinket = hero.Trinket == null ? "" : $"{hero.Trinket.Name} {hero.TrinketRank}",
                    Damage = hero.DamageDealt,
                    Healed = hero.HealthRestored,
                    Blocked = hero.DamageBlocked,
                    Frozen = hero.EnemiesFrozen,
                    HurtBy = ((HurtBy[])Enum.GetValues(typeof(HurtBy))).Where(s => hero.HealthLostTo(s) > 0f)
                        .OrderByDescending(hero.HealthLostTo).Select(s => new HurtRecord { Source = s.ToString(), HealthLost = hero.HealthLostTo(s) }).ToList(),
                    Falls = hero.Falls.Select(f => new FallRecord { Source = f.By.ToString(), At = f.At }).ToList(),
                    AutoCast = hero.AutoCast,
                    DownAtEnd = hero.IsDown
                });
            }

            foreach (TeamTechnique team in run.Techniques)
                record.Techniques.Add(new TechniqueRecord
                {
                    Name = team.Technique.Name, LearnedAt = team.LearnedAt, Total = team.RunTotal
                });

            return record;
        }

        private static string Describe(Puzzle puzzle)
        {
            string result = $"{puzzle.Kind}: {(puzzle.IsSolved ? "solved" : puzzle.IsBroken ? "lost" : puzzle.IsFound ? "found" : "not found")}";
            return puzzle is RiddlePuzzle asked && asked.Riddle != null ? $"{result}, {asked.Riddle.Kind}, {asked.Riddle.Question}" : result;
        }

        private static string Describe(Item item) => $"{item.Rarity} {item.Name} {item.Level}";
    }

    [Serializable]
    public sealed class TechniqueRecord
    {
        public string Name;

        /// <summary>Seconds into the run.</summary>
        public float LearnedAt;

        /// <summary>Damage dealt, or for a Dawn Aegis health restored and damage blocked.</summary>
        public float Total;
    }

    [Serializable]
    public sealed class HurtRecord
    {
        /// <summary>The name of a <see cref="Sim.HurtBy"/>.</summary>
        public string Source;
        public float HealthLost;
    }

    [Serializable]
    public sealed class FallRecord
    {
        /// <summary>The name of a <see cref="Sim.HurtBy"/>.</summary>
        public string Source;

        /// <summary>Seconds into the run.</summary>
        public float At;
    }

    [Serializable]
    public sealed class HeroRecord
    {
        public string Name;
        public string Class;
        public string Race;

        /// <summary>Empty for a hero without one.</summary>
        public string Prestige;
        public string SecondPrestige = "";
        public int StartingLevel;
        public int Level;

        /// <summary>What the hero wore, such as "Rare Doom Bite 18", which ends with the level of the item.</summary>
        public List<string> Items = new List<string>();

        /// <summary>Such as "Rune of Bone 2".</summary>
        public List<string> Runes = new List<string>();

        /// <summary>Such as "Vanguard Banner 1", or empty.</summary>
        public string Trinket = "";

        public float Damage;
        public float Healed;
        public float Blocked;
        public int Frozen;

        /// <summary>Health lost to each source after everything that was blocked, the worst first.</summary>
        public List<HurtRecord> HurtBy = new List<HurtRecord>();

        /// <summary>What brought the hero down, once for each time.</summary>
        public List<FallRecord> Falls = new List<FallRecord>();

        /// <summary>As it was when the run ended.</summary>
        public bool AutoCast;

        public bool DownAtEnd;
    }
}
