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
    public class CardTriggerTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private CardFactory factory;
        private BattleSystem battle;

        // One line for every event, in the order in which the events came.
        private List<string> log;

        // One enemy with 10 health that never acts.
        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 10)),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();

            log = new List<string>();
            battle.Events.CardTriggered += (card, order) => log.Add($"{card.Definition.Id} triggered {order}");
            battle.Events.CardTriggerFailed += (card, order) => log.Add($"{card.Definition.Id} failed {order}");
            battle.Events.CardRemoved += card => log.Add($"{card.Definition.Id} removed");
        }

        // Functional cards

        [Test]
        public void ResolveTurn_HealOfHurtCharacter_Triggers()
        {
            soul.Health.TakeDamage(5);
            PlaceFunctional("heal", soul, 0, HealEachTurn(2));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "heal triggered 0" }, log);
        }

        [Test]
        public void ResolveTurn_HealOfFullHealth_Fails()
        {
            PlaceFunctional("heal", soul, 0, HealEachTurn(2));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "heal failed 0" }, log);
        }

        [Test]
        public void ResolveTurn_OneOfTwoEffectsWorks_TriggersOnce()
        {
            // The soul has full health, so only the damage changes something.
            PlaceFunctional("mixed", soul, 0, DamageEachTurn(1), HealEachTurn(2));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "mixed triggered 0" }, log);
        }

        [Test]
        public void ResolveTurn_FailedCardBetweenOthers_SharesTheNumbers()
        {
            soul.Health.TakeDamage(5);

            // Placed from right to left, so placement order cannot pass this test.
            PlaceFunctional("damage", mind, 2, DamageEachTurn(1));
            PlaceFunctional("heal_body", body, 1, HealEachTurn(2));
            PlaceFunctional("heal_soul", soul, 0, HealEachTurn(2));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "heal_soul triggered 0", "heal_body failed 1", "damage triggered 2" }, log);
        }

        [Test]
        public void ResolveTurn_CardExpires_TriggersBeforeItIsRemoved()
        {
            soul.Health.TakeDamage(5);
            PlaceFunctional("heal", soul, 0, 1, HealEachTurn(2));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "heal triggered 0", "heal removed" }, log);
        }

        // Attack cards

        [Test]
        public void ResolveTurn_AttackCards_TriggerAfterFunctionalCardsFromLeftToRight()
        {
            soul.Health.TakeDamage(5);
            PlaceAttack("right", body, 1, 1, DamageEachTurn(1));
            PlaceAttack("left", soul, 0, 1, DamageEachTurn(1));
            PlaceFunctional("heal", soul, 0, HealEachTurn(2));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "heal triggered 0", "left triggered 1", "right triggered 2" }, log);
        }

        [Test]
        public void ResolveTurn_SeveralAttacks_TriggersOncePerAttack()
        {
            PlaceAttack("attack", soul, 0, 3, DamageEachTurn(1));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "attack triggered 0", "attack triggered 1", "attack triggered 2" }, log);
        }

        [Test]
        public void ResolveTurn_AttackAfterLastEnemyFell_Fails()
        {
            PlaceAttack("attack", soul, 0, 2, DamageEachTurn(10));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "attack triggered 0", "attack failed 1" }, log);
        }

        // Cards that raise nothing

        [Test]
        public void ResolveTurn_CardsWithoutEffectToRun_RaiseNothing()
        {
            soul.Health.TakeDamage(5);
            var onPlaced = new FakeEffectDefinition(EffectKind.Heal, 2, null, EffectTrigger.OnPlaced);
            var modifier = new FakeEffectDefinition(EffectKind.AddDamage, 2, null, EffectTrigger.EachTurn);
            PlaceFunctional("empty", soul, 0);
            PlaceFunctional("on_placed", soul, 1, onPlaced);
            PlaceFunctional("modifier", soul, 2, modifier);
            PlaceInSlot(CreateCard("defense", CardCategory.Defense, soul, CreateNoProperties()), SlotType.Defense, 0);

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_CardInHand_RaisesNothing()
        {
            soul.Health.TakeDamage(5);
            battle.Hand.Add(CreateFunctional("heal", soul, 3, HealEachTurn(2)));

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
        }

        // Numbers

        [Test]
        public void ResolveTurn_SecondTurn_NumbersStartAtZeroAgain()
        {
            PlaceAttack("attack", soul, 0, 2, DamageEachTurn(1));

            battle.ResolveTurn();
            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[]
                {
                    "attack triggered 0", "attack triggered 1",
                    "attack triggered 0", "attack triggered 1"
                },
                log);
        }

        // Helpers

        private static FakeEffectDefinition DamageEachTurn(int amount)
        {
            return new FakeEffectDefinition(
                EffectKind.Damage, amount, new FakeDamageType("damage_test"), EffectTrigger.EachTurn);
        }

        private static FakeEffectDefinition HealEachTurn(int amount)
        {
            return new FakeEffectDefinition(EffectKind.Heal, amount, null, EffectTrigger.EachTurn);
        }

        private static CardProperties CreateNoProperties()
        {
            return new CardProperties(new (PropertyKey, int)[0]);
        }

        private CardInstance CreateCard(
            string id, CardCategory category, Character owner,
            CardProperties properties, params IEffectDefinition[] effects)
        {
            return factory.Create(new FakeCardDefinition(id, category, properties, effects, owner.Type), owner);
        }

        private FunctionalCard CreateFunctional(
            string id, Character owner, int durationTurns, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, durationTurns) });
            return (FunctionalCard)CreateCard(id, CardCategory.Functional, owner, properties, effects);
        }

        // For tests that do not depend on the duration: long enough for every turn of a test.
        private void PlaceFunctional(string id, Character owner, int slotIndex, params IEffectDefinition[] effects)
        {
            PlaceFunctional(id, owner, slotIndex, 3, effects);
        }

        private void PlaceFunctional(
            string id, Character owner, int slotIndex, int durationTurns, params IEffectDefinition[] effects)
        {
            FunctionalCard card = CreateFunctional(id, owner, durationTurns, effects);
            PlaceInSlot(card, SlotType.Functional, slotIndex);
            card.BeginActivation();
        }

        private void PlaceAttack(
            string id, Character owner, int slotIndex, int attacksPerTurn, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, attacksPerTurn) });
            PlaceInSlot(CreateCard(id, CardCategory.Attack, owner, properties, effects), SlotType.Attack, slotIndex);
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private void PlaceInSlot(CardInstance card, SlotType type, int slotIndex)
        {
            CardSlot slot = battle.Slots.Slots.Where(item => item.Type == type).ElementAt(slotIndex);
            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
        }
    }
}