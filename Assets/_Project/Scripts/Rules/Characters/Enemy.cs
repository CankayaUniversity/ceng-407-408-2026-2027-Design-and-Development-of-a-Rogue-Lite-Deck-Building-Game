using System;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Core;

namespace Corpanimente.Rules.Characters
{
    /// <summary>One opponent in a battle.</summary>
    public sealed class Enemy
    {
        public IEnemyDefinition Definition { get; }
        public Health Health { get; }
        public IEnemyBehavior Behavior { get; }
        public NazarCharges Nazar { get; } = new NazarCharges();

        // Null if no action has been chosen or the enemy has no actions.
        public EnemyAction NextAction { get; private set; }
        public int TurnsUntilAction { get; private set; }

        public Enemy(IEnemyDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            Definition = definition;
            Health = new Health(definition.MaxHealth);

            // The only read of Actions: the content asset builds new objects on every read.
            Behavior = new SequentialBehavior(definition.Actions);
        }

        internal void ChooseNextAction(BattleSystem battle, IRandom random)
        {
            NextAction = Behavior.ChooseAction(battle, random);
            TurnsUntilAction = NextAction == null ? 0 : NextAction.CountdownTurns;
        }

        // Returns true in the turn in which the enemy acts.
        internal bool AdvanceCountdown()
        {
            if (NextAction == null)
            {
                return false;
            }

            if (TurnsUntilAction == 0)
            {
                throw new InvalidOperationException("The next action must be chosen before the countdown goes on.");
            }

            TurnsUntilAction--;
            return TurnsUntilAction == 0;
        }
    }
}