using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Applies one kind of effect.</summary>
    public interface IEffectHandler
    {
        EffectKind Kind { get; }

        // When false, no target is selected and the target of the context is empty.
        bool NeedsTarget { get; }

        // Returns true when it changed something.
        bool Apply(IEffectDefinition effect, EffectContext context);
    }
}