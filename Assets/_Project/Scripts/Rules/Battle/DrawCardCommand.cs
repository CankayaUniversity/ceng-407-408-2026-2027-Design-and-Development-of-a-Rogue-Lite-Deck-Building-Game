using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Move the top card of the draw pile into the shared hand.</summary>
    public sealed class DrawCardCommand : IBattleCommand
    {
        public CommandResult Validate(BattleSystem battle)
        {
            FunctionalCard card = battle.DrawPile.Peek();
            if (card == null)
            {
                return CommandResult.Reject(RejectReason.PileEmpty);
            }

            if (!battle.Hand.CanAdd(card))
            {
                return CommandResult.Reject(RejectReason.HandFull);
            }

            return CommandResult.Accept();
        }

        public void Apply(BattleSystem battle)
        {
            // Add checks the hand first. If it throws, the card is still in the draw pile.
            FunctionalCard card = battle.DrawPile.Peek();
            battle.Hand.Add(card);
            battle.DrawPile.TryDraw();

            battle.Events.RaiseCardDrawn(card);
        }
    }
}