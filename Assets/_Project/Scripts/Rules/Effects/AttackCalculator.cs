using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Works out how often an attack card hits and with how much damage.</summary>
    public sealed class AttackCalculator
    {
        public int GetAttackCount(BaseCard attack, SlotArea slots)
        {
            RequireNotNull(attack, nameof(attack));
            RequireNotNull(slots, nameof(slots));

            int attacksPerTurn = attack.Engine != null
                ? attack.Engine.AttacksPerTurn
                : attack.Properties.Get(PropertyKey.AttacksPerTurn);

            // A card with 0 attacks never attacks, so added attacks do not change it.
            if (attacksPerTurn == 0)
            {
                return 0;
            }

            return attacksPerTurn + SumModifiers(EffectKind.AddAttacks, attack, slots);
        }

        public IEffectDefinition GetDamageEffect(IEffectDefinition effect, BaseCard attack, SlotArea slots)
        {
            RequireNotNull(effect, nameof(effect));
            RequireNotNull(attack, nameof(attack));
            RequireNotNull(slots, nameof(slots));

            if (effect.Kind != EffectKind.Damage)
            {
                throw new ArgumentException("Only a damage effect can get added damage.", nameof(effect));
            }

            // The growing number of a Fibonacci card takes the place of the amount of the effect.
            int amount = attack.Fibonacci != null ? attack.Fibonacci.Damage : effect.Amount;

            return new ModifiedEffect(effect, amount + SumModifiers(EffectKind.AddDamage, attack, slots));
        }

        // The functional cards that change this attack card, from left to right.
        public IReadOnlyList<FunctionalCard> GetModifiers(BaseCard attack, SlotArea slots)
        {
            RequireNotNull(attack, nameof(attack));
            RequireNotNull(slots, nameof(slots));

            var modifiers = new List<FunctionalCard>();
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Occupant is FunctionalCard functional
                    && functional.IsActive
                    && ChangesAttack(functional, attack))
                {
                    modifiers.Add(functional);
                }
            }

            return modifiers;
        }

        private static bool ChangesAttack(FunctionalCard functional, BaseCard attack)
        {
            foreach (IEffectDefinition effect in functional.Definition.Effects)
            {
                if (effect.Amount != 0
                    && IsInScope(effect.Scope, functional, attack)
                    && HasSomethingToChange(effect.Kind, attack))
                {
                    return true;
                }
            }

            return false;
        }

        // Added damage needs a damage effect; added attacks repeat every effect that is run.
        private static bool HasSomethingToChange(EffectKind modifierKind, BaseCard attack)
        {
            if (modifierKind != EffectKind.AddDamage && modifierKind != EffectKind.AddAttacks)
            {
                return false;
            }

            foreach (IEffectDefinition effect in attack.Definition.Effects)
            {
                if (effect.Trigger == EffectTrigger.EachTurn
                    && !EffectResolver.IsPassive(effect.Kind)
                    && (modifierKind == EffectKind.AddAttacks || effect.Kind == EffectKind.Damage))
                {
                    return true;
                }
            }

            return false;
        }

        // The sum is worked out again on every call. Nothing is stored on a card,
        // so nothing has to be undone when a functional card ends.
        private static int SumModifiers(EffectKind kind, BaseCard attack, SlotArea slots)
        {
            int sum = 0;

            // SlotArea keeps the slots in order, so functional cards are read from left to right.
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Occupant is FunctionalCard functional && functional.IsActive)
                {
                    sum += SumModifiersOfCard(kind, functional, attack);
                }
            }

            return sum;
        }

        private static int SumModifiersOfCard(EffectKind kind, FunctionalCard functional, BaseCard attack)
        {
            int sum = 0;
            foreach (IEffectDefinition effect in functional.Definition.Effects)
            {
                if (effect.Kind == kind && IsInScope(effect.Scope, functional, attack))
                {
                    sum += effect.Amount;
                }
            }

            return sum;
        }

        private static bool IsInScope(ModifierScope scope, FunctionalCard functional, BaseCard attack)
        {
            return scope == ModifierScope.AllAttackCards
                || (scope == ModifierScope.OwnerAttackCards && functional.Owner == attack.Owner);
        }

        private static void RequireNotNull(object argument, string parameterName)
        {
            if (argument == null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }
    }
}