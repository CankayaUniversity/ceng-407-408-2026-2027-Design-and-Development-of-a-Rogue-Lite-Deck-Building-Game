using System;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Effects
{
    /// <summary>An effect with a different amount. The original effect does not change.</summary>
    public sealed class ModifiedEffect : IEffectDefinition
    {
        private readonly IEffectDefinition original;

        public EffectKind Kind => original.Kind;
        public EffectTrigger Trigger => original.Trigger;
        public int Amount { get; }
        public IDamageType DamageType => original.DamageType;
        public bool ActsInEnemyTurn => original.ActsInEnemyTurn;
        public ModifierScope Scope => original.Scope;

        public ModifiedEffect(IEffectDefinition original, int amount)
        {
            if (original == null)
            {
                throw new ArgumentNullException(nameof(original));
            }

            this.original = original;
            Amount = amount;
        }
    }
}