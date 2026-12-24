using Corpanimente.Rules.Cards;

namespace Corpanimente.Tests.Fakes
{
    /// <summary>An effect definition built in code for rule tests.</summary>
    public sealed class FakeEffectDefinition : IEffectDefinition
    {
        public EffectKind Kind { get; }
        public EffectTrigger Trigger { get; }
        public int Amount { get; }
        public IDamageType DamageType { get; }
        public bool ActsInEnemyTurn { get; }
        public ModifierScope Scope { get; }

        public FakeEffectDefinition(
            EffectKind kind,
            int amount,
            IDamageType damageType = null,
            EffectTrigger trigger = EffectTrigger.OnPlaced,
            bool actsInEnemyTurn = false,
            ModifierScope scope = ModifierScope.AllAttackCards)
        {
            Kind = kind;
            Amount = amount;
            DamageType = damageType;
            Trigger = trigger;
            ActsInEnemyTurn = actsInEnemyTurn;
            Scope = scope;
        }
    }
}