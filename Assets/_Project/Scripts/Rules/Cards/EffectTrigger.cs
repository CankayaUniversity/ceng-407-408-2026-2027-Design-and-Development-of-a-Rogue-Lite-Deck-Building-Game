namespace Corpanimente.Rules.Cards
{
    // Assets store this value as a number. Never reorder, renumber or remove members.
    // Add new members at the end with the next number.

    /// <summary>When an effect works: once when the card is placed, or on every turn.</summary>
    public enum EffectTrigger
    {
        OnPlaced = 0,
        EachTurn = 1
    }
}