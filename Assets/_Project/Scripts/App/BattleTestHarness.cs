using System;
using System.Collections.Generic;
using System.Linq;
using Corpanimente.Content;
using Corpanimente.Presentation.Battle;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using UnityEngine;

namespace Corpanimente.App
{
    /// <summary>Builds one battle from the data in the Inspector and connects it to the views of the scene.</summary>
    public sealed class BattleTestHarness : MonoBehaviour
    {
        private const int AttackSlots = 3;
        private const int DefenseSlots = 3;
        private const int FunctionalSlots = 3;

        private const int AttackHandLimit = 4;
        private const int DefenseHandLimit = 3;
        private const int FunctionalHandLimit = 5;

        [Header("Battle data")]
        [SerializeField] private EncounterData encounter;
        [SerializeField] private List<CardData> startingHand = new List<CardData>();
        [SerializeField] private List<CardData> startingDrawPile = new List<CardData>();
        [SerializeField, Tooltip("The same seed always gives the same card order. 0 gives every battle a new seed.")]
        private int randomSeed = 1;
        [SerializeField] private int soulMaxHealth;
        [SerializeField] private int bodyMaxHealth;
        [SerializeField] private int mindMaxHealth;

        [Header("Cards")]
        // Its slots must be in the order of SlotArea: attack, defense, functional.
        [SerializeField] private Transform slotRows;
        [SerializeField] private HandView handView;
        [SerializeField] private DrawPileView drawPileView;
        [SerializeField] private DiscardPileView discardPileView;

        [Header("Health bars")]
        [SerializeField] private HealthView soulHealthView;
        [SerializeField] private HealthView bodyHealthView;
        [SerializeField] private HealthView mindHealthView;

        [Header("Enemies")]
        // The first view shows the first enemy of the encounter, and so on.
        [SerializeField] private List<EnemyView> enemyViews = new List<EnemyView>();

        [Header("Battle controls")]
        [SerializeField] private BattleHud battleHud;
        [SerializeField] private BattleResultView battleResultView;
        [SerializeField] private TurnClock turnClock;

        private void Start()
        {
            List<string> problems = FindProblems();
            if (problems.Count > 0)
            {
                Debug.LogError("The battle was not started:\n- " + string.Join("\n- ", problems), this);
                return;
            }

            var soul = new Character(CharacterType.Soul, soulMaxHealth);
            var body = new Character(CharacterType.Body, bodyMaxHealth);
            var mind = new Character(CharacterType.Mind, mindMaxHealth);

            var battle = new BattleSystem(CreateSetup(new[] { soul, body, mind }));

            // Started before the views are bound: the draw pile is shuffled and enemies choose
            // their first action here, and requests are rejected until the battle is active.
            battle.Start();

            BindSlots(battle);
            handView.Bind(battle);
            drawPileView.Bind(battle);
            discardPileView.Bind(battle);
            soulHealthView.Bind(soul.Health);
            bodyHealthView.Bind(body.Health);
            mindHealthView.Bind(mind.Health);
            BindEnemies(battle);
            battleHud.Bind(battle);
            battleResultView.Bind(battle);

            // Last, so no turn can be resolved before every view listens.
            turnClock.Bind(battle);
        }

        private BattleSetup CreateSetup(Character[] characters)
        {
            // One factory for the hand and the draw pile, so every card gets its own id.
            var factory = new CardFactory();
            List<CardInstance> handCards = CreateCards(startingHand, factory, characters);
            List<CardInstance> drawPileCards = CreateCards(startingDrawPile, factory, characters);

            return new BattleSetup(
                characters,
                encounter,
                new SeededRandom(ChooseSeed()),
                attackSlots: AttackSlots,
                defenseSlots: DefenseSlots,
                functionalSlots: FunctionalSlots,
                attackHandLimit: AttackHandLimit,
                defenseHandLimit: DefenseHandLimit,
                functionalHandLimit: FunctionalHandLimit,
                startingHand: handCards,

                // FindProblems already checked that every card of the draw pile is functional.
                startingDrawPile: drawPileCards.Cast<FunctionalCard>().ToList());
        }

        // The full name is needed, because System has a Random class too.
        private int ChooseSeed()
        {
            return randomSeed != 0 ? randomSeed : UnityEngine.Random.Range(1, int.MaxValue);
        }

        private static List<CardInstance> CreateCards(
            List<CardData> cardData, CardFactory factory, Character[] characters)
        {
            var cards = new List<CardInstance>();
            foreach (CardData data in cardData)
            {
                cards.Add(factory.Create(data, FindOwner(data, characters)));
            }

            return cards;
        }

