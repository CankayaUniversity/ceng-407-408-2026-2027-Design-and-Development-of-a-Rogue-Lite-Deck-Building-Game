namespace Corpanimente.Rules.Battle
{
    // do not reorder or renumber these values.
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

    }
}