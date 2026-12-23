using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Characters
{
    /// <summary>The effects an enemy performs when its countdown ends.</summary>
    public sealed class EnemyAction
    {
        public IReadOnlyList<IEffectDefinition> Effects { get; }
        public int CountdownTurns { get; }
        public CharacterType TargetCharacter { get; }

        public EnemyAction(
            IReadOnlyList<IEffectDefinition> effects,
            int countdownTurns,
            CharacterType targetCharacter)
        {
            if (effects == null)
            {
                throw new ArgumentNullException(nameof(effects));
            }

            if (countdownTurns < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(countdownTurns));
            }

            if (!Enum.IsDefined(typeof(CharacterType), targetCharacter))
            {
                throw new ArgumentOutOfRangeException(nameof(targetCharacter), "Unknown character type.");
            }

            // Copy the list so later changes to the caller's list cannot affect this action.
            Effects = new List<IEffectDefinition>(effects).AsReadOnly();
            CountdownTurns = countdownTurns;
            TargetCharacter = targetCharacter;
        }
    }
}