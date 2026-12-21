using System;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>A card that works for a number of turns after it is placed.</summary>
    public sealed class FunctionalCard : CardInstance
    {
        public int RemainingTurns { get; private set; }
        public bool IsActive { get; private set; }
        public int ActivationId { get; private set; }
        public bool IsExpired => IsActive && RemainingTurns == 0;

        internal FunctionalCard(string instanceId, ICardDefinition definition, Character owner)
            : base(instanceId, definition, owner)
        {
        }

        internal void BeginActivation()
        {
            if (IsActive)
            {
                throw new InvalidOperationException("The card is already active.");
            }

            int duration = Definition.InitialProperties.Get(PropertyKey.DurationTurns);

            if (duration < 1)
            {
                throw new InvalidOperationException("The card duration must be at least one turn.");
            }

            RemainingTurns = duration;
            ActivationId++;
            IsActive = true;
        }

        internal void AdvanceDuration()
        {
            if (!IsActive)
            {
                throw new InvalidOperationException("The card is not active.");
            }

            if (IsExpired)
            {
                throw new InvalidOperationException("The card duration has already expired.");
            }

            RemainingTurns--;
        }

        internal void EndActivation()
        {
            if (!IsActive)
            {
                throw new InvalidOperationException("The card is not active.");
            }

            RemainingTurns = 0;
            IsActive = false;
        }
    }
}