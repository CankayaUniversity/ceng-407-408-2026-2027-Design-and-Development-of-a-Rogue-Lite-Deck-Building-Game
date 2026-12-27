using System;
using System.Collections.Generic;
using System.Linq;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Effects;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    // Effects that are never run on their own, and attack cards that never attack.
    public class PassiveCardTests
    {
        private static readonly EffectKind[] PassiveKinds =
        {
            EffectKind.AddDamage,
            EffectKind.AddAttacks,
            EffectKind.Armor,
            EffectKind.NazarDamage,
            EffectKind.NazarArmor,
            EffectKind.AimCarrier,
            EffectKind.AimSoul,
            EffectKind.AimBody,
            EffectKind.AimMind,
            EffectKind.MindGuard,
            EffectKind.GuardSoul,
            EffectKind.GuardBody,
            EffectKind.EvenSlotsArmor
        };

        private Character soul;
        private CardFactory factory;
        private BattleSystem battle;

        // One line for every event, in the order in which the events came.
        private List<string> log;

        // One enemy with 10 health that never acts.
        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            var body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);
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
        }

        // Passive kinds

        [Test]
        public void IsPassive_EveryKind_IsTrueOnlyForPassiveKinds()
        {
            EffectKind[] found = Enum.GetValues(typeof(EffectKind))
                .Cast<EffectKind>()
                .Where(kind => EffectResolver.IsPassive(kind))
                .ToArray();

            CollectionAssert.AreEquivalent(PassiveKinds, found);
        }

        [TestCaseSource(nameof(PassiveKinds))]
        public void ResolveTurn_PassiveKindOnFunctionalCard_IsNotRun(EffectKind kind)
        {
            PlaceFunctional("passive", 0, EachTurn(kind, 2));

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
            Assert.AreEqual(10, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [TestCaseSource(nameof(PassiveKinds))]
        public void ResolveTurn_PassiveKindOnAttackCard_RunsOnlyTheOtherEffect(EffectKind kind)
        {
            PlaceAttack("attack", 0, 1, EachTurn(kind, 2), DamageEachTurn(3));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "attack triggered 0" }, log);
            Assert.AreEqual(7, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_AddAttacksForCardWithOnlyPassiveEffect_DoesNotTrigger()
        {
            PlaceAttack("attack", 0, 1, EachTurn(EffectKind.AimCarrier, 1));
            PlaceFunctional("bonus", 0, EachTurn(EffectKind.AddAttacks, 1));

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
        }

        // Attack cards with 0 attacks

        [Test]
        public void ResolveTurn_ZeroAttacks_NeverAttacks()
        {
            PlaceAttack("zero", 0, 0, DamageEachTurn(3));

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
            Assert.AreEqual(10, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_ZeroAttacksWithAddAttacks_NeitherAttacksNorTriggers()
        {
            PlaceAttack("zero", 0, 0, DamageEachTurn(3));
            PlaceFunctional("bonus", 0, EachTurn(EffectKind.AddAttacks, 1));

            battle.ResolveTurn();

            CollectionAssert.IsEmpty(log);
            Assert.AreEqual(10, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_ZeroAttacksNextToOtherCard_AddAttacksChangesOnlyTheOther()
        {
            PlaceAttack("zero", 0, 0, DamageEachTurn(3));
            PlaceAttack("other", 1, 1, DamageEachTurn(1));
            PlaceFunctional("bonus", 0, EachTurn(EffectKind.AddAttacks, 1));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "bonus triggered 0", "other triggered 1", "other triggered 2" }, log);
            Assert.AreEqual(8, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        // Helpers. Every card belongs to the soul, because the owner does not matter here.

        private static FakeEffectDefinition EachTurn(EffectKind kind, int amount)
        {
            return new FakeEffectDefinition(kind, amount, null, EffectTrigger.EachTurn);
        }

        private static FakeEffectDefinition DamageEachTurn(int amount)
        {
            return new FakeEffectDefinition(
                EffectKind.Damage, amount, new FakeDamageType("damage_test"), EffectTrigger.EachTurn);
        }

        private void PlaceFunctional(string id, int slotIndex, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, 3) });
            var card = (FunctionalCard)CreateCard(id, CardCategory.Functional, properties, effects);
            PlaceInSlot(card, SlotType.Functional, slotIndex);
            card.BeginActivation();
        }

        private void PlaceAttack(
            string id, int slotIndex, int attacksPerTurn, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, attacksPerTurn) });
            PlaceInSlot(CreateCard(id, CardCategory.Attack, properties, effects), SlotType.Attack, slotIndex);
        }

        private CardInstance CreateCard(
            string id, CardCategory category, CardProperties properties, IEffectDefinition[] effects)
        {
            return factory.Create(new FakeCardDefinition(id, category, properties, effects, soul.Type), soul);
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private void PlaceInSlot(CardInstance card, SlotType type, int slotIndex)
        {
            CardSlot slot = battle.Slots.Slots.Where(item => item.Type == type).ElementAt(slotIndex);
            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
        }
    }
}