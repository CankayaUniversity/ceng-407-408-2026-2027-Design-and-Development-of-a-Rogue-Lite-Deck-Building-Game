namespace Corpanimente.Rules.Cards
{
    // Assets store this value as a number. Never reorder, renumber or remove members.
    // Add new members at the end with the next number.

    /// <summary>Which attack cards an AddDamage or AddAttacks effect changes.</summary>
    public enum ModifierScope
    {
        AllAttackCards = 0,
        OwnerAttackCards = 1
    }
}