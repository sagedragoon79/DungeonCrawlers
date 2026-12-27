using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Altars with blessings, and idols with cursed gold.
    public sealed partial class CombatSim
    {
        private readonly List<Shrine> _shrines = new List<Shrine>();
        private readonly List<Blessing> _blessings = new List<Blessing>();

        /// <summary>Separate, so changing the shrines does not change which enemies or treasure come.</summary>
        private readonly SimRandom _shrineRandom;
        private int _nextShrine;
        private float _blessedSpeed = 1f;

        /// <summary>Every shrine that has appeared, used ones included.</summary>
        public IReadOnlyList<Shrine> Shrines => _shrines;

        /// <summary>
        /// The shrine that waits for an answer, or null. Meanwhile the run stands still, and <see cref="Choose"/>
        /// takes the index of one of its blessings. For an idol, 0 leaves the gold alone and 1 is the first of
        /// <see cref="SimConfig.Bargains"/>.
        /// </summary>
        public Shrine Offer { get; private set; }

        public IReadOnlyList<Blessing> Blessings => _blessings;

        /// <summary>How many curses the party carries.</summary>
        public int Curses { get; private set; }

        private float CursedHealth => 1f + Config.CurseEnemyHealth * Curses;
        private float CursedDamage => 1f + Config.CurseEnemyDamage * Curses;

        /// <summary>A standing Warlock takes one curse of a bargain upon themselves, where it harms nobody.</summary>
        public int CursesOf(Bargain bargain) =>
            Array.Exists(Heroes, h => !h.IsDown && h.Class == HeroClass.Warlock) ? Math.Max(0, bargain.Curses - 1) : bargain.Curses;

        private void UpdateShrines()
        {
            if (_nextShrine < Config.Shrines.Length && Time >= Config.Shrines[_nextShrine].AppearsAt)
            {
                ShrineStats stats = Config.Shrines[_nextShrine++];
                var shrine = new Shrine(stats, FindChestPoint(_shrineRandom), stats.Kind == ShrineKind.Altar ? DrawBlessings() : Array.Empty<Blessing>());
                _shrines.Add(shrine);
                Emit(SimEventType.ShrineAppeared, shrine.Position, Vector2.Zero, 1f, _shrines.Count - 1);
            }

            for (int i = 0; i < _shrines.Count; i++)
            {
                Shrine shrine = _shrines[i];
                // Otherwise the party could take the gold just before the last blow, when a curse no longer matters.
                if (_bossArrived && shrine.Kind == ShrineKind.Idol) shrine.IsOpen = true;
                if (Offer != null || !Charge(shrine)) continue;
                shrine.IsOpen = true;
                Offer = shrine;
                Emit(SimEventType.ShrineCharged, shrine.Position, Vector2.Zero, 2f, i);
            }
        }

        private Blessing[] DrawBlessings()
        {
            List<Blessing> left = Blessing.All.Except(_blessings).ToList();
            var drawn = new Blessing[Math.Min(Config.BlessingsPerAltar, left.Count)];
            for (int i = 0; i < drawn.Length; i++)
            {
                int pick = (int)(_shrineRandom.Next() * left.Count);
                drawn[i] = left[pick];
                left.RemoveAt(pick);
            }

            return drawn;
        }

        /// <returns>True when this step finished the charge.</returns>
        private bool Charge(Shrine shrine)
        {
            if (shrine.IsOpen || Vector2.Distance(shrine.Position, PartyPosition) > Config.ChestRadius) return false;
            shrine.Work += StepSeconds;
            for (int i = 0; i < PartySize && shrine.Kind == ShrineKind.Altar; i++)
            {
                if (Heroes[i].Stats.Prayer <= 0f || !IsFirstOfClass(i)) continue;
                if (shrine.Helpers.Add(i)) Emit(SimEventType.ShrineHelped, shrine.Position, Vector2.Zero, 0f, i);
                shrine.Work += Heroes[i].Stats.Prayer * StepSeconds;
            }

            return shrine.Progress >= 1f;
        }

        private void Answer(int index)
        {
            Shrine shrine = Offer;
            if (shrine.Kind == ShrineKind.Altar) Bless(shrine.Blessings[index]);
            else if (index > 0) Accept(Config.Bargains[index - 1]);
            Offer = null;
        }

        private void Bless(Blessing blessing)
        {
            _blessings.Add(blessing);
            _blessedSpeed *= blessing.WalkSpeed;
            foreach (Hero hero in Heroes)
            {
                float healthBefore = hero.Stats.MaxHealth;
                blessing.ApplyTo(hero.Stats);
                Heal(hero, hero.Stats.MaxHealth - healthBefore);
            }
        }

        private void Accept(Bargain bargain)
        {
            Gold += bargain.Gold * Config.GoldScale;
            float healthBefore = CursedHealth;
            Curses += CursesOf(bargain);
            // Enemies already in the room feel it too.
            float growth = CursedHealth / healthBefore;
            for (int i = 0; i < EnemyCount; i++)
            {
                _enemies[i].Health *= growth;
                _enemies[i].MaxHealth *= growth;
            }
        }
    }
}
