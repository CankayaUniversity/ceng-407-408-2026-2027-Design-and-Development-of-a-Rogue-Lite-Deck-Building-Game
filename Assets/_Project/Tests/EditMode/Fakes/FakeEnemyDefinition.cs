using System.Collections.Generic;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Tests.Fakes
{
    /// <summary>An enemy definition built in code. Counts how often its actions are read.</summary>
    public sealed class FakeEnemyDefinition : IEnemyDefinition
    {
        private readonly EnemyAction[] actions;

        public string Id { get; }
        public int MaxHealth { get; }
        public int ActionsReadCount { get; private set; }

        public IReadOnlyList<EnemyAction> Actions
        {
            get
            {
                ActionsReadCount++;
                return actions;
            }
        }

        public FakeEnemyDefinition(string id, int maxHealth, params EnemyAction[] actions)
        {
            Id = id;
            MaxHealth = maxHealth;
            this.actions = actions;
        }
    }
}