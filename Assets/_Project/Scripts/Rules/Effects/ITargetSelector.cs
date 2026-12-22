using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Selects the health that receives an effect.</summary>
    public interface ITargetSelector
    {
        Health SelectTarget(
            IEffectDefinition effect, EffectContext context);
    }
}
