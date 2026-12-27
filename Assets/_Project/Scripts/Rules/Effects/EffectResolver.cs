using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Effects
{
    /// <summary>Selects a target if one is needed and applies the registered effect handler.</summary>
    public sealed class EffectResolver
    {
        private readonly Dictionary<EffectKind, IEffectHandler> handlers =
            new Dictionary<EffectKind, IEffectHandler>();

        private readonly ITargetSelector targetSelector;

        public EffectResolver(
            IEnumerable<IEffectHandler> handlers,
            ITargetSelector targetSelector)
        {
            if (handlers == null)
            {
                throw new ArgumentNullException(nameof(handlers));
            }

            if (targetSelector == null)
            {
                throw new ArgumentNullException(nameof(targetSelector));
            }

            this.targetSelector = targetSelector;

            foreach (IEffectHandler handler in handlers)
            {
                if (handler == null)
                {
                    throw new ArgumentException(
                        "Effect handlers must not contain null.", nameof(handlers));
                }

                if (this.handlers.ContainsKey(handler.Kind))
                {
                    throw new ArgumentException(
                        $"A handler for {handler.Kind} is already registered.",
                        nameof(handlers));
                }

                this.handlers.Add(handler.Kind, handler);
            }
        }

        // Returns true when the effect changed something.
        public bool Resolve(IEffectDefinition effect, EffectContext context)
        {
            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (!handlers.TryGetValue(effect.Kind, out IEffectHandler handler))
            {
                throw new InvalidOperationException(
                    $"No handler is registered for effect kind {effect.Kind}.");
            }

            // Stays empty for a handler that needs no target.
            Health target = null;

            if (handler.NeedsTarget)
            {
                target = targetSelector.SelectTarget(effect, context);

                // Cards act one after another, so an earlier card may have defeated the last enemy.
                if (target == null)
                {
                    return false;
                }
            }

            var resolvedContext = new EffectContext(
                context.Battle,
                context.Source,
                context.Owner,
                context.Enemy,
                target,
                context.ActivationId)
            {
                NazarBonus = context.NazarBonus
            };

            return handler.Apply(effect, resolvedContext);
        }

        // Passive kinds have no handler and are never run on their own.
        // This is the only place that decides which kinds are passive.
        public static bool IsPassive(EffectKind kind)
        {
            switch (kind)
            {
                case EffectKind.AddDamage:
                case EffectKind.AddAttacks:
                case EffectKind.Armor:
                case EffectKind.NazarDamage:
                case EffectKind.NazarArmor:
                case EffectKind.AimCarrier:
                case EffectKind.AimSoul:
                case EffectKind.AimBody:
                case EffectKind.AimMind:
                case EffectKind.MindGuard:
                case EffectKind.GuardSoul:
                case EffectKind.GuardBody:
                case EffectKind.EvenSlotsArmor:
                    return true;
                default:
                    return false;
            }
        }
    }
}