using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Core;

namespace Corpanimente.Rules.Decks
{
    /// <summary>Functional cards waiting to be drawn; one pile shared by the three characters.</summary>
    public sealed class DrawPile
    {
        // Index 0 is the top of the pile, so cards are drawn in the order they were received.
        private readonly List<FunctionalCard> pile = new List<FunctionalCard>();

        public int Count => pile.Count;

        internal FunctionalCard TryDraw()
        {
            if (pile.Count == 0)
            {
                return null;
            }

            FunctionalCard top = pile[0];
            pile.RemoveAt(0);
            return top;
        }

        internal void Receive(IReadOnlyList<FunctionalCard> cards)
        {
            if (cards == null)
            {
                throw new ArgumentNullException(nameof(cards));
            }

            // Every card is checked before any is added, so a rejected call changes nothing.
            var seen = new HashSet<FunctionalCard>();
            foreach (FunctionalCard card in cards)
            {
                if (card == null)
                {
                    throw new ArgumentException("The list contains a null card.", nameof(cards));
                }

                if (!seen.Add(card) || pile.Contains(card))
                {
                    throw new InvalidOperationException("A card would be in the draw pile twice.");
                }
            }

            pile.AddRange(cards);
        }

        internal void Shuffle(IRandom random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            random.Shuffle(pile);
        }
    }
}