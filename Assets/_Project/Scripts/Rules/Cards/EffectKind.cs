namespace Corpanimente.Rules.Cards
{
    // Assets store this value as a number. Never reorder, renumber or remove members.
    // Add new members at the end with the next number.

    /// <summary>What an effect does; each kind is resolved by its own handler.</summary>
    public enum EffectKind
    {
        Damage = 0,
        Heal = 1,
        Upgrade = 2,
        ChangeCapacity = 3,
        CreateCopy = 4
    }
}