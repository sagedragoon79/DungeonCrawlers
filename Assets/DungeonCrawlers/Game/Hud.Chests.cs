using DungeonCrawlers.Sim;

namespace DungeonCrawlers.Game
{
    // What the party says about chests with a trap or with teeth.
    public sealed partial class Hud
    {
        /// <returns>False if the event is about something else.</returns>
        private bool ReadChestEvent(CombatSim sim, in SimEvent simEvent)
        {
            int scout = MapInfo.ScoutOf(sim);
            switch (simEvent.Type)
            {
                case SimEventType.ChestTrapFound:
                    if (scout >= 0) ShowNews(scout, "Wait, a trap!");
                    Call("A trap! Stay in the ring to disarm it", MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.ChestTrapDisarmed:
                    Call("Trap disarmed", MapInfo.Rebuilt, simEvent);
                    return true;
                case SimEventType.ChestTrapSprung:
                    Call("It was trapped! Run!", MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.MimicWoke:
                    ShowBanner(_kit.Art.Enemies[(int)EnemyType.Mimic][0], MapInfo.Armed, "That is no chest, it is a mimic!");
                    return true;
                default:
                    return false;
            }
        }
    }
}
