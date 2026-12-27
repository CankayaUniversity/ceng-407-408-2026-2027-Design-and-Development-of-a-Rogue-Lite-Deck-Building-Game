using System;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Applies Nazar damage once per attack card each turn.</summary>
    internal sealed class NazarDamageBonus
    {
        private readonly Action<FunctionalCard, bool> report;
        private bool firstHitResolved;

        public NazarDamageBonus(Action<FunctionalCard, bool> report)
        {
            this.report = report;
        }

        public int Apply(EffectContext context, int damage)
        {
            if (firstHitResolved)
            {
                return damage;
            }

            firstHitResolved = true;

            Enemy target = FindTarget(context);

            if (target == null)
            {
                return damage;
            }

            int totalBonus = 0;

            foreach (var slot in context.Battle.Slots.Slots)
            {
                if (!(slot.Occupant is FunctionalCard card)
                    || !card.IsActive
                    || card.Owner != context.Owner)
                {
                    continue;
                }

                bool hasNazarDamage = false;
                int multiplier = 0;

                foreach (IEffectDefinition effect in card.Definition.Effects)
                {
                    if (effect.Kind == EffectKind.NazarDamage)
                    {
                        hasNazarDamage = true;
                        multiplier = checked(multiplier + effect.Amount);
                    }
                }

                if (!hasNazarDamage)
                {
                    continue;
                }

                int bonus = checked(multiplier * target.Nazar.Count);

                report(card, bonus != 0);
                totalBonus = checked(totalBonus + bonus);
            }

            return checked(damage + totalBonus);
        }

        private static Enemy FindTarget(EffectContext context)
        {
            foreach (Enemy enemy in context.Battle.Enemies)
            {
                if (enemy.GetHealth(context.Owner.Type) == context.Target)
                {
                    return enemy;
                }
            }

            return null;
        }
    }
}
