using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Increases Nazar charges on all living enemies.</summary>
    public sealed class GrowNazarHandler : IEffectHandler
    {
        public EffectKind Kind => EffectKind.GrowNazar;

        public bool NeedsTarget => false;

        public bool Apply(IEffectDefinition effect, EffectContext context)
        {
            bool changed = false;

            foreach (Enemy enemy in context.Battle.Enemies)
            {
                if (!enemy.Health.IsAlive || enemy.Nazar.Count == 0)
                {
                    continue;
                }

                int increase = checked((int)System.Math.Ceiling(
                    (decimal)enemy.Nazar.Count * effect.Amount / 100));

                if (increase > 0)
                {
                    enemy.Nazar.Add(increase);
                    changed = true;
                }
            }

            return changed;
        }
    }
}
