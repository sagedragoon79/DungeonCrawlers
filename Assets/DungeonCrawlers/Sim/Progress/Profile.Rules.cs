using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // What the player chooses for the next run: an omen from the fortune teller, a patron at the temple and oaths at the gate.
    public sealed partial class Profile
    {
        private const int OmensDrawn = 3;

        /// <summary>Separate, so drawing omens does not change who comes to the tavern.</summary>
        private readonly SimRandom _fortune;
        private bool _omenSpent;

        /// <summary>A new player meets the plain game first. The first victory opens the rest.</summary>
        public bool RulesAreOpen => Data.DeepestDepth > 1;

        /// <summary>The three omens to choose from.</summary>
        public IEnumerable<RunRule> Omens => Data.Omens.Select(RunRule.Find);

        /// <summary>The omen of the next run, or null.</summary>
        public RunRule Omen => RunRule.Find(Data.Omen);

        /// <summary>The god the party prays to until the player changes it, or null.</summary>
        public RunRule Patron => RunRule.Find(Data.Patron);

        /// <summary>The oaths for the next run and every one after it, until the player takes them back.</summary>
        public IEnumerable<RunRule> Oaths => RunRule.Oaths.Where(HasSworn);

        /// <summary>How much more gold the oaths bring, in percent.</summary>
        public int OathReward => Oaths.Sum(o => o.Reward);

        public bool HasSworn(RunRule oath) => Data.Oaths.Contains(oath.Id);

        /// <summary>Takes one of the omens on offer, or gives it back.</summary>
        public bool SwitchOmen(RunRule omen)
        {
            if (!RulesAreOpen || !Data.Omens.Contains(omen.Id)) return false;
            Data.Omen = Data.Omen == omen.Id ? "" : omen.Id;
            return true;
        }

        public static int NewOmensPrice => Prices.NewOmens;

        public bool CanBuyNewOmens => RulesAreOpen && Gold >= NewOmensPrice;

        public bool BuyNewOmens()
        {
            if (!CanBuyNewOmens) return false;
            Data.Gold -= NewOmensPrice;
            DrawOmens();
            return true;
        }

        /// <summary>Prays to a god, or stops doing so.</summary>
        public bool SwitchPatron(RunRule patron)
        {
            if (!RulesAreOpen || patron.Kind != RunRuleKind.Patron) return false;
            Data.Patron = Data.Patron == patron.Id ? "" : patron.Id;
            return true;
        }

        /// <summary>Swears an oath, or takes it back.</summary>
        public bool SwitchOath(RunRule oath)
        {
            if (!RulesAreOpen || oath.Kind != RunRuleKind.Oath) return false;
            if (!Data.Oaths.Remove(oath.Id)) Data.Oaths.Add(oath.Id);
            return true;
        }

        /// <summary>Clears up what an older or newer version of the game left in the save.</summary>
        private void LoadRules()
        {
            bool isComplete = Data.Omens.Distinct().Count(id => RunRule.Find(id)?.Kind == RunRuleKind.Omen) == OmensDrawn;
            if (!isComplete || Data.Omens.Count != OmensDrawn) DrawOmens();
            if (!Data.Omens.Contains(Data.Omen)) Data.Omen = "";
            if (Patron?.Kind != RunRuleKind.Patron) Data.Patron = "";
        }

        /// <summary>Three new ones, none of which was on offer just before.</summary>
        private void DrawOmens()
        {
            List<RunRule> left = RunRule.Omens.Where(o => !Data.Omens.Contains(o.Id)).ToList();
            Data.Omens.Clear();
            Data.Omen = "";
            for (int i = 0; i < OmensDrawn; i++)
            {
                RunRule drawn = left[(int)(_fortune.Next() * left.Count)];
                left.Remove(drawn);
                Data.Omens.Add(drawn.Id);
            }
        }

        private void FollowRules(SimConfig config)
        {
            _omenSpent = false;
            if (!RulesAreOpen) return;
            if (Omen != null) config.Follow(Omen);
            if (Patron != null) config.Follow(Patron);
            foreach (RunRule oath in Oaths) config.Follow(oath);
        }

        /// <summary>An omen is over as soon as its run counts, so nobody can keep one by leaving early.</summary>
        private void SpendOmen(CombatSim run)
        {
            if (_omenSpent || run.Time <= 0f) return;
            _omenSpent = true;
            DrawOmens();
        }
    }
}
