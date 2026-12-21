using System;
using System.Collections.Generic;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Core;

namespace Corpanimente.Rules.Characters
{
    /// <summary>Chooses the actions in their written order and starts again after the last one.</summary>
    public sealed class SequentialBehavior : IEnemyBehavior
    {
        private readonly List<EnemyAction> actions;
        private int nextIndex;

        public SequentialBehavior(IReadOnlyList<EnemyAction> actions)
        {
            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            // A copy, so a later change of the source list cannot change the order.
            this.actions = new List<EnemyAction>(actions);
        }

        public EnemyAction ChooseAction(BattleSystem battle, IRandom random)
        {
            if (actions.Count == 0)
            {
                return null;
            }

            EnemyAction action = actions[nextIndex];
            nextIndex = (nextIndex + 1) % actions.Count;
            return action;
        }
    }
}