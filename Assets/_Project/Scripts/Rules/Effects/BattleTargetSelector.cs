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

            switch (effect.Kind)
            {
                case EffectKind.Damage:
                    return isEnemyEffect
                        ? FindNamedCharacter(context.Battle, context.Enemy)
                        : FindFirstLivingEnemy(context.Battle);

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

        // Returns null when every enemy is dead; EffectResolver then skips the effect.
        private static Health FindFirstLivingEnemy(BattleSystem battle)
        {
            foreach (Enemy enemy in battle.Enemies)
            {
                if (enemy.Health.IsAlive)
                {
                    return enemy.Health;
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