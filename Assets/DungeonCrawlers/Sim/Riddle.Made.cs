using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // The riddles that the faces make up themselves, with other numbers, names and words each time.
    public sealed partial class Riddle
    {
        private static readonly string[] Goblins = { "Snag", "Grik", "Mub", "Zot", "Fizz", "Rab" };
        private static readonly string[] Chests = { "red", "blue", "green" };
        private static readonly string[] Places = { "first", "second", "third", "last" };

        /// <summary>For inscriptions. The wrong answers have as many letters as the right one, so counting them does not help.</summary>
        private static readonly string[] Words =
        {
            "TORCH", "SWORD", "GHOST", "CROWN", "SKULL", "RIVER", "TROLL", "FLAME", "STONE", "WITCH", "ARROW", "QUEEN",
            "DRAGON", "WIZARD", "GOBLIN", "SHIELD", "CASTLE", "POTION", "HAMMER", "SPIDER", "SHADOW", "CANDLE", "TEMPLE", "MIRROR",
            "DUNGEON", "WARRIOR", "SORCERY", "LANTERN", "CRYSTAL", "TREASON", "CHAMBER", "VAMPIRE",
            "SKELETON", "TREASURE", "GARGOYLE", "BLIZZARD", "FORTRESS", "SCORPION"
        };

        private static readonly IReadOnlyList<Source> Makers = new[]
        {
            new Source(RiddleKind.Numbers, "legs", (sim, random) =>
            {
                int goblins = Between(random, 2, 6), spiders = Between(random, 2, 5);
                return Count(RiddleKind.Numbers, $"{goblins} goblins ride on {spiders} giant spiders. How many legs is that?", goblins * 2 + spiders * 8, random,
                    goblins * 2 + spiders * 6, goblins * 4 + spiders * 8, spiders * 8);
            }),
            new Source(RiddleKind.Numbers, "heads", (sim, random) =>
            {
                int horses = Between(random, 2, 7), knights = Between(random, 2, 7);
                return Count(RiddleKind.Numbers, $"In a stable stand knights and horses. I count {horses + knights} heads and {horses * 4 + knights * 2} legs. How many horses?",
                    horses, random, knights, horses + knights);
            }),
            new Source(RiddleKind.Numbers, "sheath", (sim, random) =>
            {
                int sheath = Between(random, 2, 9) * 5, more = Between(random, 3, 9) * 10;
                return Count(RiddleKind.Numbers, $"A sword and its sheath cost {sheath * 2 + more} gold. The sword costs {more} more than the sheath. What does the sheath cost?",
                    sheath, random, sheath * 2, more, sheath * 2 + more);
            }),
            new Source(RiddleKind.Numbers, "well", (sim, random) =>
            {
                int up = Between(random, 3, 5), down = Between(random, 1, up - 1), days = Between(random, 4, 8);
                int depth = up + (days - 1) * (up - down);
                return Count(RiddleKind.Numbers, $"A slime sits in a well {depth} feet deep. Each day it climbs {up} feet, and each night it slides back {down}. On which day is it out?",
                    days, random, (depth + up - down - 1) / (up - down), depth / up, days + 1);
            }),
            new Source(RiddleKind.Numbers, "smiths", (sim, random) =>
            {
                int few = Between(random, 3, 8), many = few * Between(random, 3, 12);
                return Count(RiddleKind.Numbers, $"{few} smiths forge {few} swords in {few} days. How many days do {many} smiths need for {many} swords?",
                    few, random, many, 1, many / few);
            }),
            new Source(RiddleKind.Numbers, "torches", (sim, random) =>
            {
                int torches = Between(random, 3, 6), minutes = Between(random, 2, 6) * 10;
                return Count(RiddleKind.Numbers, $"One torch burns for {minutes} minutes. How many minutes do {torches} torches burn if you light them all at once?",
                    minutes, random, minutes * torches, minutes / 2, minutes + torches);
            }),
            new Source(RiddleKind.Numbers, "mugs", (sim, random) =>
            {
                int heroes = Between(random, 4, 8);
                return Count(RiddleKind.Numbers, $"{heroes} heroes sit in a tavern. Everyone clinks mugs with everyone else once. How many clinks do you hear?",
                    heroes * (heroes - 1) / 2, random, heroes * (heroes - 1), heroes, heroes * heroes);
            }),
            new Source(RiddleKind.Numbers, "share", (sim, random) =>
            {
                int each = Between(random, 5, 20), greed = Between(random, 2, 9) * 2;
                return Count(RiddleKind.Numbers, $"Four heroes find {each * 4 + greed} coins. The Rogue pockets {greed} first, and then all four share the rest. How many does the Rogue have?",
                    each + greed, random, each, each + greed / 2, each + greed * 2);
            }),
            new Source(RiddleKind.Numbers, "stairs", (sim, random) =>
            {
                int floors = Between(random, 3, 7), steps = Between(random, 6, 15);
                return Count(RiddleKind.Numbers, $"From the first floor of a tower to the second are {steps} steps, and so on up. How many steps is it from the first to floor {floors}?",
                    steps * (floors - 1), random, steps * floors, steps * (floors + 1), steps * (floors - 1) + 1);
            }),
            new Source(RiddleKind.Numbers, "coins", (sim, random) =>
            {
                // Can be shared by two and by three, so it is a multiple of six.
                int coins = Between(random, 1, 5) * 6;
                return new Riddle(RiddleKind.Numbers, $"A dwarf has between {coins - 4} and {coins + 4} coins. They can be shared evenly by two and also by three. How many are there?",
                    $"{coins}", $"{coins - 2}", $"{coins + 3}", $"{coins + 2}");
            }),

            Row("add", random =>
            {
                int first = Between(random, 2, 20), step = Between(random, 3, 13);
                return i => first + i * step;
            }),
            Row("double", random =>
            {
                int first = Between(random, 2, 7);
                return i => first << i;
            }),
            Row("fewer", random =>
            {
                int step = Between(random, 3, 9), last = Between(random, 1, 9);
                return i => last + (5 - i) * step;
            }),
            Row("growing", random =>
            {
                int first = Between(random, 1, 9), step = Between(random, 1, 3);
                return i => first + step * i * (i + 1) / 2;
            }),
            Row("squares", random =>
            {
                int first = Between(random, 1, 5);
                return i => (first + i) * (first + i);
            }),
            Row("sum", random =>
            {
                int one = Between(random, 1, 5), two = one + Between(random, 1, 4);
                return i =>
                {
                    (int a, int b) = (one, two);
                    for (int k = 0; k < i; k++) (a, b) = (b, a + b);
                    return a;
                };
            }, "Each needs the two before it."),
            Row("zigzag", random =>
            {
                int first = Between(random, 5, 15), up = Between(random, 5, 9), down = Between(random, 1, 4);
                return i => first + (i + 1) / 2 * up - i / 2 * down;
            }),

            new Source(RiddleKind.Liars, "thieves", (sim, random) => Liars(Shuffle(Goblins, random).Take(4).ToArray(), random)),
            new Source(RiddleKind.Liars, "one liar", (sim, random) => Liars(Shuffle(Goblins, random).Take(4).ToArray(), random, 3)),
            new Source(RiddleKind.Liars, "chests", (sim, random) => Inscribed(1, random)),
            new Source(RiddleKind.Liars, "one false", (sim, random) => Inscribed(2, random)),

            new Source(RiddleKind.Order, "race", (sim, random) => Ranked(random, "Four heroes ran a race.", "came in", "Who came in")),
            new Source(RiddleKind.Order, "queue", (sim, random) => Ranked(random, "Four heroes walked in single file.", "walked", "Who walked")),
            new Source(RiddleKind.Order, "watch", (sim, random) => Ranked(random, "Four heroes kept watch, one after the other.", "watched", "Who watched")),

            new Source(RiddleKind.Inscription, "vowels", (sim, random) => Inscription(random,
                w => new string(w.Where(l => !"AEIOU".Contains(l)).ToArray()), "Time has eaten the vowels of my word: {0}. What was it?")),
            new Source(RiddleKind.Inscription, "next", (sim, random) => Inscription(random,
                w => new string(w.Select(l => l == 'Z' ? 'A' : (char)(l + 1)).ToArray()), "I wrote down the next letter of the alphabet instead of each right one: {0}. What is my word?")),
            new Source(RiddleKind.Inscription, "before", (sim, random) => Inscription(random,
                w => new string(w.Select(l => l == 'A' ? 'Z' : (char)(l - 1)).ToArray()), "I wrote down the letter before each right one: {0}. What is my word?")),
            new Source(RiddleKind.Inscription, "mixed", (sim, random) => Inscription(random,
                w => new string(Shuffle(w, random).ToArray()), "The letters fell off the wall, and a goblin put them back: {0}. What stood there?")),
            new Source(RiddleKind.Inscription, "every other", (sim, random) => Inscription(random,
                w => string.Concat(w.Select(l => $"{l}{(char)('A' + Pick(random, 26))}")), "Read every other letter, beginning with the first: {0}")),

            new Source(RiddleKind.Lore, "boss", (sim, random) =>
            {
                List<Dungeon> all = Shuffle(Dungeon.All, random);
                return new Riddle(RiddleKind.Lore, $"Who rules {InText(all[0])}?", all[0].Bosses[0].Name, all.Skip(1).Take(3).Select(d => d.Bosses[0].Name).ToArray());
            }),
            new Source(RiddleKind.Lore, "home", (sim, random) =>
            {
                List<Dungeon> all = Shuffle(Dungeon.All, random);
                return new Riddle(RiddleKind.Lore, $"Where would you have to go to meet {Lower(all[0].Bosses[0].Name)}?", all[0].Name, all.Skip(1).Take(3).Select(d => d.Name).ToArray());
            }),
            new Source(RiddleKind.Lore, "people", (sim, random) =>
            {
                List<Race> all = Shuffle(Race.All, random);
                return Names(new Riddle(RiddleKind.Lore, $"Of which people is this said? \"{all[0].Description}\"", all[0].Name, all.Skip(1).Take(3).Select(r => r.Name).ToArray()));
            }),
            new Source(RiddleKind.Lore, "prestige", (sim, random) =>
            {
                PrestigeClass path = Pick(random, PrestigeClass.All);
                List<HeroClass> others = Shuffle(PrestigeClass.All.Select(p => p.Class).Distinct().Where(c => c != path.Class), random);
                return Names(new Riddle(RiddleKind.Lore, $"Who can grow into {(IsVowel(path.Name[0]) ? "an" : "a")} {path.Name} one day?", path.Class.ToString(),
                    others.Take(3).Select(c => c.ToString()).ToArray()));
            }),
            new Source(RiddleKind.Lore, "monsters", (sim, random) =>
            {
                Dungeon dungeon = Pick(random, Dungeon.All);
                EnemyType[] here = MonstersOf(dungeon);
                List<EnemyType> others = Shuffle(Dungeon.All.SelectMany(MonstersOf).Distinct().Except(here), random);
                return new Riddle(RiddleKind.Lore, $"Only one of these is at home in {InText(dungeon)}. Which?", Spell(Pick(random, here)),
                    others.Take(3).Select(Spell).ToArray());
            }),

            new Source(RiddleKind.Journey, "chests", (sim, random) => sim.ChestsOpened == 0 ? null
                : Count(RiddleKind.Journey, "When you first stood before me, how many chests had you opened in this dungeon?", sim.ChestsOpened, random)),
            new Source(RiddleKind.Journey, "kills", (sim, random) =>
            {
                int about = sim.Kills / 10 * 10;
                return about < 40 ? null : new Riddle(RiddleKind.Journey, "When you first stood before me, about how many monsters had you slain?",
                    $"{about}", $"{about / 20 * 10}", $"{about * 2}", $"{about * 4}");
            }),
            new Source(RiddleKind.Journey, "damage", (sim, random) => MostOf(sim, h => h.DamageDealt, "Who of you had hurt the monsters most")),
            new Source(RiddleKind.Journey, "healing", (sim, random) => MostOf(sim, h => h.HealthRestored, "Who of you had healed the most wounds")),
            new Source(RiddleKind.Journey, "formation", (sim, random) => Names(new Riddle(RiddleKind.Journey, "In which formation did you first walk up to me?",
                sim.Formation.ToString(), Enum.GetValues(typeof(Formation)).Cast<Formation>().Where(f => f != sim.Formation).Select(f => f.ToString()).Append("In a circle").ToArray()))),
            new Source(RiddleKind.Journey, "place", (sim, random) =>
            {
                List<Dungeon> others = Shuffle(Dungeon.All.Where(d => d != sim.Config.Dungeon), random);
                return new Riddle(RiddleKind.Journey, "I have been here so long that I forgot: what do they call this place?", sim.Config.Dungeon.Name,
                    others.Take(3).Select(d => d.Name).ToArray());
            })
        };

        private static Riddle Names(Riddle riddle)
        {
            riddle.HasNames = true;
            return riddle;
        }

        /// <param name="traps">Where a mistake would lead. Those that are not possible are left out, and numbers close by fill up the rest.</param>
        private static Riddle Count(RiddleKind kind, string question, int answer, SimRandom random, params int[] traps)
        {
            var wrong = traps.Where(t => t > 0 && t != answer).Distinct().Take(3).ToList();
            while (wrong.Count < 3)
            {
                int near = answer + Between(random, -3, 4);
                if (near >= 0 && near != answer && !wrong.Contains(near)) wrong.Add(near);
            }

            return new Riddle(kind, question, $"{answer}", wrong.Select(w => $"{w}").ToArray());
        }

        /// <param name="start">Draws a rule that gives each number of the row, counted from 0.</param>
        private static Source Row(string name, Func<SimRandom, Func<int, int>> start, string help = "") => new Source(RiddleKind.Sequence, name, (sim, random) =>
        {
            const int shown = 5;
            Func<int, int> rule = start(random);
            int next = rule(shown), last = rule(shown - 1), before = rule(shown - 2);
            return Count(RiddleKind.Sequence, $"Runes light up one after the other: {string.Join(", ", Enumerable.Range(0, shown).Select(rule))}. Which number comes next? {help}".Trim(),
                next, random, Pick(random, 2) == 0 ? next + 2 : next - 1, last + last - before, last + 1, next + 3);
        });

        /// <summary>Somebody took the crown, and everybody has something to say about it.</summary>
        /// <param name="truths">How many of the four tell the truth.</param>
        private static Riddle Liars(string[] names, SimRandom random, int truths = 1)
        {
            (string[] said, int thief) = Accuse(names.Length, truths, random, (speaker, other, isDenial) =>
                speaker == other ? isDenial ? "Not me." : null : isDenial ? $"Not {names[other]}." : $"It was {names[other]}.");
            string rule = truths == 1 ? "only one of them tells the truth" : "only one of them lies";
            return Names(new Riddle(RiddleKind.Liars, $"One of four goblins stole my crown, and {rule}. {string.Join(" ", names.Select((n, i) => $"{n}: \"{said[i]}\""))} Who has it?",
                names[thief], names.Where((n, i) => i != thief).ToArray()));
        }

        private static Riddle Inscribed(int truths, SimRandom random)
        {
            (string[] said, int full) = Accuse(Chests.Length, truths, random, (speaker, other, isDenial) =>
                speaker == other ? isDenial ? "It is not in here." : "It is in here." : isDenial ? $"It is not in the {Chests[other]} one." : $"It is in the {Chests[other]} one.");
            string rule = truths == 1 ? "Only one inscription is true." : "Only one inscription is false.";
            return new Riddle(RiddleKind.Liars, $"One of three chests holds gold. {rule} {string.Join(" ", Chests.Select((c, i) => $"{char.ToUpperInvariant(c[0])}{c.Substring(1)}: \"{said[i]}\""))} Where is it?",
                $"In the {Chests[full]} chest", Chests.Where((c, i) => i != full).Select(c => $"In the {c} chest").Append("In none of them").ToArray());
        }

        /// <summary>Draws one claim for everybody until they leave exactly one answer.</summary>
        /// <param name="say">Words for a claim about somebody, or null if nobody would say it.</param>
        private static (string[] Said, int Answer) Accuse(int count, int truths, SimRandom random, Func<int, int, bool, string> say)
        {
            while (true)
            {
                var about = new int[count];
                var isDenial = new bool[count];
                var said = new string[count];
                for (int i = 0; i < count; i++)
                    do
                    {
                        about[i] = Pick(random, count);
                        isDenial[i] = random.Next() < 0.5f;
                        said[i] = say(i, about[i], isDenial[i]);
                    } while (said[i] == null);

                if (said.Distinct().Count() < count) continue;
                int[] possible = Enumerable.Range(0, count).Where(g => Enumerable.Range(0, count).Count(i => about[i] == g != isDenial[i]) == truths).ToArray();
                if (possible.Length == 1) return (said, possible[0]);
            }
        }

        /// <summary>Clues about four heroes that leave one order, and not one clue too many.</summary>
        private static Riddle Ranked(SimRandom random, string story, string verb, string question)
        {
            string[] names = Shuffle(Enum.GetValues(typeof(HeroClass)).Cast<HeroClass>(), random).Take(4).Select(c => c.ToString()).ToArray();
            int[] places = Shuffle(Enumerable.Range(0, 4), random).ToArray();
            var clues = new List<(string Text, Func<int[], bool> Fits)>();
            for (int a = 0; a < 4; a++)
            {
                int one = a;
                foreach (int place in new[] { 0, 3 })
                    if (places[a] != place) clues.Add(($"The {names[a]} was not {Places[place]}.", p => p[one] != place));
                for (int b = 0; b < 4; b++)
                {
                    int other = b;
                    if (places[a] < places[b]) clues.Add(($"The {names[a]} {verb} before the {names[b]}.", p => p[one] < p[other]));
                    if (places[a] + 1 == places[b]) clues.Add(($"The {names[b]} {verb} right after the {names[a]}.", p => p[one] + 1 == p[other]));
                }
            }

            clues = Shuffle(clues, random);
            for (int i = clues.Count - 1; i >= 0; i--)
                if (Orders.Count(p => clues.Where((c, k) => k != i).All(c => c.Fits(p))) == 1) clues.RemoveAt(i);
            int asked = Pick(random, 4), who = Array.IndexOf(places, asked);
            return Names(new Riddle(RiddleKind.Order, $"{story} {string.Join(" ", clues.Select(c => c.Text))} {question} {Places[asked]}?",
                names[who], names.Where((n, i) => i != who).ToArray()));
        }

        /// <summary>Every way to give four heroes four places.</summary>
        private static readonly int[][] Orders = Enumerable.Range(0, 256).Select(i => new[] { i & 3, i >> 2 & 3, i >> 4 & 3, i >> 6 }).Where(p => p.Distinct().Count() == 4).ToArray();

        private static Riddle Inscription(SimRandom random, Func<string, string> hide, string question)
        {
            string word = Pick(random, Words), hidden = hide(word);
            while (hidden == word) hidden = hide(word);
            // Without vowels some words of the list could look alike.
            List<string> others = Shuffle(Words.Where(w => w.Length == word.Length && w != word), random);
            return new Riddle(RiddleKind.Inscription, string.Format(question, hidden), Title(word), others.Take(3).Select(Title).ToArray());
        }

        private static Riddle MostOf(CombatSim sim, Func<Hero, float> measure, string question)
        {
            Hero[] ranked = sim.Heroes.OrderByDescending(measure).ToArray();
            // Nobody could tell who it was if it was close, or if two heroes have the same name.
            if (measure(ranked[0]) < 200f || measure(ranked[0]) < measure(ranked[1]) * 1.3f || sim.Heroes.Select(h => h.Class).Distinct().Count() < CombatSim.PartySize) return null;
            return Names(new Riddle(RiddleKind.Journey, $"{question} when you first stood before me?", ranked[0].Class.ToString(), ranked.Skip(1).Select(h => h.Class.ToString()).ToArray()));
        }

        private static EnemyType[] MonstersOf(Dungeon dungeon)
        {
            var config = new SimConfig();
            dungeon.ApplyTo(config);
            return config.Spawns.Select(s => s.Type).Distinct().ToArray();
        }

        private static bool IsVowel(char letter) => "AEIOU".IndexOf(char.ToUpperInvariant(letter)) >= 0;
        private static string Title(string word) => word[0] + word.Substring(1).ToLowerInvariant();
        private static string Lower(string name) => name.StartsWith("The ", StringComparison.Ordinal) ? "the " + name.Substring(4) : name;
        private static string InText(Dungeon dungeon) => dungeon.Name.StartsWith("The ", StringComparison.Ordinal) ? Lower(dungeon.Name) : "the " + dungeon.Name;

        /// <summary>"WitchDoctor" becomes "A witch doctor".</summary>
        private static string Spell(EnemyType type)
        {
            string name = string.Concat(type.ToString().Select((l, i) => i > 0 && char.IsUpper(l) ? $" {char.ToLowerInvariant(l)}" : i == 0 ? $"{char.ToLowerInvariant(l)}" : $"{l}"));
            return $"{(IsVowel(name[0]) ? "An" : "A")} {name}";
        }
    }
}
