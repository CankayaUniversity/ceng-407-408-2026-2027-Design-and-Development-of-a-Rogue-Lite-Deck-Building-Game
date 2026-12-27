using System;
using System.Collections.Generic;
using Corpanimente.Presentation.Battle;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Map;
using UnityEngine;

namespace Corpanimente.Presentation.Testing
{
    public sealed class EnemyViewTest : MonoBehaviour
    {
        [SerializeField] private EnemyView firstEnemyView;
        [SerializeField] private EnemyView secondEnemyView;
        [SerializeField] private Sprite firstEnemySprite;

        private const int DamageAmount = 20;

        private BattleSystem battle;

        private void Start()
        {
            if (firstEnemyView == null || secondEnemyView == null)
            {
                Debug.LogError("Both enemy views must be assigned.", this);
                return;
            }

            if (firstEnemyView == secondEnemyView)
            {
                Debug.LogError("Assign two different enemy views.", this);
                return;
            }

            if (firstEnemySprite == null)
            {
                Debug.LogError("Assign a sprite for the first enemy.", this);
                return;
            }

            battle = CreateBattle();
            battle.Start();

            BindEnemyViews();
        }

        private void BindEnemyViews()
        {
            firstEnemyView.Bind(
                battle.Enemies[0],
                firstEnemySprite,
                battle.Events
            );

            // The second enemy uses the prefab placeholder.
            secondEnemyView.Bind(
                battle.Enemies[1],
                null,
                battle.Events
            );
        }

        public void DamageFirstEnemy()
        {
            if (battle == null || battle.Status != BattleStatus.Active)
            {
                return;
            }

            Enemy firstEnemy = battle.Enemies[0];

            if (!firstEnemy.IsAlive)
            {
                return;
            }

            foreach (CharacterType type in new[] { CharacterType.Soul, CharacterType.Body, CharacterType.Mind })
            {
                Health health = firstEnemy.GetHealth(type);
                if (health.IsAlive)
                {
                    health.TakeDamage(DamageAmount);
                    break;
                }
            }
        }

        private BattleSystem CreateBattle()
        {
            Character[] characters =
            {
                new Character(CharacterType.Soul, 100),
                new Character(CharacterType.Body, 100),
                new Character(CharacterType.Mind, 100)
            };

            EnemyAction attackAction = new EnemyAction(
                new IEffectDefinition[]
                {
                    new TestEffect(EffectKind.Damage, 15)
                },
                3,
                CharacterType.Soul
            );

            EnemyAction healAction = new EnemyAction(
                new IEffectDefinition[]
                {
                    new TestEffect(EffectKind.Heal, 10)
                },
                2,
                CharacterType.Body
            );

            IEnemyDefinition[] enemies =
            {
                new TestEnemy("enemy_attacker", 100, attackAction),
                new TestEnemy("enemy_healer", 80, healAction)
            };

            BattleSetup setup = new BattleSetup(
                characters: characters,
                encounter: new TestEncounter(enemies),
                random: new TestRandom(),
                attackSlots: 2,
                defenseSlots: 2,
                functionalSlots: 5,
                attackHandLimit: 2,
                defenseHandLimit: 2,
                functionalHandLimit: 5,
                startingHand: Array.Empty<CardInstance>(),
                startingDrawPile: Array.Empty<FunctionalCard>()
            );

            return new BattleSystem(setup);
        }

        private sealed class TestEnemy : IEnemyDefinition
        {
            public string Id { get; }
            private readonly int maxHealth;
            public int GetMaxHealth(CharacterType type) => maxHealth;
            public IReadOnlyList<EnemyAction> Actions { get; }

            public TestEnemy(
                string id,
                int maxHealth,
                EnemyAction action)
            {
                Id = id;
                this.maxHealth = maxHealth;
                Actions = new[] { action };
            }
        }

        private sealed class TestEncounter : IEncounterDefinition
        {
            public string Id => "encounter_enemy_view_test";

            public bool IsFinalBoss => false;

            public IReadOnlyList<IEnemyDefinition> Enemies { get; }

            public TestEncounter(IReadOnlyList<IEnemyDefinition> enemies)
            {
                Enemies = enemies;
            }
        }

        private sealed class TestEffect : IEffectDefinition
        {
            public EffectKind Kind { get; }

            public int Amount { get; }

            public EffectTrigger Trigger => EffectTrigger.EachTurn;

            public IDamageType DamageType { get; }

            public bool ActsInEnemyTurn => false;

            public ModifierScope Scope =>
                ModifierScope.AllAttackCards;

            public TestEffect(EffectKind kind, int amount)
            {
                Kind = kind;
                Amount = amount;

                DamageType = kind == EffectKind.Damage
                    ? new TestDamageType()
                    : null;
            }
        }

        private sealed class TestDamageType : IDamageType
        {
            public string Id => "damage_test";
        }

        private sealed class TestRandom : IRandom
        {
            private readonly System.Random random =
                new System.Random(42);

            public int Next(int minInclusive, int maxExclusive)
            {
                return random.Next(minInclusive, maxExclusive);
            }

            public void Shuffle<T>(IList<T> items)
            {
                for (int i = items.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);

                    T temporary = items[i];
                    items[i] = items[j];
                    items[j] = temporary;
                }
            }
        }
    }
}