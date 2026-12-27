using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>An attack or defense card. It stays in its slot and works every turn.</summary>
    public sealed class BaseCard : CardInstance
    {
        // Starts as the definition's values. CardProperties never changes, so sharing it is safe.
        public CardProperties Properties { get; }

        // Null when the card is not an attack card with a MaxGear property.
        public EngineState Engine { get; }

        // Null when the card is not an attack card with a FibonacciLimit property.
        public FibonacciState Fibonacci { get; }

        internal BaseCard(string instanceId, ICardDefinition definition, Character owner)
            : base(instanceId, definition, owner)
        {
            Properties = definition.InitialProperties;

            if (Category != CardCategory.Attack)
            {
                return;
            }

            if (Properties.Contains(PropertyKey.MaxGear))
            {
                Engine = new EngineState(Properties.Get(PropertyKey.MaxGear));
            }

            if (Properties.Contains(PropertyKey.FibonacciLimit))
            {
                Fibonacci = new FibonacciState(Properties.Get(PropertyKey.FibonacciLimit));
            }
        }

        // Called when the card goes back to the hand.
        internal void ResetProgress()
        {
            Engine?.Reset();
            Fibonacci?.Reset();
        }
    }
}