using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Calculates bonus armor from Nazar charges on living enemies.</summary>
    internal static class NazarArmorBonus
    {
        public static long Calculate(
            BaseCard card,
            IReadOnlyList<Enemy> enemies)
        {
            if (enemies == null)
            {
                return 0;
            }

            long multiplier = 0;

            foreach (IEffectDefinition effect in card.Definition.Effects)
            {
                if (effect.Kind == EffectKind.NazarArmor)
                {
                    multiplier = checked(multiplier + effect.Amount);
                }
            }

            if (multiplier == 0)
            {
                return 0;
            }

            long charges = 0;

            foreach (Enemy enemy in enemies)
            {
                if (enemy.Health.IsAlive)
                {
                    charges = checked(charges + enemy.Nazar.Count);
                }
            }

            return checked(charges * multiplier);
        }
    }
}
