using System;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Move a functional card from the shared hand to the discard pile.</summary>
    public sealed class DiscardCardCommand : IBattleCommand
    {
        private readonly CardInstance card;

        public DiscardCardCommand(CardInstance card)
        {
            this.card = card ?? throw new ArgumentNullException(nameof(card));
        }

        public CommandResult Validate(BattleSystem battle)
        {
            // Checked first: an attack or defense card gets this answer wherever it is.
            if (!(card is FunctionalCard))
            {
                return CommandResult.Reject(RejectReason.CardCannotBeDiscarded);
            }

            if (!battle.Hand.Contains(card))
            {
                return CommandResult.Reject(RejectReason.CardNotInHand);
            }

            return CommandResult.Accept();
        }

        public void Apply(BattleSystem battle)
        {
            // Add checks the pile first. If it throws, the card is still in the hand.
            battle.DiscardPile.Add((FunctionalCard)card);
            battle.Hand.Remove(card);

            battle.Events.RaiseCardDiscarded(card);
        }
    }
}