using System;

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
            // BattleSystem calls this, not the player. A call while waiting or stopped
            // is a bug in our code (for example TurnClock ignored the pause), so it must not pass silently.
            if (State == TurnState.WaitingBetweenTurns || State == TurnState.Stopped)
            {
                throw new InvalidOperationException($"CompleteTurn cannot be called while the turn state is {State}.");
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