        // The owner is the first character that can use the card.
        private static Character FindOwner(CardData data, Character[] characters)
        {
            foreach (Character character in characters)
            {
                if (data.CanBeUsedBy(character.Type))
                {
                    return character;
                }
            }

            throw new InvalidOperationException($"No character can use the card {data.name}.");
        }

        private void BindSlots(BattleSystem battle)
        {
            SlotView[] slotViews = FindSlotViews();
            for (int i = 0; i < slotViews.Length; i++)
            {
                slotViews[i].Bind(battle, battle.Slots.Slots[i]);
            }
        }

        // The slots have the same names, so they are read in screen order instead of assigned by hand.
        private SlotView[] FindSlotViews()
        {
            return slotRows.GetComponentsInChildren<SlotView>();
        }

        private void BindEnemies(BattleSystem battle)
        {
            for (int i = 0; i < enemyViews.Count; i++)
            {
                if (i >= battle.Enemies.Count)
                {
                    enemyViews[i].gameObject.SetActive(false);
                    continue;
                }

                // An encounter asset can only hold EnemyData, so the cast is safe.
                // A missing sprite is fine: the view then keeps its placeholder.
                Enemy enemy = battle.Enemies[i];
                var data = (EnemyData)enemy.Definition;
                enemyViews[i].Bind(enemy, data.Sprite, battle.Events);
            }
        }

        // Collects every problem, so the Inspector can be fixed in one go.
        private List<string> FindProblems()
        {
            var problems = new List<string>();

            RequireReference(encounter, nameof(encounter), problems);
            RequireReference(slotRows, nameof(slotRows), problems);
            RequireReference(handView, nameof(handView), problems);
            RequireReference(drawPileView, nameof(drawPileView), problems);
            RequireReference(discardPileView, nameof(discardPileView), problems);
            RequireReference(soulHealthView, nameof(soulHealthView), problems);
            RequireReference(bodyHealthView, nameof(bodyHealthView), problems);
            RequireReference(mindHealthView, nameof(mindHealthView), problems);
            RequireReference(battleHud, nameof(battleHud), problems);
            RequireReference(battleResultView, nameof(battleResultView), problems);
            RequireReference(turnClock, nameof(turnClock), problems);

            RequirePositive(soulMaxHealth, nameof(soulMaxHealth), problems);
            RequirePositive(bodyMaxHealth, nameof(bodyMaxHealth), problems);
            RequirePositive(mindMaxHealth, nameof(mindMaxHealth), problems);

            CheckStartingCards(problems);
            CheckSlotViews(problems);
            CheckEnemies(problems);

            return problems;
        }

        private void CheckStartingCards(List<string> problems)
        {
            if (startingHand.Any(card => card == null))
            {
                problems.Add($"{nameof(startingHand)} has an empty entry.");
            }

            if (startingDrawPile.Any(card => card == null))
            {
                problems.Add($"{nameof(startingDrawPile)} has an empty entry.");
            }

            foreach (CardData card in startingDrawPile)
            {
                if (card != null && card.Category != CardCategory.Functional)
                {
                    problems.Add($"{nameof(startingDrawPile)} has {card.name}, which is not a functional card.");
                }
            }
        }

        private void CheckSlotViews(List<string> problems)
        {
            if (slotRows == null)
            {
                return;
            }

            int expected = AttackSlots + DefenseSlots + FunctionalSlots;
            int found = FindSlotViews().Length;
            if (found != expected)
            {
                problems.Add($"{nameof(slotRows)} has {found} slots, but the battle needs {expected}.");
            }
        }

        private void CheckEnemies(List<string> problems)
        {
            if (enemyViews.Any(view => view == null))
            {
                problems.Add($"{nameof(enemyViews)} has an empty entry.");
            }
            else if (enemyViews.Distinct().Count() != enemyViews.Count)
            {
                problems.Add($"{nameof(enemyViews)} contains the same view twice.");
            }

            if (encounter == null)
            {
                return;
            }

            // Compared as a Unity object, because a missing asset is not always null in C#.
            if (encounter.Enemies.Any(enemy => (EnemyData)enemy == null))
            {
                problems.Add($"The encounter {encounter.name} has an empty enemy entry.");
            }

            if (encounter.Enemies.Count > enemyViews.Count)
            {
                problems.Add(
                    $"The encounter {encounter.name} has {encounter.Enemies.Count} enemies, " +
                    $"but {nameof(enemyViews)} has only {enemyViews.Count} views.");
            }
        }

        private static void RequireReference(
            UnityEngine.Object reference, string fieldName, List<string> problems)
        {
            if (reference == null)
            {
                problems.Add($"{fieldName} is not assigned.");
            }
        }

        private static void RequirePositive(int value, string fieldName, List<string> problems)
        {
            if (value <= 0)
            {
                problems.Add($"{fieldName} must be greater than 0.");
            }
        }
    }
}