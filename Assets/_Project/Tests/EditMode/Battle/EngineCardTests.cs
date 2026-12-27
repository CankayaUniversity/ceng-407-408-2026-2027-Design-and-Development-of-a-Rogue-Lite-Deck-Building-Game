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
    public class EngineCardTests
    {
        private const int EnemyHealth = 1000;
        private const int MaxGear = 6;

        private Character body;
        private CardFactory factory;
        private BattleSystem battle;

        // One line for every event, in the order in which the events came.
        private List<string> log;

        // Every attack deals 1 damage, so this is also the number of attacks.
                private int DamageTaken => EnemyHealth - battle.Enemies[0].GetHealth(body.Type).Current;

        // One enemy that never acts.
        [SetUp]
        public void SetUp()
        {
            var soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", EnemyHealth)),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();

            log = new List<string>();
            battle.Events.CardTriggered += (card, order) => log.Add($"{card.Definition.Id} triggered {order}");
            battle.Events.CardTriggerFailed += (card, order) => log.Add($"{card.Definition.Id} failed {order}");
        }

        // Which cards have an engine

        [Test]
        public void Create_AttackCardWithMaxGear_StartsInGearOne()
        {
            BaseCard card = CreateEngine();

            Assert.AreEqual(1, card.Engine.Gear);
            Assert.AreEqual(MaxGear, card.Engine.MaxGear);
        }

        [Test]
        public void Create_AttackCardWithoutMaxGear_HasNoEngine()
        {
            var card = (BaseCard)CreateCard(
                "attack", CardCategory.Attack, Properties((PropertyKey.AttacksPerTurn, 1)));

            Assert.IsNull(card.Engine);
        }

        [Test]
        public void Create_DefenseCardWithMaxGear_HasNoEngine()
        {
            var card = (BaseCard)CreateCard(
                "defense", CardCategory.Defense, Properties((PropertyKey.MaxGear, MaxGear)));

            Assert.IsNull(card.Engine);
        }

        [Test]
        public void Create_MaxGearBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateCard(
                "engine", CardCategory.Attack, Properties((PropertyKey.MaxGear, 0))));
        }

        // Attacks per gear

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void ResolveTurn_Engine_AttacksAsOftenAsItsGear(int gear)
        {
            PlaceInSlot(CreateEngine(gear), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.AreEqual(gear, DamageTaken);
        }

        [Test]
        public void ResolveTurn_AddAttacks_AreAddedToTheGear()
        {
            PlaceInSlot(CreateEngine(2), SlotType.Attack, 0);
            PlaceFunctional("bonus", 0, EffectKind.AddAttacks, 1);

            battle.ResolveTurn();

            Assert.AreEqual(3, DamageTaken);
        }

        // Shifting

        [Test]
        public void ResolveTurn_GearUp_ChangesAttacksOfTheSameTurn()
        {
            PlaceInSlot(CreateEngine(1), SlotType.Attack, 0);
            PlaceFunctional("gear_up", 0, EffectKind.ShiftGear, 1);

            battle.ResolveTurn();

            Assert.AreEqual(2, DamageTaken);
        }

        [Test]
        public void ResolveTurn_GearDown_ChangesAttacksOfTheSameTurn()
        {
            PlaceInSlot(CreateEngine(3), SlotType.Attack, 0);
            PlaceFunctional("gear_down", 0, EffectKind.ShiftGear, -1);

            battle.ResolveTurn();

            Assert.AreEqual(2, DamageTaken);
        }

        [Test]
        public void ResolveTurn_GearUpHasLeftTheSlot_GearStays()
        {
            BaseCard card = CreateEngine(1);
            PlaceInSlot(card, SlotType.Attack, 0);
            PlaceFunctional("gear_up", 0, EffectKind.ShiftGear, 1);

            battle.ResolveTurn();
            battle.ResolveTurn();

            Assert.AreEqual(2, card.Engine.Gear);
            Assert.AreEqual(4, DamageTaken);
        }

        [Test]
        public void ResolveTurn_GearUp_TriggersBeforeTheEngine()
        {
            PlaceInSlot(CreateEngine(1), SlotType.Attack, 0);
            PlaceFunctional("gear_up", 0, EffectKind.ShiftGear, 1);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "gear_up triggered 0", "engine triggered 1", "engine triggered 2" }, log);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void ResolveTurn_ShiftWithoutEngine_ChangesNothingAndIsDiscarded(int amount)
        {
            CardInstance attack = CreateCard(
                "attack", CardCategory.Attack, Properties((PropertyKey.AttacksPerTurn, 1)), DamageEachTurn());
            PlaceInSlot(attack, SlotType.Attack, 0);
            PlaceFunctional("shift", 0, EffectKind.ShiftGear, amount);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "shift failed 0", "attack triggered 1" }, log);
            Assert.AreEqual(1, DamageTaken);
            Assert.AreEqual(1, battle.DiscardPile.Count);
        }

        [Test]
        public void ResolveTurn_EngineInHand_IsNotShifted()
        {
            BaseCard card = CreateEngine(1);
            battle.Hand.Add(card);
            PlaceFunctional("gear_up", 0, EffectKind.ShiftGear, 1);

            battle.ResolveTurn();

            Assert.AreEqual(1, card.Engine.Gear);
        }

        [Test]
        public void ResolveTurn_TwoEngines_OnlyTheLeftOneIsShifted()
        {
            // The right card is placed first, so placement order cannot pass this test.
            BaseCard right = CreateEngine(1);
            BaseCard left = CreateEngine(1);
            PlaceInSlot(right, SlotType.Attack, 1);
            PlaceInSlot(left, SlotType.Attack, 0);
            PlaceFunctional("gear_up", 0, EffectKind.ShiftGear, 1);

            battle.ResolveTurn();

            Assert.AreEqual(2, left.Engine.Gear);
            Assert.AreEqual(1, right.Engine.Gear);
        }

        [TestCase(6, 1)]
        [TestCase(1, -1)]
        public void Shift_BeyondTheLimit_ChangesNothing(int gear, int amount)
        {
            EngineState engine = CreateEngine(gear).Engine;

            Assert.IsFalse(engine.Shift(amount));
            Assert.AreEqual(gear, engine.Gear);
        }

        // Back to the hand

        [Test]
        public void Remove_Engine_IsInGearOneWhenCardRemovedIsRaised()
        {
            PauseBattle();
            BaseCard card = CreateEngine(3);
            PlaceInSlot(card, SlotType.Attack, 0);
            int seenGear = 0;
            battle.Events.CardRemoved += _ => seenGear = card.Engine.Gear;

            Assert.IsTrue(battle.Request(new RemoveCardCommand(GetSlot(SlotType.Attack, 0))).Accepted);

            Assert.AreEqual(1, seenGear);
        }

        [Test]
        public void Remove_EnginePlacedAgain_AttacksOnce()
        {
            PauseBattle();
            BaseCard card = CreateEngine(3);
            CardSlot slot = GetSlot(SlotType.Attack, 0);
            PlaceInSlot(card, SlotType.Attack, 0);

            Assert.IsTrue(battle.Request(new RemoveCardCommand(slot)).Accepted);
            Assert.IsTrue(battle.Request(new PlaceCardCommand(card, body, slot)).Accepted);
            battle.Resume();
            battle.ResolveTurn();

            Assert.AreEqual(1, DamageTaken);
        }

        // Helpers. Every card belongs to the body, because the owner does not matter here.

        // While the battle waits between turns, a command is applied at once.
        private void PauseBattle()
        {
            battle.RequestPause();
            battle.ResolveTurn();
        }

        // AttacksPerTurn is not 1, so a test fails if the attacks are read from it.
        private BaseCard CreateEngine(int gear = 1)
        {
            var card = (BaseCard)CreateCard(
                "engine",
                CardCategory.Attack,
                Properties((PropertyKey.AttacksPerTurn, 9), (PropertyKey.MaxGear, MaxGear)),
                DamageEachTurn());
            card.Engine.Shift(gear - 1);
            return card;
        }

        private void PlaceFunctional(string id, int slotIndex, EffectKind kind, int amount)
        {
            var card = (FunctionalCard)CreateCard(
                id,
                CardCategory.Functional,
                Properties((PropertyKey.DurationTurns, 1)),
                new FakeEffectDefinition(kind, amount, null, EffectTrigger.EachTurn));
            PlaceInSlot(card, SlotType.Functional, slotIndex);
            card.BeginActivation();
        }

        private static FakeEffectDefinition DamageEachTurn()
        {
            return new FakeEffectDefinition(
                EffectKind.Damage, 1, new FakeDamageType("damage_test"), EffectTrigger.EachTurn);
        }

        private static CardProperties Properties(params (PropertyKey, int)[] entries)
        {
            return new CardProperties(entries);
        }

        private CardInstance CreateCard(
            string id, CardCategory category, CardProperties properties, params IEffectDefinition[] effects)
        {
            return factory.Create(new FakeCardDefinition(id, category, properties, effects, body.Type), body);
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private void PlaceInSlot(CardInstance card, SlotType type, int slotIndex)
        {
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(type, slotIndex)));
        }

        private CardSlot GetSlot(SlotType type, int index)
        {
            return battle.Slots.Slots.Where(slot => slot.Type == type).ElementAt(index);
        }
    }
}