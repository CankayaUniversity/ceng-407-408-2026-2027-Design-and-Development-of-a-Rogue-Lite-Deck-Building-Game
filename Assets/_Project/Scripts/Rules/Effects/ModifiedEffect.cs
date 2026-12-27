using System;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Effects
{
    /// <summary>An effect with a different amount or damage type. The original effect does not change.</summary>
    public sealed class ModifiedEffect : IEffectDefinition
    {
        private readonly IEffectDefinition original;

        public EffectKind Kind => original.Kind;
        public EffectTrigger Trigger => original.Trigger;
        public int Amount { get; }
        public IDamageType DamageType { get; }
        public bool ActsInEnemyTurn => original.ActsInEnemyTurn;
        public ModifierScope Scope => original.Scope;

        // Keeps the damage type. A null original is reported by the other constructor.
        public ModifiedEffect(IEffectDefinition original, int amount)
            : this(original, amount, original?.DamageType)
        {
        }

        public ModifiedEffect(IEffectDefinition original, int amount, IDamageType damageType)
        {
            if (original == null)
            {
                throw new ArgumentNullException(nameof(original));
            }

            this.original = original;
            Amount = amount;
            DamageType = damageType;
        }
    }
}