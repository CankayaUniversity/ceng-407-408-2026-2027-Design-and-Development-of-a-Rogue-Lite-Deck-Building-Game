using System.Collections.Generic;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>What the rules need to know about a card; shared and never changed during a run.</summary>
    public interface ICardDefinition
    {
        string Id { get; }
        CardCategory Category { get; }
        CardProperties InitialProperties { get; }
        IReadOnlyList<IEffectDefinition> Effects { get; }

        bool CanBeUsedBy(CharacterType type);
    }
}