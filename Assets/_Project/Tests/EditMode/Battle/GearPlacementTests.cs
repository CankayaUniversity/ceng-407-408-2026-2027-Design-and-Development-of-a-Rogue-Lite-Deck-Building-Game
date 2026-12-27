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
    public class GearPlacementTests
    {
        private const int MaxGear = 6;

        private Character body;
        private CardFactory factory;
        private BattleSystem battle;

        // The battle waits between turns, so an accepted command is applied at once.
        [SetUp]
        public void SetUp()
        {
            var soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 10)),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();
            battle.RequestPause();
            battle.ResolveTurn();
        }

        // Limits

        [TestCase(6, 1)]
        [TestCase(1, -1)]
        public void Place_ShiftBeyondTheLimit_IsNotUsable(int gear, int amount)
        {
            PlaceEngine(gear, 0);
            CardInstance card = AddShift(amount);

            CommandResult result = Place(card, 0);

            Assert.AreEqual(RejectReason.CardNotUsable, result.Reason);
            Assert.IsTrue(battle.Hand.Contains(card));
            Assert.IsTrue(GetSlot(SlotType.Functional, 0).IsEmpty);
        }

        [TestCase(1, 1)]
        [TestCase(5, 1)]
        [TestCase(2, -1)]
        [TestCase(6, -1)]
        public void Place_ShiftInsideTheLimits_IsAccepted(int gear, int amount)
        {
            PlaceEngine(gear, 0);

            Assert.IsTrue(Place(AddShift(amount), 0).Accepted);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void Place_ShiftWithoutEngine_IsAccepted(int amount)
        {
            Assert.IsTrue(Place(AddShift(amount), 0).Accepted);
        }

        [Test]
        public void Place_TwoEngines_OnlyTheLeftOneIsChecked()
        {
            PlaceEngine(6, 1);
            PlaceEngine(1, 0);

            Assert.IsTrue(Place(AddShift(1), 0).Accepted);
        }

        [Test]
        public void Place_OtherFunctionalCardInHighestGear_IsAccepted()
        {
            PlaceEngine(6, 0);

            Assert.IsTrue(Place(AddFunctional(EffectKind.AddDamage, 1), 0).Accepted);
        }

        // Conflict

        [TestCase(1, -1)]
        [TestCase(-1, 1)]
        public void Place_OppositeShiftInSlot_IsConflict(int placedAmount, int amount)
        {
            PlaceEngine(3, 0);
            Assert.IsTrue(Place(AddShift(placedAmount), 0).Accepted);
            CardInstance card = AddShift(amount);

            CommandResult result = Place(card, 1);

            Assert.AreEqual(RejectReason.CardConflict, result.Reason);
            Assert.IsTrue(battle.Hand.Contains(card));
            Assert.IsTrue(GetSlot(SlotType.Functional, 1).IsEmpty);
        }

        [Test]
        public void Place_OppositeShiftWithoutEngine_IsConflict()
        {
            Assert.IsTrue(Place(AddShift(1), 0).Accepted);

            Assert.AreEqual(RejectReason.CardConflict, Place(AddShift(-1), 1).Reason);
        }

        [Test]
        public void Place_SameShiftInSlot_IsAccepted()
        {
            PlaceEngine(3, 0);
            Assert.IsTrue(Place(AddShift(1), 0).Accepted);

            Assert.IsTrue(Place(AddShift(1), 1).Accepted);
        }

        [Test]
        public void Place_OppositeShiftWasRemoved_IsAccepted()
        {
            PlaceEngine(3, 0);
            Assert.IsTrue(Place(AddShift(1), 0).Accepted);
            Assert.IsTrue(battle.Request(new RemoveCardCommand(GetSlot(SlotType.Functional, 0))).Accepted);

            Assert.IsTrue(Place(AddShift(-1), 1).Accepted);
        }

        // Commands that wait for the turn boundary

        [Test]
        public void ResolveTurn_BothShiftsQueued_SecondIsRejectedAndStaysInHand()
        {
            BaseCard engine = PlaceEngine(3, 0);
            CardInstance gearUp = AddShift(1);
            CardInstance gearDown = AddShift(-1);
            RejectReason reason = RejectReason.None;
            battle.Events.CommandRejected += result => reason = result.Reason;
            battle.Resume();

            // Both slots are still empty, so both requests are accepted at first.
            Assert.IsTrue(Place(gearUp, 0).Accepted);
            Assert.IsTrue(Place(gearDown, 1).Accepted);
            battle.ResolveTurn();

            Assert.AreEqual(RejectReason.CardConflict, reason);
            Assert.IsTrue(battle.Hand.Contains(gearDown));
            Assert.AreEqual(4, engine.Engine.Gear);
        }

        [Test]
        public void ResolveTurn_EngineQueuedBeforeGearDown_GearDownIsNotUsable()
        {
            BaseCard engine = CreateEngine(1);
            battle.Hand.Add(engine);
            CardInstance gearDown = AddShift(-1);
            RejectReason reason = RejectReason.None;
            battle.Events.CommandRejected += result => reason = result.Reason;
            battle.Resume();

            Assert.IsTrue(battle.Request(
                new PlaceCardCommand(engine, body, GetSlot(SlotType.Attack, 0))).Accepted);
            Assert.IsTrue(Place(gearDown, 0).Accepted);
            battle.ResolveTurn();

            Assert.AreEqual(RejectReason.CardNotUsable, reason);
            Assert.IsTrue(battle.Hand.Contains(gearDown));
        }

        // Helpers. Every card belongs to the body, because the owner does not matter here.

        private CommandResult Place(CardInstance card, int slotIndex)
        {
            return battle.Request(new PlaceCardCommand(card, body, GetSlot(SlotType.Functional, slotIndex)));
        }

        private BaseCard PlaceEngine(int gear, int slotIndex)
        {
            BaseCard card = CreateEngine(gear);
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(SlotType.Attack, slotIndex)));
            return card;
        }

        private BaseCard CreateEngine(int gear)
        {
            var properties = new CardProperties(new[]
            {
                (PropertyKey.AttacksPerTurn, 1),
                (PropertyKey.MaxGear, MaxGear)
            });
            var card = (BaseCard)factory.Create(
                new FakeCardDefinition("engine", CardCategory.Attack, properties, body.Type), body);
            card.Engine.Shift(gear - 1);
            return card;
        }

        private CardInstance AddShift(int amount)
        {
            return AddFunctional(EffectKind.ShiftGear, amount);
        }

        // Puts a new functional card into the hand.
        private CardInstance AddFunctional(EffectKind kind, int amount)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, 1) });
            var effects = new IEffectDefinition[]
            {
                new FakeEffectDefinition(kind, amount, null, EffectTrigger.EachTurn)
            };
            CardInstance card = factory.Create(
                new FakeCardDefinition("functional", CardCategory.Functional, properties, effects, body.Type), body);
            battle.Hand.Add(card);
            return card;
        }

        private CardSlot GetSlot(SlotType type, int index)
        {
            return battle.Slots.Slots.Where(slot => slot.Type == type).ElementAt(index);
        }
    }
}