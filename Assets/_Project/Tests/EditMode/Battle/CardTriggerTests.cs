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
            battle.Enemies[0].GetHealth(CharacterType.Body).TakeDamage(10);
            battle.Enemies[0].GetHealth(CharacterType.Mind).TakeDamage(10);
            PlaceAttack("attack", soul, 0, 2, DamageEachTurn(10));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "attack triggered 0", "attack failed 1" }, log);
        }

        // Functional cards that change attack cards

        [Test]
        public void ResolveTurn_Modifier_TriggersJustBeforeEveryAttackCard()
        {
            PlaceAttack("left", soul, 0, 1, DamageEachTurn(1));
            PlaceAttack("right", soul, 1, 1, DamageEachTurn(1));
            PlaceFunctional("bonus", soul, 0, Modifier(EffectKind.AddDamage));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "bonus triggered 0", "left triggered 1", "bonus triggered 2", "right triggered 3" }, log);
        }

        [Test]
        public void ResolveTurn_ModifierOfSeveralAttacks_TriggersOncePerCard()
        {
            PlaceAttack("attack", soul, 0, 2, DamageEachTurn(1));
            PlaceFunctional("bonus", soul, 0, Modifier(EffectKind.AddDamage));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "bonus triggered 0", "attack triggered 1", "attack triggered 2" }, log);
        }

        [Test]
        public void ResolveTurn_AddAttacks_TriggersBeforeAllAttacks()
        {
            PlaceAttack("attack", soul, 0, 1, DamageEachTurn(1));
            PlaceFunctional("bonus", soul, 0, Modifier(EffectKind.AddAttacks));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "bonus triggered 0", "attack triggered 1", "attack triggered 2" }, log);
        }

        [Test]
        public void ResolveTurn_SeveralModifiers_TriggerFromLeftToRight()
        {
            PlaceAttack("attack", soul, 0, 1, DamageEachTurn(1));
            PlaceFunctional("second", soul, 1, Modifier(EffectKind.AddDamage));
            PlaceFunctional("first", soul, 0, Modifier(EffectKind.AddDamage));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "first triggered 0", "second triggered 1", "attack triggered 2" }, log);
        }

        [Test]
        public void ResolveTurn_ModifierOfItsOwner_TriggersOnlyBeforeCardsOfTheOwner()
        {
            PlaceAttack("soul_attack", soul, 0, 1, DamageEachTurn(1));
            PlaceAttack("body_attack", body, 1, 1, DamageEachTurn(1));
            PlaceFunctional("bonus", body, 0, Modifier(EffectKind.AddDamage, ModifierScope.OwnerAttackCards));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "soul_attack triggered 0", "bonus triggered 1", "body_attack triggered 2" }, log);
        }

        [Test]
        public void ResolveTurn_AddDamageWithoutDamageEffect_DoesNotTrigger()
        {
            soul.Health.TakeDamage(5);
            PlaceAttack("attack", soul, 0, 1, HealEachTurn(1));
            PlaceFunctional("bonus", soul, 0, Modifier(EffectKind.AddDamage));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "attack triggered 0" }, log);
        }

        [Test]
        public void ResolveTurn_ModifierWithOwnEffect_TriggersForBoth()
        {
            soul.Health.TakeDamage(5);
            PlaceAttack("attack", soul, 0, 1, DamageEachTurn(1));
            PlaceFunctional("both", soul, 0, HealEachTurn(1), Modifier(EffectKind.AddDamage));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "both triggered 0", "both triggered 1", "attack triggered 2" }, log);
        }

        [Test]
        public void ResolveTurn_InactiveModifier_DoesNotTrigger()
        {
            PlaceAttack("attack", soul, 0, 1, DamageEachTurn(1));
            PlaceInSlot(
                CreateFunctional("bonus", soul, 3, Modifier(EffectKind.AddDamage)), SlotType.Functional, 0);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "attack triggered 0" }, log);
        }

        [Test]
        public void ResolveTurn_ModifierInHand_DoesNotTrigger()
        {
            PlaceAttack("attack", soul, 0, 1, DamageEachTurn(1));
            battle.Hand.Add(CreateFunctional("bonus", soul, 3, Modifier(EffectKind.AddDamage)));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "attack triggered 0" }, log);
        }

        // Cards that raise nothing

        [Test]
        public void ResolveTurn_CardsWithoutEffectToRun_RaiseNothing()
        {
            soul.Health.TakeDamage(5);
            var onPlaced = new FakeEffectDefinition(EffectKind.Heal, 2, null, EffectTrigger.OnPlaced);
            PlaceFunctional("empty", soul, 0);
            PlaceFunctional("on_placed", soul, 1, onPlaced);

            // There is no attack card, so this card has nothing to change.
            PlaceFunctional("modifier", soul, 2, Modifier(EffectKind.AddDamage));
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

        // Adds 1 damage or 1 attack.
        private static FakeEffectDefinition Modifier(
            EffectKind kind, ModifierScope scope = ModifierScope.AllAttackCards)
        {
            return new FakeEffectDefinition(kind, 1, null, EffectTrigger.EachTurn, scope: scope);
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