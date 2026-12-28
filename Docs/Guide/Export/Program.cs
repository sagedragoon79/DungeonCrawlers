using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using DungeonCrawlers.Sim;
using DungeonCrawlers.Tests;

/// <summary>
/// Writes guide.json, everything the game guide shows that comes from the rules. With --bots it also plays the
/// prestige classes against each other and writes bots.json, which takes a few minutes. With --tanks it compares the tanks and writes tanks.json.
/// </summary>
internal static class Program
{
    private const int BotRuns = 100;
    private const float BotDifficulty = 1.6f;

    private static readonly HeroClass[] Classes = (HeroClass[])Enum.GetValues(typeof(HeroClass));

    /// <param name="args">The folder of the game's repository, the folder to write to, and optionally --bots, which can be followed by the only classes to play again, or --tanks with or without --quick.</param>
    private static void Main(string[] args)
    {
        string game = args[0], output = args[1];
        if (args.Contains("--bots")) Write(output, "bots.json", PlayBots(Path.Combine(output, "bots.json"), Classes.Where(c => args.Contains(c.ToString())).ToArray()));
        else if (args.Contains("--tanks")) Write(output, "tanks.json", Tanks.Play(args.Contains("--quick") ? 20 : 400));
        else Write(output, "guide.json", Describe(File.ReadAllText(Path.Combine(game, "Assets/DungeonCrawlers/Game/HeroInfo.cs"))));
    }

