using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>An attack or defense card. It stays in its slot and works every turn.</summary>
    public sealed class BaseCard : CardInstance
    {
        // Starts as the definition's values. CardProperties never changes, so sharing it is safe.
        public CardProperties Properties { get; }

        internal BaseCard(string instanceId, ICardDefinition definition, Character owner)
            : base(instanceId, definition, owner)
        {
            Properties = definition.InitialProperties;
        }
    }
}