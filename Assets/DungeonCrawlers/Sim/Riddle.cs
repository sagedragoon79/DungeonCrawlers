using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>What sort of thinking a riddle wants. The faces ask for another sort each time.</summary>
    public enum RiddleKind
    {
        /// <summary>"I have teeth but never eat." What am I?</summary>
        WhatAmI,

        /// <summary>The obvious answer is wrong.</summary>
        Trick,

        /// <summary>The last word of a verse is missing.</summary>
        Rhyme,

        /// <summary>One word with two meanings, or hidden in another.</summary>
        Wordplay,

        /// <summary>One of four does not belong.</summary>
        OddOneOut,

        /// <summary>About the monsters, bosses, peoples and heroes of the game.</summary>
        Lore,

        // The rest are made up on the spot, so they are never the same twice.

        /// <summary>A little arithmetic with a story.</summary>
        Numbers,

        /// <summary>What comes next?</summary>
        Sequence,

        /// <summary>Some of them lie.</summary>
        Liars,

        /// <summary>Who came first, and who came last?</summary>
        Order,

        /// <summary>A word that has crumbled, or was written in a secret way.</summary>
        Inscription,

        /// <summary>About what this party has done in this run.</summary>
        Journey
    }

    /// <summary>What a stone face asks. Exactly one answer is right.</summary>
    public sealed partial class Riddle
    {
        /// <summary>The kinds asked last that do not come up again yet.</summary>
        private const int KindsToRest = 6;

        public readonly RiddleKind Kind;
        public readonly string Question;
        public readonly string Answer;
        public readonly IReadOnlyList<string> Wrong;

        /// <summary>The answers are names, so they keep their capital letter inside a sentence.</summary>
        public bool HasNames { get; private set; }

        private Riddle(RiddleKind kind, string question, string answer, params string[] wrong)
        {
            Kind = kind;
            Question = question;
            Answer = answer;
            Wrong = wrong;
        }

        /// <summary>One written riddle, or a way to make up any number of them.</summary>
        private sealed class Source
        {
            /// <summary>Kept in save files. It starts with the name of the kind.</summary>
            public readonly string Id;
            public readonly RiddleKind Kind;

            /// <summary>Gives null when there is nothing to ask, such as about a run that has only begun.</summary>
            public readonly Func<CombatSim, SimRandom, Riddle> Make;

            public Source(RiddleKind kind, string name, Func<CombatSim, SimRandom, Riddle> make)
            {
                Id = $"{kind}-{name}";
                Kind = kind;
                Make = make;
            }
        }

        // Built when it is first needed, because the lists in the other files may not be there before.
        private static ILookup<RiddleKind, Source> Sources => _sources ??=
            Written.Select(r => new Source(r.Kind, Mark(r.Question), (sim, random) => r)).Concat(Makers).ToLookup(s => s.Kind);

        private static ILookup<RiddleKind, Source> _sources;

        /// <summary>Ids of everything there is to ask.</summary>
        internal static IEnumerable<string> Ids => Sources.SelectMany(s => s).Select(s => s.Id);

        /// <summary>Something the party has not heard for as long as possible.</summary>
        /// <param name="asked">Ids of the riddles asked so far, the latest last. The new one is added.</param>
        internal static Riddle Choose(CombatSim sim, List<string> asked, SimRandom random)
        {
            var resting = new HashSet<string>(Enumerable.Reverse(asked).Select(id => id.Split('-')[0]).Distinct().Take(KindsToRest));
            // Those that rest only come up if nobody else has anything to ask.
            foreach (IGrouping<RiddleKind, Source> kind in Shuffle(Sources, random).OrderBy(k => resting.Contains(k.Key.ToString()) ? 1 : 0))
            foreach (Source source in Shuffle(kind, random).OrderBy(s => asked.LastIndexOf(s.Id)))
            {
                Riddle riddle = source.Make(sim, random);
                if (riddle == null) continue;
                // Only the last time counts, so the list never grows longer than the book.
                asked.Remove(source.Id);
                asked.Add(source.Id);
                return riddle;
            }

            throw new InvalidOperationException("The faces have nothing to ask.");
        }

        private static List<T> Shuffle<T>(IEnumerable<T> items, SimRandom random)
        {
            List<T> list = items.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int other = Pick(random, i + 1);
                (list[i], list[other]) = (list[other], list[i]);
            }

            return list;
        }

        private static int Pick(SimRandom random, int count) => (int)(random.Next() * count);
        private static T Pick<T>(SimRandom random, IReadOnlyList<T> items) => items[Pick(random, items.Count)];

        /// <summary>Both ends included.</summary>
        private static int Between(SimRandom random, int least, int most) => least + Pick(random, most - least + 1);

        /// <summary>A short mark that stays the same on every device and in every version, unlike string.GetHashCode.</summary>
        private static string Mark(string text)
        {
            uint mark = 2166136261;
            foreach (char letter in text) mark = unchecked((mark ^ letter) * 16777619);
            return mark.ToString("x8");
        }
    }
}
