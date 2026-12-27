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
    public class EngineStallTests
    {
        private const int MaxGear = 6;

        private Character body;
        private CardFactory factory;
        private BattleSystem battle;

        // One enemy that never acts and has enough health for every turn of a test.
        [SetUp]
        public void SetUp()
        {
            var soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 1000)),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();
        }

        // Stall

        [TestCase(5)]
        [TestCase(6)]
        public void ResolveTurn_FourthTurnInHighGear_StallsForThreeTurnsAndStartsInGearOne(int gear)
        {
            PlaceEngine(gear);

            CollectionAssert.AreEqual(new[] { gear, gear, gear, 0, 0, 0, 1, 1 }, ResolveTurns(8));
        }

        [Test]
        public void ResolveTurn_GearFour_NeverStalls()
        {
            PlaceEngine(4);

            CollectionAssert.AreEqual(new[] { 4, 4, 4, 4, 4 }, ResolveTurns(5));
        }

        [Test]
        public void ResolveTurn_EngineStalls_StateCanBeRead()
        {
            BaseCard card = PlaceEngine(5);
            ResolveTurns(3);
            Assert.IsFalse(card.Engine.IsStalled);

            ResolveTurns(1);

            Assert.IsTrue(card.Engine.IsStalled);
            Assert.AreEqual(1, card.Engine.Gear);
            Assert.AreEqual(2, card.Engine.StallTurnsLeft);
        }

        [Test]
        public void ResolveTurn_StalledWithAddAttacks_NeitherAttacksNorTriggers()
        {
            PlaceEngine(5);
            ResolveTurns(3);
            PlaceFunctional(EffectKind.AddAttacks, 1, 3);
            int triggered = 0;
            battle.Events.CardTriggered += (card, order) => triggered++;

            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, ResolveTurns(3));
            Assert.AreEqual(0, triggered);
        }

        // The count of turns in the two highest gears

        [Test]
        public void ResolveTurn_ReachesGearFive_CountStartsThere()
        {
            PlaceEngine(4);
            ResolveTurns(2);
            PlaceShift(1);

            CollectionAssert.AreEqual(new[] { 5, 5, 5, 0 }, ResolveTurns(4));
        }

        [Test]
        public void ResolveTurn_FiveToSix_CountStartsAgain()
        {
            PlaceEngine(5);
            ResolveTurns(2);
            PlaceShift(1);

            CollectionAssert.AreEqual(new[] { 6, 6, 6, 0 }, ResolveTurns(4));
        }

        [Test]
        public void ResolveTurn_FiveToSixInFourthTurn_DoesNotStall()
        {
            PlaceEngine(5);
            ResolveTurns(3);
            PlaceShift(1);

            CollectionAssert.AreEqual(new[] { 6, 6, 6, 0 }, ResolveTurns(4));
        }

        [Test]
        public void ResolveTurn_SixToFive_CountGoesOn()
        {
            PlaceEngine(6);
            ResolveTurns(2);
            PlaceShift(-1);

            CollectionAssert.AreEqual(new[] { 5, 0 }, ResolveTurns(2));
        }

        [Test]
        public void ResolveTurn_SixToFiveInFourthTurn_Stalls()
        {
            PlaceEngine(6);
            ResolveTurns(3);
            PlaceShift(-1);

            CollectionAssert.AreEqual(new[] { 0 }, ResolveTurns(1));
        }

        [Test]
        public void ResolveTurn_DownToFourAndUpAgain_CountStartsAgain()
        {
            PlaceEngine(5);
            ResolveTurns(3);

            PlaceShift(-1);
            CollectionAssert.AreEqual(new[] { 4 }, ResolveTurns(1));

            PlaceShift(1);
            CollectionAssert.AreEqual(new[] { 5, 5, 5, 0 }, ResolveTurns(4));
        }

        // Shifting a stalled Engine

        [Test]
        public void Place_GearUpWhileStalled_IsNotUsable()
        {
            PlaceEngine(5);
            ResolveTurns(4);

            Assert.AreEqual(RejectReason.CardNotUsable, RequestGearUp().Reason);
        }

        [Test]
        public void Place_GearUpAfterTheStall_ShiftsInTheNextTurn()
        {
            PlaceEngine(5);
            ResolveTurns(6);

            Assert.IsTrue(RequestGearUp().Accepted);
            CollectionAssert.AreEqual(new[] { 2 }, ResolveTurns(1));
        }

        [Test]
        public void Shift_WhileStalled_ChangesNothing()
        {
            BaseCard card = PlaceEngine(5);
            ResolveTurns(4);

            Assert.IsFalse(card.Engine.Shift(1));
            Assert.AreEqual(1, card.Engine.Gear);
        }

        // A stall is not skipped by taking the card out

        [Test]
        public void Remove_StalledEnginePlacedAgain_StallGoesOn()
        {
            BaseCard card = PlaceEngine(5);
            ResolveTurns(3);
            battle.RequestPause();
            ResolveTurns(1);

            // The battle waits between turns, so both commands are applied at once.
            RemoveEngine();
            RequestEngine(card);
            battle.Resume();

            CollectionAssert.AreEqual(new[] { 0, 0, 1 }, ResolveTurns(3));
        }

        [Test]
        public void Remove_StalledEngineStaysInHand_StallEndsThere()
        {
            BaseCard card = PlaceEngine(5);
            ResolveTurns(4);
            RemoveEngine();

            ResolveTurns(2);
            Assert.IsTrue(battle.Hand.Contains(card));
            Assert.IsFalse(card.Engine.IsStalled);

            RequestEngine(card);
            CollectionAssert.AreEqual(new[] { 1 }, ResolveTurns(1));
        }

        // Helpers. Every card belongs to the body, because the owner does not matter here.

        // Resolves the turns and returns how often the enemy was hit in each. Every hit deals 1 damage.
        // Resolves the turns and returns how often the enemy was hit in each. Every hit deals 1 damage.
        private int[] ResolveTurns(int count)
        {
            // A card hits the bar with the type of its owner.
            Health enemyHealth = battle.Enemies[0].GetHealth(body.Type);
            var attacks = new int[count];
            for (int i = 0; i < count; i++)
            {
                int healthBefore = enemyHealth.Current;
                battle.ResolveTurn();
                attacks[i] = healthBefore - enemyHealth.Current;
            }

            return attacks;
        }

        private BaseCard PlaceEngine(int gear)
        {
            var properties = new CardProperties(new[]
            {
                (PropertyKey.AttacksPerTurn, 1),
                (PropertyKey.MaxGear, MaxGear)
            });
            var damage = new FakeEffectDefinition(
                EffectKind.Damage, 1, new FakeDamageType("damage_test"), EffectTrigger.EachTurn);
            var card = (BaseCard)CreateCard("engine", CardCategory.Attack, properties, damage);
            card.Engine.Shift(gear - 1);
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(SlotType.Attack)));
            return card;
        }

        // Works in the next turn only.
        private void PlaceShift(int amount)
        {
            PlaceFunctional(EffectKind.ShiftGear, amount, 1);
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private void PlaceFunctional(EffectKind kind, int amount, int durationTurns)
        {
            FunctionalCard card = CreateFunctional(kind, amount, durationTurns);
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(SlotType.Functional)));
            card.BeginActivation();
        }

        private CommandResult RequestGearUp()
        {
            FunctionalCard card = CreateFunctional(EffectKind.ShiftGear, 1, 1);
            battle.Hand.Add(card);
            return battle.Request(new PlaceCardCommand(card, body, GetSlot(SlotType.Functional)));
        }

        private void RequestEngine(BaseCard card)
        {
            Assert.IsTrue(battle.Request(new PlaceCardCommand(card, body, GetSlot(SlotType.Attack))).Accepted);
        }

        private void RemoveEngine()
        {
            Assert.IsTrue(battle.Request(new RemoveCardCommand(GetSlot(SlotType.Attack))).Accepted);
        }

        private FunctionalCard CreateFunctional(EffectKind kind, int amount, int durationTurns)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, durationTurns) });
            var effect = new FakeEffectDefinition(kind, amount, null, EffectTrigger.EachTurn);
            return (FunctionalCard)CreateCard("functional", CardCategory.Functional, properties, effect);
        }

        private CardInstance CreateCard(
            string id, CardCategory category, CardProperties properties, params IEffectDefinition[] effects)
        {
            return factory.Create(new FakeCardDefinition(id, category, properties, effects, body.Type), body);
        }

        // The first slot of the type.
        private CardSlot GetSlot(SlotType type)
        {
            return battle.Slots.Slots.First(slot => slot.Type == type);
        }
    }
}