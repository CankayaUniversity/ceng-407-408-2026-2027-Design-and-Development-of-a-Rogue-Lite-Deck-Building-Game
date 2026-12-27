using System;
using System.Linq;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Return an ordinary card to the hand or discard an active functional card.</summary>
    public sealed class RemoveCardCommand : IBattleCommand
    {
        private readonly CardSlot slot;

        public RemoveCardCommand(CardSlot slot)
        {
            this.slot = slot ?? throw new ArgumentNullException(nameof(slot));
        }

        public CommandResult Validate(BattleSystem battle)
        {
            if (slot.IsEmpty || !battle.Slots.Slots.Contains(slot))
            {
                return CommandResult.Reject(RejectReason.SlotEmpty);
            }

            // Only the player is stopped here. A card whose turns are over leaves without this check.
            if (AimRule.IsAimCard(slot.Occupant))
            {
                return CommandResult.Reject(RejectReason.CardLocked);
            }

            if (!(slot.Occupant is FunctionalCard) && !battle.Hand.CanAdd(slot.Occupant))
            {
                return CommandResult.Reject(RejectReason.HandFull);
            }

            return CommandResult.Accept();
        }

        public void Apply(BattleSystem battle)
        {
            CardInstance card = slot.Occupant;
            if (card is FunctionalCard functional)
            {
                functional.EndActivation();
                battle.DiscardPile.Add(functional);
            }
            else
            {
                battle.Hand.Add(card);

                // In the hand the card starts from the beginning again.
                (card as BaseCard)?.ResetProgress();
            }

            battle.Slots.TryRemove(slot);
            battle.Events.RaiseCardRemoved(card);
        }
    }
}
