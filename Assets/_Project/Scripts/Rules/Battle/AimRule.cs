using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Gives the damage of all attack cards one type while an Aim card and an AimCarrier card work together.</summary>
    internal static class AimRule
    {
        internal static bool IsAimCard(CardInstance card)
        {
            return GetAimedType(card) != null;
        }

        // Returns null when no Aim card is in the slots.
        internal static FunctionalCard FindAimCard(SlotArea slots)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Occupant is FunctionalCard card && IsAimCard(card))
                {
                    return card;
                }
            }

            return null;
        }

        // The type of the enemy health bar that the damage of this card hits.
        internal static CharacterType GetTargetType(CardInstance card, Character owner, SlotArea slots)
        {
            if (card == null || card.Category != CardCategory.Attack)
            {
                return owner.Type;
            }

            FunctionalCard aim = FindWorkingAimCard(slots);
            return aim == null ? owner.Type : GetAimedType(aim).Value;
        }

        // Returns null when the damage of this attack card keeps its type.
        internal static FunctionalCard FindAimCardThatChanges(BaseCard attack, SlotArea slots)
        {
            return HasDamage(attack) && GetTargetType(attack, attack.Owner, slots) != attack.Owner.Type
                ? FindWorkingAimCard(slots)
                : null;
        }

        private static FunctionalCard FindWorkingAimCard(SlotArea slots)
        {
            FunctionalCard aim = FindAimCard(slots);
            return aim != null && aim.IsActive && HasCarrier(slots) ? aim : null;
        }

        private static bool HasCarrier(SlotArea slots)
        {
            foreach (CardSlot slot in slots.Slots)
            {
                if (slot.Type == SlotType.Attack && slot.Occupant != null && IsCarrier(slot.Occupant))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsCarrier(CardInstance card)
        {
            foreach (IEffectDefinition effect in card.Definition.Effects)
            {
                if (effect.Kind == EffectKind.AimCarrier)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasDamage(BaseCard attack)
        {
            foreach (IEffectDefinition effect in attack.Definition.Effects)
            {
                if (effect.Kind == EffectKind.Damage && effect.Trigger == EffectTrigger.EachTurn)
                {
                    return true;
                }
            }

            return false;
        }

        // Returns null when the card is not an Aim card.
        private static CharacterType? GetAimedType(CardInstance card)
        {
            foreach (IEffectDefinition effect in card.Definition.Effects)
            {
                switch (effect.Kind)
                {
                    case EffectKind.AimSoul:
                        return CharacterType.Soul;
                    case EffectKind.AimBody:
                        return CharacterType.Body;
                    case EffectKind.AimMind:
                        return CharacterType.Mind;
                }
            }

            return null;
        }
    }
}