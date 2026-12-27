using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Applies damage to the selected health.</summary>
    public sealed class DamageHandler : IEffectHandler
    {
        public EffectKind Kind => EffectKind.Damage;
        public bool NeedsTarget => true;

        public bool Apply(IEffectDefinition effect, EffectContext context)
        {
            bool addedNazar = NazarHit.Apply(context);

            int healthBefore = context.Target.Current;
            context.Target.TakeDamage(effect.Amount);

            return addedNazar || context.Target.Current != healthBefore;
        }
    }
}