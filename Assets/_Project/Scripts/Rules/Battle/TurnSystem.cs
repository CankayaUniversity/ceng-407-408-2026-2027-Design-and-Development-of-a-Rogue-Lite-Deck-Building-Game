namespace Corpanimente.Rules.Battle
{
    /// <summary>Counts turns and holds the turn state of one battle.</summary>
    public sealed class TurnSystem
    {
        // Number of completed turns.
        public int TurnIndex { get; private set; }
        public TurnState State { get; private set; }

        public TurnSystem()
        {
            TurnIndex = 0;
            State = TurnState.Running;
        }

        internal void RequestPause()
        {
            // A pause is not instant: the current turn finishes first (see CompleteTurn).
            if (State != TurnState.Running)
            {
                return;
            }

            State = TurnState.PauseRequested;
        }

        internal void Resume()
        {
            // From WaitingBetweenTurns the next turn starts.
            // From PauseRequested the request is withdrawn before the turn ends.
            if (State != TurnState.WaitingBetweenTurns && State != TurnState.PauseRequested)
            {
                return;
            }

            State = TurnState.Running;
        }

        internal void CompleteTurn()
        {
            // Only a turn in progress can finish; while waiting or stopped there is none.
            if (State != TurnState.Running && State != TurnState.PauseRequested)
            {
                return;
            }

            TurnIndex++;

            if (State == TurnState.PauseRequested)
            {
                State = TurnState.WaitingBetweenTurns;
            }
        }

        internal void Stop()
        {
            // Defeat or victory ends the battle from any state; Stopped is final.
            State = TurnState.Stopped;
        }
    }
}