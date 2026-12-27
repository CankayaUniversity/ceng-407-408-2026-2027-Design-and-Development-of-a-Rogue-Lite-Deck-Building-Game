using System;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>The target rules of the mini demo.</summary>
    public sealed class BattleTargetSelector : ITargetSelector
    {
        public Health SelectTarget(IEffectDefinition effect, EffectContext context)
        {
            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            bool isEnemyEffect = context.Enemy != null;

            // The battle already chose the target of this hit, because a guard card can change it.
            if (isEnemyEffect && context.Target != null)
            {
                return context.Target;
            }

            switch (effect.Kind)
            {
                case EffectKind.Damage:
                    return isEnemyEffect
                        ? FindNamedCharacter(context.Battle, context.Enemy)
                        : FindFirstAvailableBar(
                            context.Battle,
                            AimRule.GetTargetType(context.Source, context.Owner, context.Battle.Slots));

                case EffectKind.Heal:
                    if (isEnemyEffect)
                    {
                        throw new InvalidOperationException(
                            "No target rule is decided for the healing of an enemy.");
                    }

                    return context.Owner.Health;

                default:
                    throw new InvalidOperationException(
                        $"No target rule is decided for effect kind {effect.Kind}.");
            }
        }

        // Skip enemies whose matching health bar is empty.
        private static Health FindFirstAvailableBar(
            BattleSystem battle, CharacterType type)
        {
            foreach (Enemy enemy in battle.Enemies)
            {
                Health health = enemy.GetHealth(type);

                if (health.IsAlive)
                {
                    return health;
                }
            }

            return null;
        }

        private static Health FindNamedCharacter(BattleSystem battle, Enemy enemy)
        {
            if (enemy.NextAction == null)
            {
                throw new InvalidOperationException(
                    $"Enemy {enemy.Definition.Id} has no action to read a target from.");
            }

            CharacterType targetType = enemy.NextAction.TargetCharacter;

            foreach (Character character in battle.Characters)
            {
                if (character.Type == targetType)
                {
                    return character.Health;
                }
            }

            // Returning null here would hide the error as a skipped effect.
            throw new InvalidOperationException(
                $"The battle has no character of type {targetType}.");
        }
    }
}