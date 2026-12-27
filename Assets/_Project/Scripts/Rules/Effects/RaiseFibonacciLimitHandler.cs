using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Raises the limit of the Fibonacci card in an attack slot to the next Fibonacci number.</summary>
    public sealed class RaiseFibonacciLimitHandler : IEffectHandler
    {
        public EffectKind Kind => EffectKind.RaiseFibonacciLimit;
        public bool NeedsTarget => false;

        // The amount of the effect is not used: the limit always moves by one number.
        public bool Apply(IEffectDefinition effect, EffectContext context)
        {
            FibonacciState fibonacci = AttackSlotSearch.FindFibonacci(context.Battle.Slots);
            return fibonacci != null && fibonacci.RaiseLimit();
        }
    }
}