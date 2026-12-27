namespace Corpanimente.Rules.Battle
{
    // Do not reorder or renumber these values.
    /// <summary>Why a battle command was rejected; None for an accepted command.</summary>
    public enum RejectReason
    {
        None = 0,
        BattleNotActive = 1,
        CardNotInHand = 2,
        ActorCannotUseCard = 3,
        NotOwner = 4,
        SlotOccupied = 5,
        SlotTypeMismatch = 6,
        NotEnoughEmptySlots = 7,
        PileEmpty = 8,
        SlotEmpty = 9,
        HandFull = 10,
        CardCannotBeDiscarded = 11,
        DrawPileNotEmpty = 12,
        CardNotUsable = 13,
        CardConflict = 14,
        CardLocked = 15
    }
}