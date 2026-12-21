using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Applies damage to the selected health.</summary>
    public sealed class DamageHandler : IEffectHandler
    {
        public EffectKind Kind => EffectKind.Damage;

        public void Apply(IEffectDefinition effect, EffectContext context)
        {
            context.Target.TakeDamage(effect.Amount);
        }
    }
}
