namespace Corpanimente.Rules.Cards
{
    /// <summary>A kind of damage; two damage types are the same when their Id is the same.</summary>
    public interface IDamageType
    {
        string Id { get; }
    }
}