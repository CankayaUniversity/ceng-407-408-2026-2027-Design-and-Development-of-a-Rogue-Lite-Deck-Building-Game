using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Decks;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Moves the attack cards that change from turn to turn forward.</summary>
    internal static class AttackCardProgress
    {
        // After the functional cards, so a shifted gear already counts in this turn.
        internal static void BeginAttacks(SlotArea slots)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                (slot.Occupant as BaseCard)?.Engine?.BeginAttacks();
            }
        }

        internal static void EndTurn(SlotArea slots, PlayerHand hand)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                var card = slot.Occupant as BaseCard;
                card?.Engine?.EndTurn();
                card?.Fibonacci?.EndTurn();
            }

            // A stall also goes on while the card is in the hand.
            foreach (CardInstance card in hand.Cards)
            {
                (card as BaseCard)?.Engine?.EndTurn();
            }
        }
    }
}