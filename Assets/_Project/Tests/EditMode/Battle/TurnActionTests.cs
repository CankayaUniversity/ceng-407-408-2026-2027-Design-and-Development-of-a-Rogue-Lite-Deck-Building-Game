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
    public class TurnActionTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private CardFactory factory;
        private BattleSystem battle;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition(
                    "encounter_test",
                    new FakeEnemyDefinition("enemy_first", 10),
                    new FakeEnemyDefinition("enemy_second", 10)),
                new SeededRandom(1), 3, 3, 3, 2, 2, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();
        }

        // Functional cards

        [Test]
        public void ResolveTurn_FunctionalHealCard_HealsItsOwner()
        {
            soul.Health.TakeDamage(5);
            body.Health.TakeDamage(5);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
            Assert.AreEqual(5, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_FunctionalDamageCard_DamagesFirstEnemy()
        {
            PlaceActive(CreateFunctionalCard(soul, DamageEachTurn(3)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(7, battle.Enemies[0].Health.Current);
            Assert.AreEqual(10, battle.Enemies[1].Health.Current);
        }

        [Test]
        public void ResolveTurn_FunctionalCards_ActFromLeftToRight()
        {
            soul.Health.TakeDamage(5);

            // The right card is placed first, so placement order cannot pass this test.
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2)), 1);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(1)), 0);
            var seenHealth = new List<int>();
            soul.Health.Changed += health => seenHealth.Add(health.Current);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { 6, 8 }, seenHealth);
        }

        [Test]
        public void ResolveTurn_FunctionalCardWithTwoEffects_RunsBoth()
        {
            soul.Health.TakeDamage(5);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2), DamageEachTurn(3)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
            Assert.AreEqual(7, battle.Enemies[0].Health.Current);
        }

        [TestCase(EffectKind.AddDamage)]
        [TestCase(EffectKind.AddAttacks)]
        public void ResolveTurn_FunctionalModifierEffect_IsNotRun(EffectKind kind)
        {
            var modifier = new FakeEffectDefinition(kind, 2, null, EffectTrigger.EachTurn);
            PlaceActive(CreateFunctionalCard(soul, modifier), 0);

            Assert.DoesNotThrow(() => battle.ResolveTurn());
        }

        [Test]
        public void ResolveTurn_OnPlacedEffect_IsNotRun()
        {
            soul.Health.TakeDamage(5);
            var onPlaced = new FakeEffectDefinition(EffectKind.Heal, 2, null, EffectTrigger.OnPlaced);
            PlaceActive(CreateFunctionalCard(soul, onPlaced), 0);

            battle.ResolveTurn();

            Assert.AreEqual(5, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_InactiveFunctionalCard_DoesNotAct()
        {
            soul.Health.TakeDamage(5);
            FunctionalCard card = CreateFunctionalCard(soul, HealEachTurn(2));
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(SlotType.Functional, 0)));

            battle.ResolveTurn();

            Assert.AreEqual(5, soul.Health.Current);
        }

        // Queued commands run before the cards

        [Test]
        public void ResolveTurn_FunctionalCardPlacedByQueuedCommand_ActsInSameTurn()
        {
            soul.Health.TakeDamage(5);
            FunctionalCard card = CreateFunctionalCard(soul, HealEachTurn(2));
            battle.Hand.Add(card);
            battle.Request(new PlaceCardCommand(card, soul, GetSlot(SlotType.Functional, 0)));

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_FunctionalCardRemovedByQueuedCommand_DoesNotAct()
        {
            soul.Health.TakeDamage(5);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2)), 0);
            battle.Request(new RemoveCardCommand(GetSlot(SlotType.Functional, 0)));

            battle.ResolveTurn();

            Assert.AreEqual(5, soul.Health.Current);
        }

        // Outcome

        [Test]
        public void ResolveTurn_LastEnemyFalls_BattleEndsAfterAllCardsActed()
        {
            battle.Enemies[1].Health.TakeDamage(10);
            soul.Health.TakeDamage(5);
            PlaceActive(CreateFunctionalCard(soul, DamageEachTurn(10)), 0);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2)), 1);
            int healthWhenEnded = 0;
            battle.Events.BattleEnded += _ => healthWhenEnded = soul.Health.Current;

            battle.ResolveTurn();

            Assert.AreEqual(7, healthWhenEnded);
        }

        // Helpers

        // The default trigger of FakeEffectDefinition is OnPlaced, so EachTurn is always given.
        private static FakeEffectDefinition DamageEachTurn(int amount)
        {
            return new FakeEffectDefinition(
                EffectKind.Damage, amount, new FakeDamageType("damage_test"), EffectTrigger.EachTurn);
        }

        private static FakeEffectDefinition HealEachTurn(int amount)
        {
            return new FakeEffectDefinition(EffectKind.Heal, amount, null, EffectTrigger.EachTurn);
        }

        private FunctionalCard CreateFunctionalCard(Character owner, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, 3) });
            var definition = new FakeCardDefinition(
                "card_functional", CardCategory.Functional, properties, effects, owner.Type);
            return (FunctionalCard)factory.Create(definition, owner);
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private void PlaceActive(FunctionalCard card, int slotIndex)
        {
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(SlotType.Functional, slotIndex)));
            card.BeginActivation();
        }

        private CardSlot GetSlot(SlotType type, int index)
        {
            return battle.Slots.Slots.Where(slot => slot.Type == type).ElementAt(index);
        }
    }
}