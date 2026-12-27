using System;
using System.Collections.Generic;
using Corpanimente.Content;
using Corpanimente.Presentation.Battle;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Map;
using UnityEngine;

namespace Corpanimente.Presentation.Testing
{
    /// <summary>Starts a small battle in a test scene, so cards can be dragged by hand.</summary>
    public sealed class CardDragTest : MonoBehaviour
    {
        [SerializeField] private TurnClock turnClock;
        [SerializeField] private BattleHud battleHud;
        [SerializeField] private BattleResultView battleResultView;
        [SerializeField] private HandView handView;

        // Its slots must be in the order of SlotArea: attack, defense, functional.
        [SerializeField] private Transform slotRows;
        [SerializeField] private CardData[] startingHand;

        private void Start()
        {
            var battle = new BattleSystem(CreateSetup());
            battle.Start();

            BindSlots(battle);
            handView.Bind(battle);
            battleHud.Bind(battle);
            battleResultView.Bind(battle);
            turnClock.Bind(battle);
        }

        private void BindSlots(BattleSystem battle)
        {
            SlotView[] slotViews = slotRows.GetComponentsInChildren<SlotView>();
            if (slotViews.Length != battle.Slots.Slots.Count)
            {
                Debug.LogError(
                    $"The screen has {slotViews.Length} slots, the battle has {battle.Slots.Slots.Count}.", this);
                return;
            }

            for (int i = 0; i < slotViews.Length; i++)
            {
                slotViews[i].Bind(battle, battle.Slots.Slots[i]);
            }
        }

        // All numbers are temporary test values, not game rules.
        private BattleSetup CreateSetup()
        {
            var characters = new[]
            {
                new Character(CharacterType.Soul, 10),
                new Character(CharacterType.Body, 10),
                new Character(CharacterType.Mind, 10)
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
                startingHand: CreateCards(characters),
                startingDrawPile: Array.Empty<FunctionalCard>());
        }

        private List<CardInstance> CreateCards(Character[] characters)
        {
            var factory = new CardFactory();
            var cards = new List<CardInstance>();
            foreach (CardData data in startingHand)
            {
                cards.Add(factory.Create(data, FindOwner(data, characters)));
            }

            return cards;
        }

        private static Character FindOwner(CardData data, Character[] characters)
        {
            foreach (Character character in characters)
            {
                if (data.CanBeUsedBy(character.Type))
                {
                    return character;
                }
            }

            throw new InvalidOperationException($"No character can use {data.name}.");
        }

        private sealed class TestEncounter : IEncounterDefinition
        {
            public string Id => "encounter_card_drag_test";
            public bool IsFinalBoss => false;

            public IReadOnlyList<IEnemyDefinition> Enemies { get; } =
                new IEnemyDefinition[] { new TestEnemy() };
        }

        // An enemy without actions: the battle ends only when attack cards defeat it.
        private sealed class TestEnemy : IEnemyDefinition
        {
            public string Id => "enemy_card_drag_test";
            public int GetMaxHealth(CharacterType type) => 10;
            public IReadOnlyList<EnemyAction> Actions { get; } = Array.Empty<EnemyAction>();
        }
    }
}