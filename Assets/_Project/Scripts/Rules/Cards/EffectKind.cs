namespace Corpanimente.Rules.Cards
{
    // Assets store this value as a number. Never reorder, renumber or remove members.
    // Add new members at the end with the next number.

    /// <summary>What an effect does.</summary>
    public enum EffectKind
    {
        Damage = 0,
        Heal = 1,
        Upgrade = 2,
        ChangeCapacity = 3,
        CreateCopy = 4,

        // These two have no effect handler. They only change what attack cards do.
        AddDamage = 5,
        AddAttacks = 6,

        // Armor reduces incoming damage of the matching type.
        // It has no effect handler.
        Armor = 7
    }
}