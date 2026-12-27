using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Changes the gear of the Engine in an attack slot.</summary>
    public sealed class ShiftGearHandler : IEffectHandler
    {
        public EffectKind Kind => EffectKind.ShiftGear;
        public bool NeedsTarget => false;

        public bool Apply(IEffectDefinition effect, EffectContext context)
        {
            EngineState engine = AttackSlotSearch.FindEngine(context.Battle.Slots);
            return engine != null && engine.Shift(effect.Amount);
        }
    }
}