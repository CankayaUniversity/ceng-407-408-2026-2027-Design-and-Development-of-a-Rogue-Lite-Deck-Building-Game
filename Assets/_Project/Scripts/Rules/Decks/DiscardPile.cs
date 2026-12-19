using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Decks
{
    /// <summary>Functional cards that were used; one pile shared by the three characters.</summary>
    public sealed class DiscardPile
    {
        private readonly List<FunctionalCard> pile = new List<FunctionalCard>();

        public int Count => pile.Count;

        internal void Add(FunctionalCard card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            if (pile.Contains(card))
            {
                throw new InvalidOperationException("The card is already in the discard pile.");
            }

            pile.Add(card);
        }

        internal void TransferAllTo(DrawPile drawPile)
        {
            if (drawPile == null)
            {
                throw new ArgumentNullException(nameof(drawPile));
            }

            // The discard pile returns only when the draw pile is empty; the caller shuffles afterwards.
            if (drawPile.Count > 0)
            {
                throw new InvalidOperationException("The discard pile returns only when the draw pile is empty.");
            }

            if (pile.Count == 0)
            {
                return;
            }

            // Receive checks every card before it adds any; if it throws, this pile is not cleared.
            drawPile.Receive(pile);
            pile.Clear();
        }
    }
}