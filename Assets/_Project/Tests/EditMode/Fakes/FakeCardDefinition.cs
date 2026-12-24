using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Tests.Fakes
{
    /// <summary>A card definition built in code, so rule tests do not depend on card assets.</summary>
    public sealed class FakeCardDefinition : ICardDefinition
    {
        private readonly CharacterType[] eligibleTypes;

        public string Id { get; }
        public CardCategory Category { get; }
        public CardProperties InitialProperties { get; }
        public IReadOnlyList<IEffectDefinition> Effects { get; }

        // For tests that do not care about the card's numbers.
        public FakeCardDefinition(string id, CardCategory category, params CharacterType[] eligibleTypes)
            : this(id, category, new CardProperties(Array.Empty<(PropertyKey, int)>()), eligibleTypes)
        {
        }

        // For tests that do not care about the card's effects.
        public FakeCardDefinition(
            string id, CardCategory category, CardProperties initialProperties, params CharacterType[] eligibleTypes)
            : this(id, category, initialProperties, Array.Empty<IEffectDefinition>(), eligibleTypes)
        {
        }

        public FakeCardDefinition(
            string id,
            CardCategory category,
            CardProperties initialProperties,
            IReadOnlyList<IEffectDefinition> effects,
            params CharacterType[] eligibleTypes)
        {
            Id = id;
            Category = category;
            InitialProperties = initialProperties;
            Effects = effects;
            this.eligibleTypes = eligibleTypes;
        }

        public bool CanBeUsedBy(CharacterType type)
        {
            return Array.IndexOf(eligibleTypes, type) >= 0;
        }
    }
}