using System;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Everything that happened in one battle, as C# events. Views only subscribe.</summary>
    public sealed class BattleEvents
    {
        public event Action<CardInstance, CardSlot> CardPlaced;
        public event Action<CardInstance> CardRemoved;
        public event Action<CardInstance> CardDrawn;

        // Only for a card discarded from the hand. A card that leaves a slot raises CardRemoved.
        public event Action<CardInstance> CardDiscarded;

        // All cards of the discard pile went back to the draw pile.
        public event Action DiscardRecycled;

        // The number is the place in the turn: 0 for the first card, then 1, 2, ...
        // A turn is resolved at once, so a view needs it to show the cards one after another.
        public event Action<CardInstance, int> CardTriggered;

        // The card tried to act but changed nothing, for example it healed a character with
        // full health. It shares the numbers of CardTriggered, so the two never overlap.
        public event Action<CardInstance, int> CardTriggerFailed;
        public event Action<CommandResult> CommandRejected;
        public event Action<TurnState> TurnStateChanged;

        // The value is the number of completed turns, so the first turn raises 1.
        public event Action<int> TurnResolved;
        public event Action<BattleResult> BattleEnded;

        // Only the rules layer creates the events object of a battle (BattleSystem does).
        internal BattleEvents()
        {
        }

        // A C# event can only be raised inside its own class. These methods let BattleSystem raise
        // the events; they are internal, so views can subscribe but cannot raise.
        internal void RaiseCardPlaced(CardInstance card, CardSlot slot)
        {
            CardPlaced?.Invoke(card, slot);
        }

        internal void RaiseCardRemoved(CardInstance card)
        {
            CardRemoved?.Invoke(card);
        }

        internal void RaiseCardDrawn(CardInstance card)
        {
            CardDrawn?.Invoke(card);
        }

        internal void RaiseCardDiscarded(CardInstance card)
        {
            CardDiscarded?.Invoke(card);
        }

        internal void RaiseDiscardRecycled()
        {
            DiscardRecycled?.Invoke();
        }

        internal void RaiseCardTriggered(CardInstance card, int order)
        {
            CardTriggered?.Invoke(card, order);
        }

        internal void RaiseCardTriggerFailed(CardInstance card, int order)
        {
            CardTriggerFailed?.Invoke(card, order);
        }

        internal void RaiseCommandRejected(CommandResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (result.Accepted)
            {
                throw new ArgumentException("Only a rejected result can be reported as rejected.", nameof(result));
            }

            CommandRejected?.Invoke(result);
        }

        internal void RaiseTurnStateChanged(TurnState state)
        {
            TurnStateChanged?.Invoke(state);
        }

        internal void RaiseTurnResolved(int turnIndex)
        {
            TurnResolved?.Invoke(turnIndex);
        }

        internal void RaiseBattleEnded(BattleResult result)
        {
            BattleEnded?.Invoke(result);
        }
    }
}