using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // The quest board and the titles heroes earn there.
    public sealed partial class Profile
    {
        /// <summary>What the latest run has already added to each quest, in the order of <see cref="Quest.All"/>.</summary>
        private readonly int[] _questsKept = new int[Quest.All.Count];
        private readonly List<Quest> _questsDone = new List<Quest>();

        /// <summary>The quests that were finished by the latest run, as far as it has been kept.</summary>
        public IReadOnlyList<Quest> QuestsDoneInRun => _questsDone;

        /// <param name="run">The latest run, to include what it has not kept yet, or null.</param>
        /// <returns>At most the quest's target.</returns>
        public int ProgressOf(Quest quest, CombatSim run = null)
        {
            // A finished quest stays finished.
            if (IsClaimed(quest)) return quest.Target;
            int progress = quest.IsInTown ? quest.CountIn(this) : RankOf(Data.QuestProgress, quest.Id);
            if (run != null && run == _run && !run.IsPractice) progress += quest.CountIn(run) - _questsKept[IndexOf(quest)];
            return Math.Min(progress, quest.Target);
        }

        public bool IsDone(Quest quest) => ProgressOf(quest) >= quest.Target;

        public bool IsClaimed(Quest quest) => Data.QuestsClaimed.Contains(quest.Id);

        public bool CanClaim(Quest quest) => !IsClaimed(quest) && IsDone(quest);

        /// <summary>Collects the gold and puts the quest's card among those on offer.</summary>
        public bool Claim(Quest quest)
        {
            if (!CanClaim(quest)) return false;
            Data.QuestsClaimed.Add(quest.Id);
            Data.Gold += quest.Gold;
            return true;
        }

        /// <summary>The title the hero goes by, or null.</summary>
        public static string EpithetOf(HeroProgress hero) =>
            hero.Titles.Contains(hero.Title) ? Quest.Find(hero.Title)?.Title : null;

        /// <summary>Such as "Mara the Unbroken", or just "Mara".</summary>
        public static string FullNameOf(HeroProgress hero)
        {
            string epithet = EpithetOf(hero);
            return epithet == null ? NameOf(hero) : $"{NameOf(hero)} {epithet}";
        }

        /// <summary>Moves on to the hero's next title. After the last one they go without, and then it starts over.</summary>
        /// <returns>False for a hero without titles.</returns>
        public bool NextTitle(HeroProgress hero)
        {
            // Leaves out titles this version of the game does not know.
            List<string> titles = hero.Titles.Where(t => Quest.Find(t) != null).ToList();
            if (titles.Count == 0) return false;
            // Someone without a title has index -1, so the first is next.
            int next = titles.IndexOf(hero.Title) + 1;
            hero.Title = next < titles.Count ? titles[next] : "";
            return true;
        }

        private void BeginQuests(SimConfig config)
        {
            Array.Clear(_questsKept, 0, _questsKept.Length);
            _questsDone.Clear();
            foreach (Quest quest in Quest.All)
                if (quest.Card != null && IsClaimed(quest)) config.UnlockedCards.Add(quest.Card);
        }

        private void KeepQuests(CombatSim run)
        {
            for (int i = 0; i < Quest.All.Count; i++)
            {
                Quest quest = Quest.All[i];
                int counted = quest.CountIn(run), added = counted - _questsKept[i];
                _questsKept[i] = counted;
                if (added <= 0 || IsDone(quest)) continue;
                Raise(Data.QuestProgress, quest.Id, Math.Min(added, quest.Target - ProgressOf(quest)));
                if (!IsDone(quest)) continue;
                _questsDone.Add(quest);
                if (quest.Title.Length > 0) GiveTitle(quest);
            }
        }

        private void GiveTitle(Quest quest)
        {
            foreach (HeroProgress hero in _runHeroes)
            {
                hero.Titles.Add(quest.Id);
                // The first is worn right away. After that the player decides.
                if (EpithetOf(hero) == null) hero.Title = quest.Id;
            }
        }

        private static int IndexOf(Quest quest)
        {
            for (int i = 0; i < Quest.All.Count; i++)
                if (Quest.All[i] == quest) return i;
            throw new ArgumentException("Not on the board.", nameof(quest));
        }
    }
}
