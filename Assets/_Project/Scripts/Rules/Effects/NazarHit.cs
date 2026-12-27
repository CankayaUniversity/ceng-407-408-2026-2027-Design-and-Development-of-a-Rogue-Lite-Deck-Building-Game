using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Applies Nazar charges to the enemy receiving the hit.</summary>
    public static class NazarHit
    {
        public static bool Apply(EffectContext context)
        {
            if (context.Source == null ||
                context.Source.Category != CardCategory.Attack)
            {
                return false;
            }

            int amount = 0;

            foreach (IEffectDefinition effect in context.Source.Definition.Effects)
            {
                if (effect.Kind == EffectKind.AddNazar &&
                    effect.Trigger == EffectTrigger.EachTurn)
                {
                    amount = checked(amount + effect.Amount);
                }
            }

            if (amount == 0)
            {
                return false;
            }

            foreach (Enemy enemy in context.Battle.Enemies)
            {
                if (enemy.GetHealth(context.Owner.Type) == context.Target)
                {
                    enemy.Nazar.Add(amount);
                    return true;
                }
            }

            return false;
        }
    }
}