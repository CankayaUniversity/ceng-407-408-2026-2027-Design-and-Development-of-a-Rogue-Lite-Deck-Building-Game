using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>A card that works for a number of turns after it is placed.</summary>
    public sealed class FunctionalCard : CardInstance
    {
        internal FunctionalCard(string instanceId, ICardDefinition definition, Character owner)
            : base(instanceId, definition, owner)
        {
        }
    }
}