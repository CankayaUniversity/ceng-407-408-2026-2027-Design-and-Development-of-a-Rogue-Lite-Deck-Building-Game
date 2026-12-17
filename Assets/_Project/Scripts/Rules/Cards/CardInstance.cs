using System;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>One concrete card in a run, made from a shared card definition.</summary>
    public abstract class CardInstance
    {
        public string InstanceId { get; }
        public ICardDefinition Definition { get; }
        public Character Owner { get; }

        // The category belongs to the shared definition, so the instance never stores its own copy.
        public CardCategory Category => Definition.Category;

        // Internal: only the Rules layer (CardFactory) and the tests can create cards,
        // and no other assembly can add a new kind of card instance.
        internal CardInstance(string instanceId, ICardDefinition definition, Character owner)
        {
            if (string.IsNullOrEmpty(instanceId))
            {
                throw new ArgumentException("Instance id must not be empty.", nameof(instanceId));
            }

            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (owner == null)
            {
                if (definition.Category != CardCategory.Tarot)
                {
                    throw new ArgumentNullException(nameof(owner), "Only a tarot can be created without an owner.");
                }
            }
            else if (!definition.CanBeUsedBy(owner.Type))
            {
                throw new ArgumentException(
                    "Card " + definition.Id + " cannot be used by " + owner.Type + ".", nameof(owner));
            }

            InstanceId = instanceId;
            Definition = definition;
            Owner = owner;
        }

        public bool CanBeUsedBy(CharacterType type)
        {
            return Definition.CanBeUsedBy(type);
        }
    }
}