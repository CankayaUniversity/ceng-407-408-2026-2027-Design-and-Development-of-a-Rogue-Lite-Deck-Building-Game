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
    public class DefenseTriggerTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private CardFactory factory;
        private IDamageType physical;
        private IDamageType magical;
        private BattleSystem battle;

        // One line for every event, in the order in which the events came.
        private List<string> log;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 100);
            body = new Character(CharacterType.Body, 100);
            mind = new Character(CharacterType.Mind, 100);
            factory = new CardFactory();
            physical = new FakeDamageType("damage_physical");
            magical = new FakeDamageType("damage_magical");
        }

        [Test]
        public void ResolveTurn_ArmorReducesHit_Triggers()
        {
            StartBattle(1, Hit(30));
            PlaceDefense("armor", soul, 0, 50, physical);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "armor triggered 0" }, log);
        }

        [Test]
        public void ResolveTurn_TwoCardsReduceHit_TriggerFromLeftToRight()
        {
            StartBattle(1, Hit(30));

            // The right card is placed first, so placement order cannot pass this test.
            PlaceDefense("right", soul, 1, 50, physical);
            PlaceDefense("left", soul, 0, 50, physical);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "left triggered 0", "right triggered 1" }, log);
        }

        [Test]
        public void ResolveTurn_ActionWithTwoHits_TriggersForEveryHit()
        {
            StartBattle(1, Hit(30), Hit(20));
            PlaceDefense("armor", soul, 0, 50, physical);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "armor triggered 0", "armor triggered 1" }, log);
        }

        [Test]
        public void ResolveTurn_AttackAndDefense_DefenseTriggersAfterAttack()
        {
            StartBattle(1, Hit(30));
            PlaceDefense("armor", soul, 0, 50, physical);
            PlaceAttack("attack", soul);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "attack triggered 0", "armor triggered 1" }, log);
        }

        [Test]
        public void ResolveTurn_ArmorLostInRounding_Fails()
        {
            // 3 damage with 10 armor is 2.7, which is rounded back to 3.
            StartBattle(1, Hit(3));
            PlaceDefense("armor", soul, 0, 10, physical);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "armor failed 0" }, log);
        }

        [Test]
        public void ResolveTurn_OtherDamageType_RaisesNothing()
        {
            StartBattle(1, Hit(30));
            PlaceDefense("armor", soul, 0, 50, magical);

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_ArmorOfOtherCharacter_RaisesNothing()
        {
            StartBattle(1, Hit(30));
            PlaceDefense("armor", body, 0, 50, physical);

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_DefenseCardInHand_RaisesNothing()
        {
            StartBattle(1, Hit(30));
            battle.Hand.Add(CreateDefense("armor", soul, 50, physical));

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_EnemyDoesNotActYet_RaisesNothing()
        {
            StartBattle(2, Hit(30));
            PlaceDefense("armor", soul, 0, 50, physical);

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
        }

        // Helpers

        // One enemy that always hits the soul with physical damage.
        private void StartBattle(int countdownTurns, params IEffectDefinition[] effects)
        {
            var action = new EnemyAction(effects, countdownTurns, CharacterType.Soul);
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition(
                    "encounter_test", new FakeEnemyDefinition("enemy_test", 100, action)),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();

            log = new List<string>();
            battle.Events.CardTriggered += (card, order) => log.Add($"{card.Definition.Id} triggered {order}");
            battle.Events.CardTriggerFailed += (card, order) => log.Add($"{card.Definition.Id} failed {order}");
        }

        private IEffectDefinition Hit(int amount)
        {
            return new FakeEffectDefinition(EffectKind.Damage, amount, physical, EffectTrigger.EachTurn);
        }

        private CardInstance CreateDefense(string id, Character owner, int armor, IDamageType damageType)
        {
            var properties = new CardProperties(new (PropertyKey, int)[0]);
            var effects = new IEffectDefinition[] { new FakeEffectDefinition(EffectKind.Armor, armor, damageType) };
            return factory.Create(
                new FakeCardDefinition(id, CardCategory.Defense, properties, effects, owner.Type), owner);
        }

        private void PlaceDefense(string id, Character owner, int slotIndex, int armor, IDamageType damageType)
        {
            PlaceInSlot(CreateDefense(id, owner, armor, damageType), SlotType.Defense, slotIndex);
        }

        private void PlaceAttack(string id, Character owner)
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, 1) });
            var effects = new[] { Hit(1) };
            PlaceInSlot(
                factory.Create(
                    new FakeCardDefinition(id, CardCategory.Attack, properties, effects, owner.Type), owner),
                SlotType.Attack, 0);
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private void PlaceInSlot(CardInstance card, SlotType type, int slotIndex)
        {
            CardSlot slot = battle.Slots.Slots.Where(item => item.Type == type).ElementAt(slotIndex);
            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
        }
    }
}