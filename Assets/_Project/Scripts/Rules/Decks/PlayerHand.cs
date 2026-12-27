using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Decks
{
    /// <summary>The cards the player can place now; one hand shared by the three characters.</summary>
    public sealed class PlayerHand
    {
        private readonly List<CardInstance> cards = new List<CardInstance>();
        private readonly int attackLimit;
        private readonly int defenseLimit;
        private readonly int functionalLimit;

        public IReadOnlyList<CardInstance> Cards { get; }

        public PlayerHand(int attackLimit, int defenseLimit, int functionalLimit)
        {
            if (attackLimit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(attackLimit), "A hand limit cannot be negative.");
            }

            if (defenseLimit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(defenseLimit), "A hand limit cannot be negative.");
            }

            if (functionalLimit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(functionalLimit), "A hand limit cannot be negative.");
            }

            this.attackLimit = attackLimit;
            this.defenseLimit = defenseLimit;
            this.functionalLimit = functionalLimit;
            Cards = cards.AsReadOnly();
        }

        public bool Contains(CardInstance card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            return cards.Contains(card);
        }

        internal bool CanAdd(CardInstance card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            return CountOf(card.Category) < LimitOf(card);
        }

        internal void Add(CardInstance card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            int limit = LimitOf(card);

            if (cards.Contains(card))
            {
                throw new InvalidOperationException("The card is already in the hand.");
            }

            if (CountOf(card.Category) >= limit)
            {
                throw new InvalidOperationException("The hand has no room for this card category.");
            }

            cards.Add(card);
        }

        internal void Remove(CardInstance card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            if (!cards.Remove(card))
            {
                throw new InvalidOperationException("The card is not in the hand.");
            }
        }

        public int CountFree(CardCategory category)
        {
            return LimitOf(category) - CountOf(category);
        }

        private int CountOf(CardCategory category)
        {
            int count = 0;
            foreach (CardInstance card in cards)
            {
                if (card.Category == category)
                {
                    count++;
                }
            }

            return count;
        }

        private int LimitOf(CardInstance card)
        {
            return LimitOf(card.Category, nameof(card));
        }

        private int LimitOf(CardCategory category, string parameterName = "category")
        {
            switch (category)
            {
                case CardCategory.Attack:
                    return attackLimit;
                case CardCategory.Defense:
                    return defenseLimit;
                case CardCategory.Functional:
                    return functionalLimit;
                case CardCategory.Tarot:
                    throw new ArgumentException("The hand never holds tarots.", parameterName);
                default:
                    throw new ArgumentOutOfRangeException(parameterName, category, "Unknown card category.");
            }
        }
    }
}