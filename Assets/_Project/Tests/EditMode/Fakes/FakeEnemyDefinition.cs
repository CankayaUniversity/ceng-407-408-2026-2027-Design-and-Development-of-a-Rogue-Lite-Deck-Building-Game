using System;
using System.Collections.Generic;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Tests.Fakes
{
    /// <summary>An enemy definition built in code. Counts how often its actions are read.</summary>
    public sealed class FakeEnemyDefinition : IEnemyDefinition
    {
        private readonly EnemyAction[] actions;
        private readonly int soulMaxHealth;
        private readonly int bodyMaxHealth;
        private readonly int mindMaxHealth;

        public string Id { get; }
        public int ActionsReadCount { get; private set; }

        public IReadOnlyList<EnemyAction> Actions
        {
            get
            {
                ActionsReadCount++;
                return actions;
            }
        }

        public FakeEnemyDefinition(
            string id,
            int maxHealth,
            params EnemyAction[] actions)
            : this(id, maxHealth, maxHealth, maxHealth, actions)
        {
        }

        public FakeEnemyDefinition(
            string id,
            int soulMaxHealth,
            int bodyMaxHealth,
            int mindMaxHealth,
            params EnemyAction[] actions)
        {
            Id = id;
            this.soulMaxHealth = soulMaxHealth;
            this.bodyMaxHealth = bodyMaxHealth;
            this.mindMaxHealth = mindMaxHealth;
            this.actions = actions;
        }

        public int GetMaxHealth(CharacterType type)
        {
            switch (type)
            {
                case CharacterType.Soul:
                    return soulMaxHealth;

                case CharacterType.Body:
                    return bodyMaxHealth;

                case CharacterType.Mind:
                    return mindMaxHealth;

                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }
    }
}