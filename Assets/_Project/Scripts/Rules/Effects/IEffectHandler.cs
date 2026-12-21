using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Applies one kind of effect.</summary>
    public interface IEffectHandler
    {
        EffectKind Kind { get; }

        void Apply(IEffectDefinition effect, EffectContext context);
    }
}
