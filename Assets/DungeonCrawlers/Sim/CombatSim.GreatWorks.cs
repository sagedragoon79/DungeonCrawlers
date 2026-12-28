using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What the great works of the guild do in a run: free cards at the start, and a second chance from the phoenix.
    public sealed partial class CombatSim
    {
        private const float PhoenixHealth = 0.6f;
        private const float PhoenixShieldSeconds = 6f;
        private const float PhoenixRadius = 5f;
        private const float PhoenixPush = 2.5f;

        /// <summary>Shares of an enemy's full health, so the flames matter at every depth.</summary>
        private const float PhoenixDamage = 0.6f;
        private const float PhoenixBossDamage = 0.04f;

        /// <summary>Upgrade cards that do not need a level-up.</summary>
        private int _freeCards;
        private bool _phoenixBurns;

        /// <summary>How often the phoenix can still raise a party that has fallen.</summary>
        public int SecondChances { get; private set; }

        private void BeginGreatWorks()
        {
            _freeCards = Config.FreeCards;
            SecondChances = Config.SecondChances;
        }

        /// <summary>Call when all heroes are down.</summary>
        /// <returns>False when the run is lost.</returns>
        private bool Rise()
        {
            // The oath is stronger than any statue.
            if (SecondChances == 0 || Follows(RunRule.Sacrifice)) return false;
            SecondChances--;
            for (int i = 0; i < PartySize; i++) StandUp(i, PhoenixHealth);
            _boostTimes[(int)PickupType.Shield] = MathF.Max(_boostTimes[(int)PickupType.Shield], PhoenixShieldSeconds);
            // The enemies are taking their turn right now, so the flames follow in the next step.
            _phoenixBurns = true;
            Emit(SimEventType.PhoenixRose, PartyPosition, Vector2.Zero, PhoenixRadius, 0);
            return true;
        }

        private void BurnAroundPhoenix()
        {
            if (!_phoenixBurns) return;
            _phoenixBurns = false;
            _grid.Query(PartyPosition, PhoenixRadius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || !Touches(_enemies[i], PartyPosition, PhoenixRadius)) continue;
                Push(ref _enemies[i], PartyPosition, PhoenixPush);
                Smite(i, _enemies[i].MaxHealth * (_enemies[i].IsBoss ? PhoenixBossDamage : PhoenixDamage));
            }
        }
    }
}
