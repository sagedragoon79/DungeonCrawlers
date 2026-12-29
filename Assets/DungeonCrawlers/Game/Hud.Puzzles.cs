using DungeonCrawlers.Sim;

namespace DungeonCrawlers.Game
{
    // News about the puzzle of a floor.
    public sealed partial class Hud
    {
        /// <summary>The stones whose tune the party has been asked to walk.</summary>
        private StonePuzzle _toldOf;

        /// <returns>False if the event is about something else.</returns>
        private bool ReadPuzzleEvent(CombatSim sim, in SimEvent simEvent)
        {
            switch (simEvent.Type)
            {
                case SimEventType.PuzzleFound:
                    ShowBanner(_kit.Art.PuzzleMark, PuzzleInfo.Main, PuzzleInfo.Introduce((PuzzleKind)simEvent.Subject));
                    return true;
                case SimEventType.PuzzleHelped:
                    ShowNews(simEvent.Subject, PuzzleInfo.Offer(sim.Puzzle.Kind));
                    return true;
                case SimEventType.FigureDone:
                    Call(simEvent.Subject == 1 ? "One more!" : "Two more!", UiKit.Gold, simEvent);
                    return true;
                case SimEventType.PuzzleFailed:
                    Call(PuzzleInfo.Mistake(sim.Puzzle.Kind, simEvent.Subject), MapInfo.Armed, simEvent);
                    return true;
                case SimEventType.PuzzleSolved:
                    ShowBanner(_kit.Art.GoldenChest, UiKit.Gold, "Solved! A golden chest rises from the floor.");
                    return true;
                case SimEventType.PlatePressed:
                case SimEventType.StoneSang:
                case SimEventType.StoneStruck:
                case SimEventType.MirrorTurned:
                case SimEventType.RiddleAsked:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The tune ends without an event, and then it is the party's turn.</summary>
        private void AskForTune(CombatSim sim)
        {
            if (!(sim.Puzzle is StonePuzzle stones) || !stones.IsListening || stones == _toldOf) return;
            _toldOf = stones;
            _pickupCallout.Label.color = PuzzleInfo.Main;
            Show(_pickupCallout, "Now walk the tune", stones.Position.ToUnity() + UnityEngine.Vector2.up);
        }
    }
}
