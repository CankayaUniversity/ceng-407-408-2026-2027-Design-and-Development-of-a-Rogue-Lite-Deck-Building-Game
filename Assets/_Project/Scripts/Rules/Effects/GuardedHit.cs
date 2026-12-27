using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>An enemy hit after the guard cards: its damage, who takes it and which cards changed it.</summary>
    internal sealed class GuardedHit
    {
        internal IEffectDefinition Damage { get; }
        internal CharacterType Target { get; }

        // Empty when no card changed the hit.
        internal IReadOnlyList<CardInstance> ChangedBy { get; }

        internal GuardedHit(IEffectDefinition damage, CharacterType target, params CardInstance[] changedBy)
        {
            Damage = damage;
            Target = target;
            ChangedBy = changedBy;
        }
    }
}