using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using DungeonCrawlers.Tests;

/// <summary>
/// Plays the same Ranger, Wizard and Cleric behind every tank. The three have no prestige classes, and nobody has a
/// race, so that only the hero in front differs.
/// </summary>
internal static class Tanks
{
    private const int TrainedLevel = 30;
    private const int TrainedSkill = 5;
    private const int TrainedItems = 12;

    private static readonly (HeroClass Class, string Prestige)[] Fronts =
    {
        (HeroClass.Paladin, null), (HeroClass.Paladin, "crusader"), (HeroClass.Paladin, "guardian"), (HeroClass.Paladin, "avenger"),
        (HeroClass.Fighter, null), (HeroClass.Fighter, "knight"),
        (HeroClass.Barbarian, null), (HeroClass.Barbarian, "juggernaut"),
        (HeroClass.Druid, "shapeshifter"),
        // Nobody to hide behind, to see what a tank is worth.
        (HeroClass.Rogue, null)
    };

    /// <summary>From where trained heroes begin to lose to where hardly anyone wins.</summary>
    private static readonly int[] TrainedDepths = { 10, 11, 12, 13 };

    /// <param name="runs">For each tank with trained heroes, and half as many with new ones. Half are played well and half clumsily.</param>
    public static object Play(int runs)
    {
        var results = new List<object>();
        foreach ((HeroClass heroClass, string id) in Fronts)
        {
            PrestigeClass prestige = id == null ? null : PrestigeClass.Find(id);
            results.Add(new
            {
                hero = heroClass.ToString(), prestige = id ?? "",
                hard = Measure(heroClass, prestige, runs / 2, 1.6f, null),
                trained = Measure(heroClass, prestige, runs, 1f, TrainedDepths)
            });
            Console.WriteLine(prestige?.Name ?? heroClass.ToString());
        }

        return new { runs, level = TrainedLevel, skill = TrainedSkill, items = TrainedItems, depths = TrainedDepths, results };
    }

    /// <param name="depths">Null for untrained heroes at the given difficulty.</param>
    private static object Measure(HeroClass front, PrestigeClass prestige, int runs, float difficulty, int[] depths)
    {
        // Two runs in a row share a depth and a seed, one for each way of playing.
        Run[] played = Enumerable.Range(0, runs).AsParallel().AsOrdered()
            .Select(i => Play(front, prestige, i % 2 == 1, i / 2 + 1, difficulty, depths == null ? 0 : depths[i / 2 % depths.Length])).ToArray();
        Run[] won = played.Where(r => r.Won).ToArray();
        float minutes = played.Sum(r => r.Minutes);
        return new
        {
            won = Percent(played),
            wonWell = Percent(played.Where((r, i) => i % 2 == 0).ToArray()),
            wonClumsily = Percent(played.Where((r, i) => i % 2 == 1).ToArray()),
            wonAtDepth = depths?.Select((_, d) => Percent(played.Where((r, i) => i / 2 % depths.Length == d).ToArray())),
            // Runs that are lost early say nothing about speed.
            minutes = won.Length == 0 ? 0f : Round(won.Average(r => r.Minutes)),
            hits = Round(100f * played.Sum(r => r.FrontHits) / Math.Max(1, played.Sum(r => r.Hits))),
            frontHurt = Round(played.Sum(r => r.FrontHurt) / minutes),
            backHurt = Round(played.Sum(r => r.BackHurt) / minutes),
            frontFalls = Round((float)played.Average(r => r.FrontFalls)),
            backFalls = Round((float)played.Average(r => r.BackFalls)),
            damage = Round(100f * played.Sum(r => r.FrontDamage) / played.Sum(r => r.Damage)),
            partyDamage = MathF.Round(played.Sum(r => r.Damage) / minutes / 60f)
        };
    }

    private static float Percent(Run[] runs) => MathF.Round(100f * runs.Count(r => r.Won) / runs.Length);

    private static float Round(float value) => MathF.Round(value, 1);

    private sealed class Run
    {
        public bool Won;
        public float Minutes, FrontHurt, BackHurt, FrontDamage, Damage;
        public int FrontHits, Hits, FrontFalls, BackFalls;
    }

    private static Run Play(HeroClass front, PrestigeClass prestige, bool casual, int seed, float difficulty, int depth)
    {
        var config = new SimConfig { EnemyHealthScale = difficulty, EnemyDamageScale = difficulty };
        if (depth > 0) Depths.ApplyTo(config, depth);
        else Dungeon.Crypt.ApplyTo(config);
        HeroSetup[] heroes = new[] { front, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric }
            .Select((c, i) => Prepare(c, i == 0 ? prestige : null, config, depth > 0, seed * 4 + i)).ToArray();
        var sim = new CombatSim(config, seed, heroes) { AutoCast = true };
        var random = new Random(seed);
        var run = new Run();
        var health = new float[CombatSim.PartySize];
        Vector2 move = Vector2.Zero;
        float nextDecision = 0f;
        while (!sim.IsOver && sim.Time < 600f)
        {
            if (sim.IsChoosing) sim.Choose(casual ? random.Next(sim.Offer != null ? sim.Offer.Blessings.Count : sim.Choices.Count) : 0);
            Bots.DecideAtGate(sim);
            if (sim.Time >= nextDecision)
            {
                move = Bots.Kite(sim);
                nextDecision = sim.Time + (casual ? 0.3f : 0.15f);
            }

            for (int i = 0; i < health.Length; i++) health[i] = sim.Heroes[i].Health;
            sim.Step(move);
            Watch(sim, health, run);
        }

        run.Won = sim.Outcome == RunOutcome.Won;
        run.Minutes = sim.Time / 60f;
        run.FrontDamage = sim.Heroes[0].DamageDealt;
        run.Damage = sim.Heroes.Sum(h => h.DamageDealt);
        return run;
    }

    private static HeroSetup Prepare(HeroClass heroClass, PrestigeClass prestige, SimConfig config, bool isTrained, int luck)
    {
        HeroStats stats = config.StatsFor(heroClass).Clone();
        PrestigeClass.ApplyTo(stats, prestige, null);
        if (isTrained)
        {
            HeroLevels.Grow(stats, 1, TrainedLevel);
            foreach (Skill skill in Skill.All) skill.ApplyTo(stats, TrainedSkill);
            // A rare weapon, armour and charm. The same ones for everyone behind the tank, whoever that is.
            var random = new SimRandom(luck);
            foreach (var bonus in ((ItemSlot[])Enum.GetValues(typeof(ItemSlot)))
                .SelectMany(s => ItemRoller.Make(random, TrainedItems, heroClass, s, Rarity.Rare).Bonuses).GroupBy(b => b.Affix))
                bonus.Key.ApplyTo(stats, bonus.Sum(b => b.Value));
        }

        return new HeroSetup(heroClass, stats, prestige) { Level = isTrained ? TrainedLevel : 1 };
    }

    private static void Watch(CombatSim sim, float[] before, Run run)
    {
        for (int i = 0; i < before.Length; i++)
        {
            float lost = MathF.Max(0f, before[i] - sim.Heroes[i].Health);
            if (i == 0) run.FrontHurt += lost;
            else run.BackHurt += lost;
        }

        foreach (SimEvent happened in sim.Events)
        {
            if (happened.Type == SimEventType.HeroHurt)
            {
                run.Hits++;
                if (happened.Subject == 0) run.FrontHits++;
            }
            else if (happened.Type == SimEventType.HeroDowned)
            {
                if (happened.Subject == 0) run.FrontFalls++;
                else run.BackFalls++;
            }
        }
    }
}
