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

            int damage = context.NazarBonus == null
                ? effect.Amount
                : context.NazarBonus.Apply(context, effect.Amount);

            int healthBefore = context.Target.Current;
            context.Target.TakeDamage(damage);

            return addedNazar || context.Target.Current != healthBefore;
        }
    }
}