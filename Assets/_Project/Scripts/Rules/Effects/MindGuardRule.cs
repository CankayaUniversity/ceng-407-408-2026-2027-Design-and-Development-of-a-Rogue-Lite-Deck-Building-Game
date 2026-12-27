using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Sends enemy damage to Mind while a MindGuard card and a guard card work together.</summary>
    internal static class MindGuardRule
    {
        internal static GuardedHit GetHit(IEffectDefinition damage, CharacterType target, SlotArea slots)
        {
            BaseCard mindGuard = FindMindGuard(slots);
            FunctionalCard soulGuard = FindGuard(EffectKind.GuardSoul, slots);
            FunctionalCard bodyGuard = FindGuard(EffectKind.GuardBody, slots);

            // The MindGuard card and the guard cards do nothing without each other.
            if (mindGuard == null || (soulGuard == null && bodyGuard == null))
            {
                return new GuardedHit(damage, target);
            }

            int amount = TakePercent(damage.Amount, FindEffect(mindGuard, EffectKind.MindGuard).Amount);

            if (target == CharacterType.Mind)
            {
                return amount == damage.Amount
                    ? new GuardedHit(damage, target)
                    : new GuardedHit(new ModifiedEffect(damage, amount), target, mindGuard);
            }

            FunctionalCard guard = target == CharacterType.Soul ? soulGuard : bodyGuard;
            if (guard == null)
            {
                return new GuardedHit(damage, target);
            }

            var mindDamage = new CharacterDamageType(CharacterType.Mind);
            return new GuardedHit(
                new ModifiedEffect(damage, amount, mindDamage), CharacterType.Mind, mindGuard, guard);
        }

        private static BaseCard FindMindGuard(SlotArea slots)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Type == SlotType.Defense
                    && slot.Occupant is BaseCard card
                    && FindEffect(card, EffectKind.MindGuard) != null)
                {
                    return card;
                }
            }

            return null;
        }

        private static FunctionalCard FindGuard(EffectKind kind, SlotArea slots)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Occupant is FunctionalCard card && card.IsActive && FindEffect(card, kind) != null)
                {
                    return card;
                }
            }

            return null;
        }

        private static IEffectDefinition FindEffect(CardInstance card, EffectKind kind)
        {
            foreach (IEffectDefinition effect in card.Definition.Effects)
            {
                if (effect.Kind == kind)
                {
                    return effect;
                }
            }

            return null;
        }

        // Round to the nearest whole number, with halves rounded up.
        private static int TakePercent(int amount, int percent)
        {
            return (int)(((long)amount * percent + 50) / 100);
        }
    }
}