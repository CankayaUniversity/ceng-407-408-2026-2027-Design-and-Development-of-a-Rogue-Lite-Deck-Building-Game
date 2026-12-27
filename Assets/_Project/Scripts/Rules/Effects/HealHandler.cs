using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Restores health without reviving a dead target.</summary>
    public sealed class HealHandler : IEffectHandler
    {
        public EffectKind Kind => EffectKind.Heal;
        public bool NeedsTarget => true;

        public bool Apply(IEffectDefinition effect, EffectContext context)
        {
            int healthBefore = context.Target.Current;
            context.Target.Heal(effect.Amount);
            return context.Target.Current != healthBefore;
        }
    }
}