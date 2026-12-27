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

        /// <summary>The enemy that is acting; null for the effect of a card.</summary>
        public Enemy Enemy { get; }

        public Health Target { get; }
        public int ActivationId { get; }

        internal NazarDamageBonus NazarBonus { get; set; }

        public EffectContext(
            BattleSystem battle,
            CardInstance source,
            Character owner,
            Enemy enemy,
            Health target,
            int activationId)
        {
            Battle = battle;
            Source = source;
            Owner = owner;
            Enemy = enemy;
            Target = target;
            ActivationId = activationId;
        }
    }
}