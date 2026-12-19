using System;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Slots
{
    /// <summary>One combat slot. Holds at most one card.</summary>
    public sealed class CardSlot
    {
        public SlotType Type { get; }
        public CardInstance Occupant { get; private set; }
        public bool IsEmpty => Occupant == null;

        // Only SlotArea creates slots, so a slot always belongs to exactly one area.
        internal CardSlot(SlotType type)
        {
            if (!Enum.IsDefined(typeof(SlotType), type))
            {
                throw new ArgumentOutOfRangeException(nameof(type), "Unknown slot type.");
            }

            Type = type;
        }

        // SlotArea checks the slot type and the game rules before calling this.
        // Reaching an occupied slot here is a bug in the rules layer, not a player move.
        internal void Assign(CardInstance card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            if (!IsEmpty)
            {
                throw new InvalidOperationException("The slot is already occupied.");
            }

            Occupant = card;
        }

        internal void Clear()
        {
            if (IsEmpty)
            {
                throw new InvalidOperationException("The slot is already empty.");
            }

            Occupant = null;
        }
    }
}