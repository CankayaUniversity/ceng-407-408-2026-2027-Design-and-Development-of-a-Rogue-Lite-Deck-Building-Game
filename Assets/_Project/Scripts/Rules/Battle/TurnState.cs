namespace Corpanimente.Rules.Battle
{
    /// <summary>The state of the turn cycle in a battle.</summary>
    public enum TurnState
    {
        // Explicit numbers: do not reorder or renumber. A new member gets a new number.
        Running = 0,
        PauseRequested = 1,
        WaitingBetweenTurns = 2,
        Stopped = 3
    }
}
