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
    /// <summary>Starts a small battle in a test scene, so both results can be seen.</summary>
    public sealed class BattleResultViewTest : MonoBehaviour
    {
        [SerializeField] private BattleResultView battleResultView;

        private BattleSystem battle;

        private void Start()
        {
            if (battleResultView == null)
            {
                Debug.LogError("BattleResultView is not assigned.");
                return;
            }

            battle = new BattleSystem(CreateSetup());
            battle.Start();
            battleResultView.Bind(battle);
        }

        // Called by a button in the test scene.
        public void KillAllEnemies()
        {
            foreach (Enemy enemy in battle.Enemies)
            {
                Kill(enemy.GetHealth(CharacterType.Soul));
                Kill(enemy.GetHealth(CharacterType.Body));
                Kill(enemy.GetHealth(CharacterType.Mind));
            }
        }

        // Called by a button in the test scene.
        public void KillOneCharacter()
        {
            Kill(battle.Characters[0].Health);
        }

        private static void Kill(Health health)
        {
            health.TakeDamage(health.Maximum);
        }

        // All numbers are temporary test values, not game rules.
        private static BattleSetup CreateSetup()
        {
            var characters = new[]
            {
                new Character(CharacterType.Soul, 10),
                new Character(CharacterType.Body, 10),
                new Character(CharacterType.Mind, 10),
            };

            return new BattleSetup(
                characters,
                new TestEncounter(),
                new SeededRandom(1),
                attackSlots: 3,
                defenseSlots: 3,
                functionalSlots: 3,
                attackHandLimit: 2,
                defenseHandLimit: 2,
                functionalHandLimit: 5,
                startingHand: new CardInstance[0],
                startingDrawPile: new FunctionalCard[0]);
        }

        private sealed class TestEncounter : IEncounterDefinition
        {
            public string Id => "encounter_test";
            public IReadOnlyList<IEnemyDefinition> Enemies { get; } = new IEnemyDefinition[] { new TestEnemy() };
            public bool IsFinalBoss => false;
        }

        // An enemy without actions: it only has health.
        private sealed class TestEnemy : IEnemyDefinition
        {
            public string Id => "enemy_test";
            public int GetMaxHealth(CharacterType type) => 10;
            public IReadOnlyList<EnemyAction> Actions { get; } = new EnemyAction[0];
        }
    }
}