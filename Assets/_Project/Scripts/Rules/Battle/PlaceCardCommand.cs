using System;
using System.Linq;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Move a card from the shared hand into a compatible empty slot.</summary>
    public sealed class PlaceCardCommand : IBattleCommand
    {
        private readonly CardInstance card;
        private readonly Character actor;
        private readonly CardSlot slot;

        public PlaceCardCommand(CardInstance card, Character actor, CardSlot slot)
        {
            this.card = card ?? throw new ArgumentNullException(nameof(card));
            this.actor = actor ?? throw new ArgumentNullException(nameof(actor));
            this.slot = slot ?? throw new ArgumentNullException(nameof(slot));
        }

        public CommandResult Validate(BattleSystem battle)
        {
            if (!battle.Hand.Contains(card))
            {
                return CommandResult.Reject(RejectReason.CardNotInHand);
            }

            if (card.Owner != actor)
            {
                return CommandResult.Reject(RejectReason.NotOwner);
            }

            if (!card.CanBeUsedBy(actor.Type))
            {
                return CommandResult.Reject(RejectReason.ActorCannotUseCard);
            }

            if (!battle.Slots.Slots.Contains(slot) || !MatchesType())
            {
                return CommandResult.Reject(RejectReason.SlotTypeMismatch);
            }

            if (!slot.IsEmpty)
            {
                return CommandResult.Reject(RejectReason.SlotOccupied);
            }

            RejectReason gearReason = GearPlacementRule.Check(card, battle.Slots);
            if (gearReason != RejectReason.None)
            {
                return CommandResult.Reject(gearReason);
            }

            if (AimRule.IsAimCard(card) && AimRule.FindAimCard(battle.Slots) != null)
            {
                return CommandResult.Reject(RejectReason.CardConflict);
            }

            return CommandResult.Accept();
        }

        public void Apply(BattleSystem battle)
        {
            // Check the duration before moving the card so invalid data cannot lose it.
            var functional = card as FunctionalCard;
            functional?.BeginActivation();

            if (!battle.Slots.TryPlace(card, slot))
            {
                functional?.EndActivation();
                throw new InvalidOperationException("The validated placement failed.");
            }

            battle.Hand.Remove(card);
            battle.Events.RaiseCardPlaced(card, slot);
        }

        private bool MatchesType()
        {
            return (slot.Type == SlotType.Attack && card.Category == CardCategory.Attack)
                || (slot.Type == SlotType.Defense && card.Category == CardCategory.Defense)
                || (slot.Type == SlotType.Functional && card.Category == CardCategory.Functional);
        }
    }
}
