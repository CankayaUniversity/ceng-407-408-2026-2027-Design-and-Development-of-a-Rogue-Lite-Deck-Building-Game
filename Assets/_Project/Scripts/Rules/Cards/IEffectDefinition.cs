namespace Corpanimente.Rules.Cards
{
    /// <summary>One thing a card or an enemy does.</summary>
    public interface IEffectDefinition
    {
        EffectKind Kind { get; }
        EffectTrigger Trigger { get; }
        int Amount { get; }

        // Only damage effects name a damage type; other kinds leave it null.
        IDamageType DamageType { get; }

        // True when the effect also works in the turn in which an enemy acts.
        // This is how a functional card is marked as defensive.
        bool ActsInEnemyTurn { get; }

        // Only AddDamage and AddAttacks use this; other kinds ignore it.
        ModifierScope Scope { get; }
    }
}