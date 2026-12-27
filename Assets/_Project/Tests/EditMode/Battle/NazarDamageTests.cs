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
    public class NazarDamageTests
    {
        private Character soul;
        private Character body;
        private BattleSystem battle;
        private CardFactory factory;
        private List<string> log;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 100);
            body = new Character(CharacterType.Body, 100);
            var mind = new Character(CharacterType.Mind, 100);

            factory = new CardFactory();

            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition(
                    "encounter_test",
                    new FakeEnemyDefinition("first", 100),
                    new FakeEnemyDefinition("second", 100)),
                new SeededRandom(1),
                3, 3, 3, 3, 3, 5,
                new CardInstance[0],
                new FunctionalCard[0]));

            battle.Start();

            log = new List<string>();

            battle.Events.CardTriggered += (card, order) =>
                log.Add($"{card.Definition.Id} triggered {order}");

            battle.Events.CardTriggerFailed += (card, order) =>
                log.Add($"{card.Definition.Id} failed {order}");
        }

        [Test]
        public void ResolveTurn_AddsDamageForExistingCharges()
        {
            battle.Enemies[0].Nazar.Add(3);

            PlaceJinx(soul, 2);
            PlaceAttack("attack", soul, 0, 1, 5);

            battle.ResolveTurn();

            Assert.AreEqual(89, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_OnlyFirstHitGetsBonus()
        {
            battle.Enemies[0].Nazar.Add(3);

            PlaceJinx(soul, 2);
            PlaceAttack("attack", soul, 0, 3, 5);

            battle.ResolveTurn();

            Assert.AreEqual(79, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_EachAttackCardGetsItsOwnBonus()
        {
            battle.Enemies[0].Nazar.Add(3);

            PlaceJinx(soul, 2);
            PlaceAttack("firstAttack", soul, 0, 1, 5);
            PlaceAttack("secondAttack", soul, 1, 1, 5);

            battle.ResolveTurn();

            Assert.AreEqual(78, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_OtherOwnerDoesNotReceiveBonus()
        {
            battle.Enemies[0].Nazar.Add(3);

            PlaceJinx(soul, 2);
            PlaceAttack("attack", body, 0, 1, 5);

            battle.ResolveTurn();

            Assert.AreEqual(95, battle.Enemies[0].GetHealth(CharacterType.Body).Current);

            CollectionAssert.AreEqual(
                new[] { "attack triggered 0" }, log);
        }

        [Test]
        public void ResolveTurn_ChargesAreNotConsumed()
        {
            battle.Enemies[0].Nazar.Add(4);

            PlaceJinx(soul, 3);
            PlaceAttack("attack", soul, 0, 1, 5);

            battle.ResolveTurn();

            Assert.AreEqual(4, battle.Enemies[0].Nazar.Count);
        }

        [Test]
        public void ResolveTurn_IncludesChargesAddedBySameHit()
        {
            battle.Enemies[0].Nazar.Add(2);

            PlaceJinx(soul, 2);
            PlaceAttack("attack", soul, 0, 1, 5, 3);

            battle.ResolveTurn();

            Assert.AreEqual(5, battle.Enemies[0].Nazar.Count);
            Assert.AreEqual(85, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_JinxTriggersBeforeAttack()
        {
            battle.Enemies[0].Nazar.Add(2);

            PlaceJinx(soul, 2);
            PlaceAttack("attack", soul, 0, 1, 5);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[]
                {
                    "jinx triggered 0",
                    "attack triggered 1"
                },
                log);
        }

        [Test]
        public void ResolveTurn_NoChargesReportsFailedTrigger()
        {
            PlaceJinx(soul, 2);
            PlaceAttack("attack", soul, 0, 1, 5);

            battle.ResolveTurn();

            Assert.AreEqual(95, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);

            CollectionAssert.AreEqual(
                new[]
                {
                    "jinx failed 0",
                    "attack triggered 1"
                },
                log);
        }

        [Test]
        public void ResolveTurn_NoAttackDoesNotTriggerJinx()
        {
            battle.Enemies[0].Nazar.Add(3);

            PlaceJinx(soul, 2);

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_BonusIsAvailableAgainNextTurn()
        {
            battle.Enemies[0].Nazar.Add(3);

            PlaceJinx(soul, 2);
            PlaceAttack("attack", soul, 0, 1, 5);

            battle.ResolveTurn();
            battle.ResolveTurn();

            Assert.AreEqual(78, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(3, battle.Enemies[0].Nazar.Count);
        }

        [Test]
        public void ResolveTurn_UsesChargesOfActualTarget()
        {
            battle.Enemies[0].Nazar.Add(2);
            battle.Enemies[1].Nazar.Add(7);

            PlaceJinx(soul, 2);
            PlaceAttack("attack", soul, 0, 1, 5);

            battle.ResolveTurn();

            Assert.AreEqual(91, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(100, battle.Enemies[1].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_NextAttackUsesNextLivingEnemyCharges()
        {
            battle.Enemies[0].Nazar.Add(2);
            battle.Enemies[1].Nazar.Add(7);

            PlaceJinx(soul, 2);
            PlaceAttack("firstAttack", soul, 0, 1, 100);
            PlaceAttack("secondAttack", soul, 1, 1, 5);

            battle.ResolveTurn();

            Assert.IsFalse(battle.Enemies[0].GetHealth(CharacterType.Soul).IsAlive);
            Assert.AreEqual(81, battle.Enemies[1].GetHealth(CharacterType.Soul).Current);
        }

        private void PlaceJinx(Character owner, int amount)
        {
            var properties = new CardProperties(
                new[] { (PropertyKey.DurationTurns, 3) });

            var effects = new IEffectDefinition[]
            {
                new FakeEffectDefinition(
                    EffectKind.NazarDamage,
                    amount,
                    null,
                    EffectTrigger.EachTurn)
            };

            var card = (FunctionalCard)factory.Create(
                new FakeCardDefinition(
                    "jinx",
                    CardCategory.Functional,
                    properties,
                    effects,
                    owner.Type),
                owner);

            PlaceInSlot(card, SlotType.Functional, 0);
            card.BeginActivation();
        }

        private void PlaceAttack(
            string id,
            Character owner,
            int slotIndex,
            int hits,
            int damage,
            int charges = 0)
        {
            var properties = new CardProperties(
                new[] { (PropertyKey.AttacksPerTurn, hits) });

            var effects = new List<IEffectDefinition>
            {
                new FakeEffectDefinition(
                    EffectKind.Damage,
                    damage,
                    new FakeDamageType("damage_test"),
                    EffectTrigger.EachTurn)
            };

            if (charges > 0)
            {
                effects.Add(new FakeEffectDefinition(
                    EffectKind.AddNazar,
                    charges,
                    null,
                    EffectTrigger.EachTurn));
            }

            var card = factory.Create(
                new FakeCardDefinition(
                    id,
                    CardCategory.Attack,
                    properties,
                    effects.ToArray(),
                    owner.Type),
                owner);

            PlaceInSlot(card, SlotType.Attack, slotIndex);
        }

        private void PlaceInSlot(
            CardInstance card,
            SlotType type,
            int slotIndex)
        {
            CardSlot slot = battle.Slots.Slots
                .Where(item => item.Type == type)
                .ElementAt(slotIndex);

            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
        }
    }
}
