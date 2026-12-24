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
    public class CardCommandTests
    {
        private Character soul;
        private Character body;
        private BattleSystem battle;
        private CardFactory factory;
        private CardSlot attack;
        private CardSlot defense;
        private CardSlot functional;
        private int placed;
        private int removed;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("test", new FakeEnemyDefinition("enemy", 20)),
                new SeededRandom(1), 2, 1, 2, 1, 1, 1,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();
            battle.RequestPause();
            battle.ResolveTurn();
            attack = battle.Slots.Slots[0];
            defense = battle.Slots.Slots[2];
            functional = battle.Slots.Slots[3];
            placed = removed = 0;
            battle.Events.CardPlaced += (card, slot) => placed++;
            battle.Events.CardRemoved += card => removed++;
        }

        private CardInstance AddCard(CardCategory category)
        {
            var values = new CardProperties(new[]
            {
                (PropertyKey.DurationTurns, 3),
                (PropertyKey.AttacksPerTurn, 1),
            });
            var card = factory.Create(new FakeCardDefinition("test", category, values, soul.Type), soul);
            battle.Hand.Add(card);
            return card;
        }

        private void Place(CardInstance card, CardSlot slot)
        {
            Assert.IsTrue(battle.Request(new PlaceCardCommand(card, soul, slot)).Accepted);
        }

        private void Reject(IBattleCommand command, RejectReason reason)
        {
            var hand = battle.Hand.Cards.ToArray();
            var occupants = battle.Slots.Slots.Select(s => s.Occupant).ToArray();
            int discarded = battle.DiscardPile.Count;
            int drawn = battle.DrawPile.Count;
            int events = placed + removed;
            int rejections = 0;
            battle.Events.CommandRejected += result =>
            {
                Assert.AreEqual(reason, result.Reason);
                rejections++;
            };

            var response = battle.Request(command);

            Assert.IsFalse(response.Accepted);
            Assert.AreEqual(reason, response.Reason);
            Assert.AreEqual(1, rejections);
            CollectionAssert.AreEqual(hand, battle.Hand.Cards);
            CollectionAssert.AreEqual(occupants, battle.Slots.Slots.Select(s => s.Occupant).ToArray());
            Assert.AreEqual(discarded, battle.DiscardPile.Count);
            Assert.AreEqual(drawn, battle.DrawPile.Count);
            Assert.AreEqual(events, placed + removed);
        }

        [Test]
        public void Place_MissingCard_Rejects()
        {
            var card = AddCard(CardCategory.Attack);
            Place(card, attack);
            Reject(new PlaceCardCommand(card, soul, battle.Slots.Slots[1]), RejectReason.CardNotInHand);
        }

        [Test]
        public void Place_EligibleNonOwner_Rejects()
        {
            var card = factory.Create(new FakeCardDefinition("shared", CardCategory.Attack,
                soul.Type, body.Type), soul);
            battle.Hand.Add(card);
            Reject(new PlaceCardCommand(card, body, attack), RejectReason.NotOwner);
        }

        [Test]
        public void Place_OwnerLostEligibility_Rejects()
        {
            // CardFactory requires an eligible owner at creation time.
            var eligible = new[] { soul.Type };
            var card = factory.Create(new FakeCardDefinition("test", CardCategory.Attack, eligible), soul);
            battle.Hand.Add(card);
            eligible[0] = body.Type;
            Reject(new PlaceCardCommand(card, soul, attack), RejectReason.ActorCannotUseCard);
        }

        [Test]
        public void Place_WrongType_DoesNotActivate()
        {
            var card = (FunctionalCard)AddCard(CardCategory.Functional);
            Reject(new PlaceCardCommand(card, soul, defense), RejectReason.SlotTypeMismatch);
            Assert.IsFalse(card.IsActive);
            Assert.AreEqual(0, card.ActivationId);
            Assert.AreEqual(0, card.RemainingTurns);
        }

        [Test]
        public void Place_OccupiedSlot_KeepsBothCards()
        {
            Place(AddCard(CardCategory.Attack), attack);
            var other = AddCard(CardCategory.Attack);
            Reject(new PlaceCardCommand(other, soul, attack), RejectReason.SlotOccupied);
        }

        [Test]
        public void Remove_EmptySlot_Rejects()
        {
            Reject(new RemoveCardCommand(attack), RejectReason.SlotEmpty);
        }

        [TestCase(CardCategory.Attack)]
        [TestCase(CardCategory.Defense)]
        public void Remove_FullCategory_LeavesCardInSlot(CardCategory category)
        {
            var slot = category == CardCategory.Attack ? attack : defense;
            Place(AddCard(category), slot);
            AddCard(category);
            Reject(new RemoveCardCommand(slot), RejectReason.HandFull);
        }

        [TestCase(CardCategory.Attack)]
        [TestCase(CardCategory.Defense)]
        public void Waiting_OrdinaryCardMovesImmediately_EventsSeeFinalState(CardCategory category)
        {
            var slot = category == CardCategory.Attack ? attack : defense;
            var card = AddCard(category);
            battle.Events.CardPlaced += (sent, target) =>
            {
                Assert.AreSame(card, sent);
                Assert.AreSame(slot, target);
                Assert.AreSame(card, target.Occupant);
                Assert.IsFalse(battle.Hand.Contains(card));
            };
            battle.Events.CardRemoved += sent =>
            {
                Assert.AreSame(card, sent);
                Assert.IsTrue(slot.IsEmpty);
                CollectionAssert.AreEqual(new[] { card }, battle.Hand.Cards);
            };

            Place(card, slot);
            Assert.AreEqual(1, placed);
            Assert.IsTrue(battle.Request(new RemoveCardCommand(slot)).Accepted);
            Assert.AreEqual(1, removed);
            Assert.AreEqual(0, battle.DiscardPile.Count);
        }

        [Test]
        public void Functional_RemovalDiscardsEvenWithFullHand_ReplayStartsFresh()
        {
            var card = (FunctionalCard)AddCard(CardCategory.Functional);
            Place(card, functional);
            Assert.IsTrue(card.IsActive);
            Assert.AreEqual(3, card.RemainingTurns);
            int first = card.ActivationId;
            card.AdvanceDuration();
            var other = AddCard(CardCategory.Functional);
            battle.Events.CardRemoved += sent =>
            {
                Assert.AreSame(card, sent);
                Assert.IsTrue(functional.IsEmpty);
                Assert.IsFalse(card.IsActive);
                Assert.AreEqual(0, card.RemainingTurns);
                Assert.AreEqual(1, battle.DiscardPile.Count);
            };

            Assert.IsTrue(battle.Request(new RemoveCardCommand(functional)).Accepted);
            Assert.AreEqual(1, removed);
            CollectionAssert.AreEqual(new[] { other }, battle.Hand.Cards);

            // Simulate a later draw using the existing pile API only in this test.
            Place(other, battle.Slots.Slots[4]);
            battle.DiscardPile.TransferAllTo(battle.DrawPile);
            var replay = battle.DrawPile.TryDraw();
            Assert.AreSame(card, replay);
            battle.Hand.Add(replay);
            Place(card, functional);
            Assert.AreSame(card, functional.Occupant);
            Assert.IsTrue(card.IsActive);
            Assert.AreNotEqual(first, card.ActivationId);
            Assert.AreEqual(3, card.RemainingTurns);
            Assert.IsEmpty(battle.Hand.Cards);
            Assert.AreEqual(0, battle.DrawPile.Count);
            Assert.AreEqual(0, battle.DiscardPile.Count);
            Assert.AreSame(other, battle.Slots.Slots[4].Occupant);
        }

        [Test]
        public void Running_PlacementAndRemovalWaitForTheirBoundaries()
        {
            var card = (FunctionalCard)AddCard(CardCategory.Functional);
            battle.Resume();
            Place(card, functional);
            Assert.IsTrue(battle.Hand.Contains(card));
            Assert.IsTrue(functional.IsEmpty);
            Assert.IsFalse(card.IsActive);
            Assert.AreEqual(0, placed);

            battle.ResolveTurn();
            Assert.AreEqual(1, placed);
            Assert.AreSame(card, functional.Occupant);
            Assert.IsFalse(battle.Hand.Contains(card));
            Assert.IsTrue(card.IsActive);

            Assert.IsTrue(battle.Request(new RemoveCardCommand(functional)).Accepted);
            Assert.AreSame(card, functional.Occupant);
            Assert.IsTrue(card.IsActive);
            Assert.AreEqual(0, removed);
            Assert.AreEqual(0, battle.DiscardPile.Count);

            battle.ResolveTurn();
            Assert.AreEqual(1, removed);
            Assert.IsTrue(functional.IsEmpty);
            Assert.IsFalse(card.IsActive);
            Assert.AreEqual(1, battle.DiscardPile.Count);
        }

        [Test]
        public void Running_SameCardRequestedTwice_OnlyFirstPlacementSucceeds()
        {
            var card = AddCard(CardCategory.Attack);
            var second = battle.Slots.Slots[1];
            var reason = RejectReason.None;
            battle.Events.CommandRejected += r => reason = r.Reason;
            battle.Resume();
            Place(card, attack);
            Place(card, second);
            battle.ResolveTurn();

            Assert.AreEqual(RejectReason.CardNotInHand, reason);
            Assert.AreEqual(1, placed);
            Assert.IsEmpty(battle.Hand.Cards);
            Assert.AreSame(card, attack.Occupant);
            Assert.IsTrue(second.IsEmpty);
        }

        [Test]
        public void Running_TwoRemovalsCompeteForOneHandSpace_SecondStaysInSlot()
        {
            var first = AddCard(CardCategory.Attack);
            Place(first, attack);
            var second = battle.Slots.Slots[1];
            var other = AddCard(CardCategory.Attack);
            Place(other, second);
            var reason = RejectReason.None;
            battle.Events.CommandRejected += r => reason = r.Reason;
            battle.Resume();
            Assert.IsTrue(battle.Request(new RemoveCardCommand(attack)).Accepted);
            Assert.IsTrue(battle.Request(new RemoveCardCommand(second)).Accepted);
            battle.ResolveTurn();

            Assert.AreEqual(RejectReason.HandFull, reason);
            Assert.AreEqual(1, removed);
            CollectionAssert.AreEqual(new[] { first }, battle.Hand.Cards);
            Assert.IsTrue(attack.IsEmpty);
            Assert.AreSame(other, second.Occupant);
        }
    }
}