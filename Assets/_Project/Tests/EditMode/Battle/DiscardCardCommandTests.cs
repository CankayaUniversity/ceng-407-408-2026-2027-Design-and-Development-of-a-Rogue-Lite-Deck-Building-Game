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
    public class DiscardCardCommandTests
    {
        private Character soul;
        private CardFactory factory;
        private BattleSystem battle;

        // A started battle with a running turn, an empty hand and empty piles.
        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            var body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 20)),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();
        }

        [Test]
        public void Constructor_NullCard_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DiscardCardCommand(null));
        }

        // Between turns: applied at once

        [Test]
        public void Request_FunctionalCardInHand_MovesToDiscardPile()
        {
            CardInstance card = AddToHand(CardCategory.Functional);
            WaitBetweenTurns();

            CommandResult result = battle.Request(new DiscardCardCommand(card));

            Assert.IsTrue(result.Accepted);
            Assert.IsEmpty(battle.Hand.Cards);
            Assert.AreEqual(1, battle.DiscardPile.Count);
        }

        [Test]
        public void Request_FunctionalCardInSlot_RejectedWithCardNotInHand()
        {
            WaitBetweenTurns();
            CardInstance card = PutInSlot(CardCategory.Functional, SlotType.Functional);

            CommandResult result = battle.Request(new DiscardCardCommand(card));

            Assert.AreEqual(RejectReason.CardNotInHand, result.Reason);
            Assert.AreSame(card, GetSlot(SlotType.Functional).Occupant);
            Assert.AreEqual(0, battle.DiscardPile.Count);
        }

        [TestCase(CardCategory.Attack)]
        [TestCase(CardCategory.Defense)]
        public void Request_OrdinaryCardInHand_RejectedAndStaysInHand(CardCategory category)
        {
            CardInstance card = AddToHand(category);
            WaitBetweenTurns();

            CommandResult result = battle.Request(new DiscardCardCommand(card));

            Assert.AreEqual(RejectReason.CardCannotBeDiscarded, result.Reason);
            CollectionAssert.AreEqual(new[] { card }, battle.Hand.Cards);
            Assert.AreEqual(0, battle.DiscardPile.Count);
        }

        [TestCase(CardCategory.Attack, SlotType.Attack)]
        [TestCase(CardCategory.Defense, SlotType.Defense)]
        public void Request_OrdinaryCardInSlot_RejectedAndStaysInSlot(CardCategory category, SlotType type)
        {
            WaitBetweenTurns();
            CardInstance card = PutInSlot(category, type);

            CommandResult result = battle.Request(new DiscardCardCommand(card));

            Assert.AreEqual(RejectReason.CardCannotBeDiscarded, result.Reason);
            Assert.AreSame(card, GetSlot(type).Occupant);
            Assert.IsEmpty(battle.Hand.Cards);
        }

        // Event

        [Test]
        public void Request_FunctionalCardInHand_RaisesCardDiscardedAfterTheChange()
        {
            CardInstance card = AddToHand(CardCategory.Functional);
            WaitBetweenTurns();
            var raised = new List<CardInstance>();
            bool wasInHand = true;
            int pileCount = -1;
            battle.Events.CardDiscarded += sent =>
            {
                raised.Add(sent);
                wasInHand = battle.Hand.Contains(sent);
                pileCount = battle.DiscardPile.Count;
            };

            battle.Request(new DiscardCardCommand(card));

            CollectionAssert.AreEqual(new[] { card }, raised);
            Assert.IsFalse(wasInHand);
            Assert.AreEqual(1, pileCount);
        }

        [Test]
        public void Request_Rejected_RaisesNoCardDiscarded()
        {
            WaitBetweenTurns();
            CardInstance card = PutInSlot(CardCategory.Functional, SlotType.Functional);
            int raisedCount = 0;
            battle.Events.CardDiscarded += _ => raisedCount++;

            battle.Request(new DiscardCardCommand(card));

            Assert.AreEqual(0, raisedCount);
        }

        // During a turn: applied at the turn boundary

        [Test]
        public void Request_WhileTurnRunning_WaitsForTheTurnBoundary()
        {
            CardInstance card = AddToHand(CardCategory.Functional);

            CommandResult result = battle.Request(new DiscardCardCommand(card));

            Assert.IsTrue(result.Accepted);
            Assert.IsTrue(battle.Hand.Contains(card));
            Assert.AreEqual(0, battle.DiscardPile.Count);

            battle.ResolveTurn();

            Assert.IsFalse(battle.Hand.Contains(card));
            Assert.AreEqual(1, battle.DiscardPile.Count);
        }

        [Test]
        public void ResolveTurn_SameCardDiscardedTwice_IsInDiscardPileOnce()
        {
            CardInstance card = AddToHand(CardCategory.Functional);
            List<RejectReason> reasons = RecordRejections();
            RequestAccepted(new DiscardCardCommand(card));
            RequestAccepted(new DiscardCardCommand(card));

            battle.ResolveTurn();

            Assert.IsEmpty(battle.Hand.Cards);
            Assert.AreEqual(1, battle.DiscardPile.Count);
            CollectionAssert.AreEqual(new[] { RejectReason.CardNotInHand }, reasons);
        }

        [Test]
        public void ResolveTurn_CardPlacedThenDiscarded_IsOnlyInSlot()
        {
            CardInstance card = AddToHand(CardCategory.Functional);
            CardSlot slot = GetSlot(SlotType.Functional);
            List<RejectReason> reasons = RecordRejections();
            RequestAccepted(new PlaceCardCommand(card, soul, slot));
            RequestAccepted(new DiscardCardCommand(card));

            battle.ResolveTurn();

            Assert.AreSame(card, slot.Occupant);
            Assert.IsEmpty(battle.Hand.Cards);
            Assert.AreEqual(0, battle.DiscardPile.Count);
            CollectionAssert.AreEqual(new[] { RejectReason.CardNotInHand }, reasons);
        }

        [Test]
        public void ResolveTurn_CardDiscardedThenPlaced_IsOnlyInDiscardPile()
        {
            CardInstance card = AddToHand(CardCategory.Functional);
            CardSlot slot = GetSlot(SlotType.Functional);
            List<RejectReason> reasons = RecordRejections();
            RequestAccepted(new DiscardCardCommand(card));
            RequestAccepted(new PlaceCardCommand(card, soul, slot));

            battle.ResolveTurn();

            Assert.IsTrue(slot.IsEmpty);
            Assert.IsEmpty(battle.Hand.Cards);
            Assert.AreEqual(1, battle.DiscardPile.Count);
            CollectionAssert.AreEqual(new[] { RejectReason.CardNotInHand }, reasons);
        }

        // Helpers

        private void WaitBetweenTurns()
        {
            battle.RequestPause();
            battle.ResolveTurn();
        }

        private void RequestAccepted(IBattleCommand command)
        {
            Assert.IsTrue(battle.Request(command).Accepted);
        }

        private List<RejectReason> RecordRejections()
        {
            var reasons = new List<RejectReason>();
            battle.Events.CommandRejected += result => reasons.Add(result.Reason);
            return reasons;
        }

        private CardInstance AddToHand(CardCategory category)
        {
            CardInstance card = CreateCard(category);
            battle.Hand.Add(card);
            return card;
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private CardInstance PutInSlot(CardCategory category, SlotType type)
        {
            CardInstance card = CreateCard(category);
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(type)));
            return card;
        }

        // The first slot of the type.
        private CardSlot GetSlot(SlotType type)
        {
            return battle.Slots.Slots.First(slot => slot.Type == type);
        }

        // A placed functional card needs a duration; three turns are long enough for these tests.
        private CardInstance CreateCard(CardCategory category)
        {
            var properties = new CardProperties(new[]
            {
                (PropertyKey.DurationTurns, 3),
                (PropertyKey.AttacksPerTurn, 1),
            });
            return factory.Create(new FakeCardDefinition("card_test", category, properties, soul.Type), soul);
        }
    }
}