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
    public sealed class BattleHudTestDriver : MonoBehaviour
    {
        [SerializeField] private TurnClock turnClock;
        [SerializeField] private BattleHud battleHud;

        private void Start()
        {
            var characters = new[]
            {
                new Character(CharacterType.Soul, 10),
                new Character(CharacterType.Body, 10),
                new Character(CharacterType.Mind, 10)
            };

            var setup = new BattleSetup(
                characters: characters,
                encounter: new TestEncounter(),
                random: new SeededRandom(1),
                attackSlots: 3,
                defenseSlots: 3,
                functionalSlots: 3,
                attackHandLimit: 3,
                defenseHandLimit: 3,
                functionalHandLimit: 3,
                startingHand: Array.Empty<CardInstance>(),
                startingDrawPile: Array.Empty<FunctionalCard>());

            var battle = new BattleSystem(setup);
            battle.Start();
            turnClock.Bind(battle);
            battleHud.Bind(battle);
        }

        private sealed class TestEncounter : IEncounterDefinition
        {
            public string Id => "encounter_hud_test";
            public bool IsFinalBoss => false;

            public IReadOnlyList<IEnemyDefinition> Enemies { get; } =
                new IEnemyDefinition[] { new TestEnemy() };
        }

        private sealed class TestEnemy : IEnemyDefinition
        {
            public string Id => "enemy_hud_test";
            public int GetMaxHealth(CharacterType type) => 1;

            public IReadOnlyList<EnemyAction> Actions { get; } =
                new[] { new EnemyAction(Array.Empty<IEffectDefinition>(), 1, CharacterType.Soul) };
        }
    }
}