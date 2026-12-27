namespace Corpanimente.Rules.Battle
{
    /// <summary>Move every card of the discard pile to the empty draw pile and shuffle them.</summary>
    public sealed class RecycleDiscardCommand : IBattleCommand
    {
        public CommandResult Validate(BattleSystem battle)
        {
            if (battle.DrawPile.Count > 0)
            {
                return CommandResult.Reject(RejectReason.DrawPileNotEmpty);
            }

            if (battle.DiscardPile.Count == 0)
            {
                return CommandResult.Reject(RejectReason.PileEmpty);
            }

            return CommandResult.Accept();
        }

        public void Apply(BattleSystem battle)
        {
            // TransferAllTo keeps the order of the cards, so the shuffle is a separate step.
            battle.DiscardPile.TransferAllTo(battle.DrawPile);
            battle.DrawPile.Shuffle(battle.Random);

            battle.Events.RaiseDiscardRecycled();
        }
    }
}