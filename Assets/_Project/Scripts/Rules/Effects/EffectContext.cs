using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>The information needed to resolve one effect.</summary>
    public sealed class EffectContext
    {
        public BattleSystem Battle { get; }
        public CardInstance Source { get; }
        public Character Owner { get; }
        public Health Target { get; }
        public int ActivationId { get; }

        public EffectContext(
            BattleSystem battle,
            CardInstance source,
            Character owner,
            Health target,
            int activationId)
        {
            Battle = battle;
            Source = source;
            Owner = owner;
            Target = target;
            ActivationId = activationId;
        }
    }
}
