using System;
using System.Collections.Generic;
using System.Linq;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    public class FibonacciCardTests
    {
        private Character mind;
        private CardFactory factory;
        private BattleSystem battle;

        // One enemy that never acts and has enough health for every turn of a test.
        [SetUp]
        public void SetUp()
        {
            var soul = new Character(CharacterType.Soul, 10);
            var body = new Character(CharacterType.Body, 10);
            mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 1000)),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();
        }

        // Which cards grow

        [Test]
        public void Create_AttackCardWithLimit_StartsWithFirstNumberAndLimit()
        {
            BaseCard card = CreateFibonacci(21);

            Assert.AreEqual(1, card.Fibonacci.Damage);
            Assert.AreEqual(21, card.Fibonacci.Limit);
        }

        [Test]
        public void Create_AttackCardWithoutLimit_DoesNotGrow()
        {
            var card = (BaseCard)CreateCard(
                "attack", CardCategory.Attack, Properties((PropertyKey.AttacksPerTurn, 1)));

            Assert.IsNull(card.Fibonacci);
        }

        [Test]
        public void Create_DefenseCardWithLimit_DoesNotGrow()
        {
            var card = (BaseCard)CreateCard(
                "defense", CardCategory.Defense, Properties((PropertyKey.FibonacciLimit, 21)));

            Assert.IsNull(card.Fibonacci);
        }

        [Test]
        public void Create_LimitBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateFibonacci(0));
        }

        // Growth

        [Test]
        public void ResolveTurn_EveryTurn_DamageFollowsTheNumbersAndStopsAtTheLimit()
        {
            PlaceAttack(CreateFibonacci(21), 0);

            CollectionAssert.AreEqual(new[] { 1, 1, 2, 3, 5, 8, 13, 21, 21, 21 }, ResolveTurns(10));
        }

        [TestCase(1, new[] { 1, 1, 1, 1 })]
        [TestCase(5, new[] { 1, 1, 2, 3, 5, 5, 5 })]
        public void ResolveTurn_OtherLimit_StopsThere(int limit, int[] expected)
        {
            PlaceAttack(CreateFibonacci(limit), 0);

            CollectionAssert.AreEqual(expected, ResolveTurns(expected.Length));
        }

        [Test]
        public void ResolveTurn_SeveralAttacks_AllUseTheSameNumber()
        {
            PlaceAttack(CreateFibonacci(21, 3), 0);

            CollectionAssert.AreEqual(new[] { 3, 3, 6, 9, 15 }, ResolveTurns(5));
        }

        [Test]
        public void ResolveTurn_AddDamage_IsAddedOnTop()
        {
            PlaceAttack(CreateFibonacci(21), 0);
            PlaceFunctional("bonus", 0, EffectKind.AddDamage, 2, 3);

            // The bonus works for three turns and does not change the growth.
            CollectionAssert.AreEqual(new[] { 3, 3, 4, 3, 5 }, ResolveTurns(5));
        }

        [Test]
        public void ResolveTurn_CardInHand_DoesNotGrow()
        {
            BaseCard card = CreateFibonacci(21);
            battle.Hand.Add(card);

            ResolveTurns(3);

            Assert.AreEqual(1, card.Fibonacci.Damage);
        }

        // Raising the limit

        [Test]
        public void ResolveTurn_LimitRaisedAfterTheStop_GrowsToTheNewLimit()
        {
            PlaceAttack(CreateFibonacci(5), 0);
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 3, 5, 5 }, ResolveTurns(6));

            PlaceRecursive(0);

            CollectionAssert.AreEqual(new[] { 5, 8, 8 }, ResolveTurns(3));
        }

        [Test]
        public void ResolveTurn_LimitRaisedBeforeTheStop_GrowsToTheNewLimit()
        {
            PlaceAttack(CreateFibonacci(5), 0);
            PlaceRecursive(0);

            CollectionAssert.AreEqual(new[] { 1, 1, 2, 3, 5, 8, 8 }, ResolveTurns(7));
        }

        [Test]
        public void ResolveTurn_LimitRaisedTwice_MovesByTwoNumbers()
        {
            BaseCard card = CreateFibonacci(5);
            PlaceAttack(card, 0);
            PlaceRecursive(0);
            PlaceRecursive(1);

            ResolveTurns(1);

            Assert.AreEqual(13, card.Fibonacci.Limit);
        }

        [Test]
        public void ResolveTurn_RecursiveWithoutFibonacci_ChangesNothingAndIsDiscarded()
        {
            var log = new List<string>();
            battle.Events.CardTriggered += (card, order) => log.Add($"{card.Definition.Id} triggered {order}");
            battle.Events.CardTriggerFailed += (card, order) => log.Add($"{card.Definition.Id} failed {order}");
            CardInstance attack = CreateCard(
                "attack", CardCategory.Attack, Properties((PropertyKey.AttacksPerTurn, 1)), DamageEachTurn(4));
            PlaceAttack(attack, 0);
            PlaceRecursive(0);

            CollectionAssert.AreEqual(new[] { 4 }, ResolveTurns(1));
            CollectionAssert.AreEqual(new[] { "recursive failed 0", "attack triggered 1" }, log);
            Assert.AreEqual(1, battle.DiscardPile.Count);
        }

        [Test]
        public void ResolveTurn_FibonacciInHand_LimitIsNotRaised()
        {
            BaseCard card = CreateFibonacci(21);
            battle.Hand.Add(card);
            PlaceRecursive(0);

            ResolveTurns(1);

            Assert.AreEqual(21, card.Fibonacci.Limit);
        }

        [Test]
        public void ResolveTurn_TwoFibonacciCards_OnlyTheLeftLimitIsRaised()
        {
            // The right card is placed first, so placement order cannot pass this test.
            BaseCard right = CreateFibonacci(21);
            BaseCard left = CreateFibonacci(21);
            PlaceAttack(right, 1);
            PlaceAttack(left, 0);
            PlaceRecursive(0);

            ResolveTurns(1);

            Assert.AreEqual(34, left.Fibonacci.Limit);
            Assert.AreEqual(21, right.Fibonacci.Limit);
        }

        [TestCase(1, 2)]
        [TestCase(5, 8)]
        [TestCase(21, 34)]
        public void RaiseLimit_FromANumber_GivesTheNextNumber(int limit, int expected)
        {
            FibonacciState fibonacci = CreateFibonacci(limit).Fibonacci;

            Assert.IsTrue(fibonacci.RaiseLimit());
            Assert.AreEqual(expected, fibonacci.Limit);
        }

        [Test]
        public void RaiseLimit_NextNumberIsTooLarge_ChangesNothing()
        {
            FibonacciState fibonacci = CreateFibonacci(int.MaxValue).Fibonacci;

            Assert.IsFalse(fibonacci.RaiseLimit());
            Assert.AreEqual(int.MaxValue, fibonacci.Limit);
        }

        // Back to the hand

        [Test]
        public void Remove_GrownCard_HasFirstValuesWhenCardRemovedIsRaised()
        {
            BaseCard card = CreateFibonacci(5);
            PlaceAttack(card, 0);
            PlaceRecursive(0);
            battle.RequestPause();
            ResolveTurns(1);
            int seenLimit = 0;
            battle.Events.CardRemoved += _ => seenLimit = card.Fibonacci.Limit;

            // The battle waits between turns, so the command is applied at once.
            RemoveAttack();

            Assert.AreEqual(5, seenLimit);
        }

        [Test]
        public void Remove_GrownCardPlacedAgain_GrowsFromTheBeginning()
        {
            BaseCard card = CreateFibonacci(3);
            PlaceAttack(card, 0);
            PlaceRecursive(0);
            ResolveTurns(4);
            battle.RequestPause();
            ResolveTurns(1);

            RemoveAttack();
            Assert.IsTrue(battle.Request(
                new PlaceCardCommand(card, mind, GetSlot(SlotType.Attack, 0))).Accepted);
            battle.Resume();

            CollectionAssert.AreEqual(new[] { 1, 1, 2, 3, 3 }, ResolveTurns(5));
        }

        // Helpers. Every card belongs to the mind, because the owner does not matter here.

        // Resolves the turns and returns the damage that the enemy took in each.
        // Resolves the turns and returns the damage that the enemy took in each.
        private int[] ResolveTurns(int count)
        {
            // A card hits the bar with the type of its owner.
            Health enemyHealth = battle.Enemies[0].GetHealth(mind.Type);
            var damage = new int[count];
            for (int i = 0; i < count; i++)
            {
                int healthBefore = enemyHealth.Current;
                battle.ResolveTurn();
                damage[i] = healthBefore - enemyHealth.Current;
            }

            return damage;
        }

        // The amount of the effect is not 1, so a test fails if the damage is read from it.
        private BaseCard CreateFibonacci(int limit, int attacksPerTurn = 1)
        {
            return (BaseCard)CreateCard(
                "fibonacci",
                CardCategory.Attack,
                Properties((PropertyKey.AttacksPerTurn, attacksPerTurn), (PropertyKey.FibonacciLimit, limit)),
                DamageEachTurn(50));
        }

        private void PlaceAttack(CardInstance card, int slotIndex)
        {
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(SlotType.Attack, slotIndex)));
        }

        private void RemoveAttack()
        {
            Assert.IsTrue(battle.Request(new RemoveCardCommand(GetSlot(SlotType.Attack, 0))).Accepted);
        }

        // Works in the next turn only.
        private void PlaceRecursive(int slotIndex)
        {
            PlaceFunctional("recursive", slotIndex, EffectKind.RaiseFibonacciLimit, 1, 1);
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private void PlaceFunctional(string id, int slotIndex, EffectKind kind, int amount, int durationTurns)
        {
            var card = (FunctionalCard)CreateCard(
                id,
                CardCategory.Functional,
                Properties((PropertyKey.DurationTurns, durationTurns)),
                new FakeEffectDefinition(kind, amount, null, EffectTrigger.EachTurn));
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(SlotType.Functional, slotIndex)));
            card.BeginActivation();
        }

        private static FakeEffectDefinition DamageEachTurn(int amount)
        {
            return new FakeEffectDefinition(
                EffectKind.Damage, amount, new FakeDamageType("damage_test"), EffectTrigger.EachTurn);
        }

        private static CardProperties Properties(params (PropertyKey, int)[] entries)
        {
            return new CardProperties(entries);
        }

        private CardInstance CreateCard(
            string id, CardCategory category, CardProperties properties, params IEffectDefinition[] effects)
        {
            return factory.Create(new FakeCardDefinition(id, category, properties, effects, mind.Type), mind);
        }

        private CardSlot GetSlot(SlotType type, int index)
        {
            return battle.Slots.Slots.Where(slot => slot.Type == type).ElementAt(index);
        }
    }
}