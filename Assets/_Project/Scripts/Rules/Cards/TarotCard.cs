using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>A tarot card. It is worn by at most one character and never occupies a combat slot.</summary>
    public sealed class TarotCard : CardInstance
    {
        internal TarotCard(string instanceId, ICardDefinition definition, Character owner)
            : base(instanceId, definition, owner)
        {
        }
    }
}