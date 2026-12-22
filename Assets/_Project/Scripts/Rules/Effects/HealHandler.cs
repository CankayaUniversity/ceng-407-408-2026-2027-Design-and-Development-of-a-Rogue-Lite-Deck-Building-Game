using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Restores health without reviving a dead target.</summary>
    public sealed class HealHandler : IEffectHandler
    {
        public EffectKind Kind => EffectKind.Heal;

        public void Apply(IEffectDefinition effect, EffectContext context)
        {
            context.Target.Heal(effect.Amount);
        }
    }
}