    private static void Write(string folder, string file, object content) => File.WriteAllText(Path.Combine(folder, file),
        JsonSerializer.Serialize(content, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");

    private static object Describe(string heroInfo)
    {
        // The colours and summaries are in a Unity script, which cannot be compiled here.
        MatchCollection infos = Regex.Matches(heroInfo, @"new HeroInfo\(new Color\((.+?)\),\s*""(.*?)""\)", RegexOptions.Singleline);
        if (infos.Count != Classes.Length) throw new InvalidOperationException("HeroInfo.cs has changed shape.");
        var config = new SimConfig();

        return new
        {
            classes = Classes.Select((c, i) => new
            {
                name = c.ToString(),
                color = ColorOf(infos[i].Groups[1].Value),
                summary = infos[i].Groups[2].Value.Replace("\\n\\n", " "),
                trait = PartyTrait.Of(c).Name,
                race = Race.ClassicFor(c).Id,
                stats = Stats(config.StatsFor(c)),
                upgrades = Upgrade.All.Where(u => u.Class == c).Select(u => new { u.Name, u.Description, quest = u.IsQuestCard }),
                prestiges = PrestigeClass.For(c).Select(p => new { p.Id, p.Name, p.Description, stats = Stats(Trained(config, p)) })
            }),
            races = Race.All.Select(r => new { r.Id, r.Name, r.Description, trait = PartyTrait.Of(r)?.Name, names = Classes.Select(r.NameFor) }),
            traits = PartyTrait.All.Select(t => new { t.Name, t.Description, classes = t.Classes.Select(c => c.ToString()), races = t.Races.Select(r => r.Name) }),
            techniques = Technique.All.Select(t => new
            {
                t.Name, t.Description, shape = t.Shape.ToString(),
                first = Half(t.First), second = Half(t.Second),
                t.Cooldown, t.Beats, t.Reach, t.Radius, t.Damage, t.Heal, ailments = t.Ailments.ToString()
            }),
            dungeons = Dungeon.All.Select(DescribeDungeon),
            enemies = ((EnemyType[])Enum.GetValues(typeof(EnemyType))).Where(e => e != EnemyType.Boss)
                .Select(e => new { name = e.ToString(), stats = Fields(config.StatsFor(e)) }),
            depths = Enumerable.Range(1, Depths.Max).Select(d => new
            {
                depth = d, health = Depths.HealthAt(d), damage = Depths.DamageAt(d), gold = Depths.GoldAt(d), experience = Depths.ExperienceAt(d)
            }),
            blessings = Blessing.All.Select(b => new { b.Name, b.Description }),
            chests = config.Chests.Select(Fields),
            shrines = config.Shrines.Select(Fields),
            bargains = config.Bargains.Select(b => new { b.Name, b.Gold, b.Curses }),
            omens = RunRule.Omens.Select(r => new { r.Id, r.Name, r.Description }),
            gods = RunRule.Patrons.Select(r => new
            {
                r.Id, r.Name, r.Description,
                cards = PatronCard.Of(r).Select(c => new { c.Name, first = c.Describe(1), last = c.Describe(PatronCard.MaxLevel) })
            }),
            oaths = RunRule.Oaths.Select(r => new { r.Id, r.Name, r.Description, r.Reward }),
            runes = Rune.All.Select(r => new { kind = r.Kind.ToString(), r.Name, seconds = Ranks(Rune.MaxRank, r.SecondsAt), effect = r.Describe(Rune.MaxRank) }),
            runeCosts = Enumerable.Range(0, Rune.MaxRank).Select(Rune.CostAfter),
            trinkets = Trinket.All.Select(t => new { kind = t.Kind.ToString(), t.Name, first = t.Describe(1), last = t.Describe(Trinket.MaxRank) }),
            trinketCosts = Enumerable.Range(0, Trinket.MaxRank).Select(Trinket.CostAfter),
            skills = Skill.All.Select(s => new { s.Name, first = s.Describe(0), last = s.Describe(s.MaxRank) }),
            loot = DescribeLoot(),
            prestigeChanges = Enumerable.Range(0, 4).Select(n => Profile.PrestigeChangeCost(new HeroProgress { PrestigeChanges = n })),
            guild = GuildUpgrade.All.Select(g => new { g.Name, first = g.Describe(0), last = g.Describe(g.MaxRank) }),
            guildCosts = Enumerable.Range(0, GuildUpgrade.All[0].MaxRank).Select(GuildUpgrade.CostAfter),
            works = GreatWork.All.Select(w => new { w.Name, text = w.Describe(w.MaxRank), ranks = w.MaxRank, cost = w.CostAfter(0), last = w.CostAfter(w.MaxRank - 1) }),
            quests = Quest.All.Select(q => new { q.Name, q.Goal, q.Gold, q.Title, card = q.Card?.Name }),
            levels = new
            {
                max = HeroLevels.Max, prestige = HeroLevels.PrestigeLevel, mastery = HeroLevels.MasteryLevel,
                second = HeroLevels.SecondPrestigeLevel, talents = HeroLevels.DeepTalentLevel, firstTalent = Skill.TalentLevel,
                experience = Enumerable.Range(1, HeroLevels.Max - 1).Select(HeroLevels.ExperienceForNext)
            },
            config = Fields(config)
        };
    }

    private static object DescribeLoot()
    {
        var slots = (ItemSlot[])Enum.GetValues(typeof(ItemSlot));
        int[] levels = { 1, 10, 20, Item.MaxLevel };
        return new
        {
            levels,
            slots = slots.Select(s => new { name = s.ToString(), effect = MainEffect(s), main = levels.Select(l => Item.MainAt(s, l)) }),
            kinds = ItemBase.All.Select(b => new
            {
                b.Id, b.Name, slot = b.Slot.ToString(), always = b.Implicit.Effect,
                classes = Classes.All(b.IsFor) ? Array.Empty<string>() : Classes.Where(b.IsFor).Select(c => c.ToString()).ToArray()
            }),
            bonuses = Affix.All.Select(a => new
            {
                a.Effect, slots = slots.Where(a.FitsIn).Select(s => s.ToString()), first = a.Describe(a.Roll(1, 1f)), last = a.Describe(a.Roll(Item.MaxLevel, 1f))
            }),
            powers = LegendaryPower.All.Select(p => new { p.Name, slot = p.Slot.ToString(), p.Description }),
            chances = new { rare = Secret("RareChance"), legendary = Secret("LegendaryChance"), magic = Secret("MagicChance") },
            bag = Profile.BagSize,
            prices = levels.Select(PricesAt)
        };
    }

    private static string MainEffect(ItemSlot slot) => new Item { Base = ItemBase.All.First(b => b.Slot == slot).Id }.MainText.Split(" +")[0];

    /// <summary>A chance that the rules keep to themselves.</summary>
    private static object Secret(string name) => typeof(ItemRoller).GetField(name, BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();

    /// <summary>What the blacksmith asks when this is the deepest open depth.</summary>
    private static object PricesAt(int depth)
    {
        var profile = new Profile(new SaveData { DeepestDepth = depth });
        var rare = new Item { Base = ItemBase.All[0].Id, Rarity = Rarity.Rare.ToString(), Level = depth };
        return new { depth, mystery = profile.MysteryPrice, change = Profile.RerollPrice(rare), reforge = profile.ReforgePrice(rare), sell = Profile.SellPrice(rare) };
    }

    private static HeroStats Trained(SimConfig config, PrestigeClass prestige)
    {
        HeroStats stats = config.StatsFor(prestige.Class).Clone();
        prestige.ApplyTo(stats);
        return stats;
    }

    private static object Half(Upgrade upgrade) => new { hero = upgrade.Class.ToString(), card = upgrade.Name };

    private static IEnumerable<float> Ranks(int count, Func<int, float> at) => Enumerable.Range(1, count).Select(at);

    private static object DescribeDungeon(Dungeon dungeon, int index)
    {
        var config = new SimConfig();
        dungeon.ApplyTo(config);
        return new
        {
            kind = dungeon.Kind.ToString(), dungeon.Name, dungeon.Hint, boss = dungeon.BossName, bossStats = Fields(config.Boss),
            moves = config.BossMoves.Select(m => m.ToString()), summon = config.BossSummon.ToString(), summons = config.BossSummons,
            lastMoves = config.BossLastMoves.Select(m => m.ToString()), deepMove = config.BossDeepMove.ToString(),
            enemies = config.Spawns.OrderBy(s => s.FromWave).Select(s => new { name = s.Type.ToString(), wave = s.FromWave }),
            layouts = config.Map.Layouts.Distinct().Select(l => l.ToString()), map = Fields(config.Map),
            danger = config.EscapeDanger.ToString(), rune = Rune.OfBoss(dungeon).Name
        };
    }

    private static Dictionary<string, object> Stats(HeroStats stats) => Fields(stats);

    /// <summary>Every number and name in an object. What is zero or false is left out.</summary>
    private static Dictionary<string, object> Fields(object from)
    {
        var fields = new Dictionary<string, object>();
        foreach (FieldInfo field in from.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            object value = field.GetValue(from);
            if (value is float number && number != 0f) fields[field.Name] = Math.Round(number, 3);
            else if (value is int whole && whole != 0) fields[field.Name] = whole;
            else if (value is true) fields[field.Name] = true;
            else if (value is string text) fields[field.Name] = text;
            else if (value is Enum) fields[field.Name] = value.ToString();
        }

        return fields;
    }

    private static string ColorOf(string numbers) => "#" + string.Concat(numbers.Split(',')
        .Select(n => ((int)MathF.Round(float.Parse(n.Trim().TrimEnd('f'), System.Globalization.CultureInfo.InvariantCulture) * 255f)).ToString("x2")));

    /// <summary>One hero with a prestige class among three plain ones, against enemies that are tougher than usual.</summary>
    /// <param name="only">The other classes keep the results that are in the file. Empty to play them all.</param>
    private static object PlayBots(string file, HeroClass[] only)
    {
        var results = new List<object>();
        JsonElement[] before = only.Length == 0 ? null
            : JsonDocument.Parse(File.ReadAllText(file)).RootElement.GetProperty("results").EnumerateArray().ToArray();
        foreach (HeroClass heroClass in Classes)
        {
            if (before != null && !only.Contains(heroClass))
            {
                results.AddRange(before.Where(r => r.GetProperty("hero").GetString() == heroClass.ToString()).Cast<object>());
                continue;
            }

            foreach (PrestigeClass prestige in PrestigeClass.For(heroClass).Prepend(null))
            {
                results.Add(Compare(heroClass, prestige, PlaceOf(heroClass)));
            }

            Console.WriteLine(heroClass);
        }

        return new { runs = BotRuns, difficulty = BotDifficulty, results };
    }

    /// <summary>Whose place a class takes in the party of Paladin, Ranger, Wizard and Cleric.</summary>
    private static int PlaceOf(HeroClass heroClass)
    {
        switch (heroClass)
        {
            case HeroClass.Paladin:
            case HeroClass.Barbarian:
            case HeroClass.Fighter: return 0;
            case HeroClass.Wizard: return 2;
            case HeroClass.Cleric:
            case HeroClass.Druid:
            case HeroClass.Bard:
            case HeroClass.Shaman: return 3;
            default: return 1;
        }
    }

    private static object Compare(HeroClass heroClass, PrestigeClass prestige, int place)
    {
        var party = new[] { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };
        HeroClass replaced = party[place];
        party[place] = heroClass;
        CombatSim[] runs = Enumerable.Range(1, BotRuns).AsParallel().Select(seed =>
        {
            var config = new SimConfig { EnemyHealthScale = BotDifficulty, EnemyDamageScale = BotDifficulty };
            Dungeon.Crypt.ApplyTo(config);
            HeroSetup[] heroes = party.Select((c, i) =>
            {
                HeroStats stats = config.StatsFor(c).Clone();
                if (i == place) PrestigeClass.ApplyTo(stats, prestige, null);
                return new HeroSetup(c, stats, i == place ? prestige : null);
            }).ToArray();
            var sim = new CombatSim(config, seed, heroes) { AutoCast = true };
            Vector2 move = Vector2.Zero;
            float nextDecision = 0f;
            while (!sim.IsOver && sim.Time < 600f)
            {
                if (sim.IsChoosing) sim.Choose(0);
                Bots.DecideAtGate(sim);
                // Between walls a new plan every step only makes the party tremble.
                if (sim.Time >= nextDecision)
                {
                    move = Bots.Kite(sim);
                    nextDecision = sim.Time + 0.15f;
                }

                sim.Step(move);
            }

            return sim;
        }).ToArray();

        return new
        {
            hero = heroClass.ToString(), prestige = prestige?.Id ?? "", replaced = replaced.ToString(),
            won = runs.Count(r => r.Outcome == RunOutcome.Won) * 100 / BotRuns,
            damage = (int)MathF.Round(100f * runs.Sum(r => r.Heroes[place].DamageDealt) / runs.Sum(r => r.Heroes.Sum(h => h.DamageDealt))),
            blocked = (int)MathF.Round(runs.Average(r => r.Heroes[place].DamageBlocked)),
            fallen = MathF.Round((float)runs.Average(r => r.HeroesFallen), 1)
        };
    }
}
