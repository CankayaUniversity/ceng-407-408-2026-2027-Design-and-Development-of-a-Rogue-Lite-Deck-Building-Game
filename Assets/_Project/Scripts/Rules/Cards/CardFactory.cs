using System;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>Creates the right instance class for a card definition and gives it a unique id.</summary>
    public sealed class CardFactory
    {
        // One counter for every card this factory creates, so ids never repeat
        // even if two definitions share an id. It belongs to this object, never static.
        private int createdCount;

        public CardInstance Create(ICardDefinition definition, Character owner)
        {
            // Checked here because the id and the category are read before CardInstance can check it.
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            string instanceId = definition.Id + "#" + (createdCount + 1);
            CardInstance card = CreateForCategory(instanceId, definition, owner);

            // Counted only after the card was created, so a rejected call uses no number.
            createdCount++;
            return card;
        }

        private static CardInstance CreateForCategory(string instanceId, ICardDefinition definition, Character owner)
        {
            switch (definition.Category)
            {
                case CardCategory.Attack:
                case CardCategory.Defense:
                    return new BaseCard(instanceId, definition, owner);
                case CardCategory.Functional:
                    return new FunctionalCard(instanceId, definition, owner);
                case CardCategory.Tarot:
                    return new TarotCard(instanceId, definition, owner);
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(definition), definition.Category, "Unknown card category.");
            }
        }
    }
}