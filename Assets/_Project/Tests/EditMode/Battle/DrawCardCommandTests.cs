using System.Collections.Generic;
using System.Linq;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    public class DrawCardCommandTests
    {
        private Character soul;
        private CardFactory factory;
        private BattleSystem battle;

        // A started battle with a running turn, empty piles and hand limits 3/3/5.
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

        // Between turns: applied at once

        [Test]
        public void Request_CardInPile_MovesTopCardToHand()
        {
            List<FunctionalCard> cards = FillDrawPile(3);
            WaitBetweenTurns();

            CommandResult result = battle.Request(new DrawCardCommand());

            Assert.IsTrue(result.Accepted);
            CollectionAssert.AreEqual(new[] { cards[0] }, battle.Hand.Cards);
            Assert.AreEqual(2, battle.DrawPile.Count);
        }

        [Test]
        public void Request_EmptyPile_RejectedWithPileEmpty()
        {
            WaitBetweenTurns();

            CommandResult result = battle.Request(new DrawCardCommand());

            Assert.AreEqual(RejectReason.PileEmpty, result.Reason);
            Assert.IsEmpty(battle.Hand.Cards);
        }

        [Test]
        public void Request_HandFull_RejectedAndCardStaysInPile()
        {
            FillDrawPile(1);
            AddToHand(CardCategory.Functional, 5);
            WaitBetweenTurns();

            CommandResult result = battle.Request(new DrawCardCommand());

            Assert.AreEqual(RejectReason.HandFull, result.Reason);
            Assert.AreEqual(5, battle.Hand.Cards.Count);
            Assert.AreEqual(1, battle.DrawPile.Count);
        }

        [Test]
        public void Request_HandFullOfOtherCategories_StillDraws()
        {
            FillDrawPile(1);
            AddToHand(CardCategory.Attack, 3);
            AddToHand(CardCategory.Defense, 3);
            WaitBetweenTurns();

            CommandResult result = battle.Request(new DrawCardCommand());

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(7, battle.Hand.Cards.Count);
        }

        [Test]
        public void Request_RepeatedDraws_StopAtFunctionalLimit()
        {
            FillDrawPile(7);
            WaitBetweenTurns();

            for (int i = 0; i < 7; i++)
            {
                battle.Request(new DrawCardCommand());
            }

            Assert.AreEqual(5, battle.Hand.Cards.Count);
            Assert.AreEqual(2, battle.DrawPile.Count);
        }

        // Event

        [Test]
        public void Request_CardInPile_RaisesCardDrawnAfterTheChange()
        {
            List<FunctionalCard> cards = FillDrawPile(1);
            WaitBetweenTurns();
            var raised = new List<CardInstance>();
            bool wasInHand = false;
            int pileCount = -1;
            battle.Events.CardDrawn += card =>
            {
                raised.Add(card);
                wasInHand = battle.Hand.Contains(card);
                pileCount = battle.DrawPile.Count;
            };

            battle.Request(new DrawCardCommand());

            CollectionAssert.AreEqual(cards, raised);
            Assert.IsTrue(wasInHand);
            Assert.AreEqual(0, pileCount);
        }

        [Test]
        public void Request_EmptyPile_RaisesNoCardDrawn()
        {
            WaitBetweenTurns();
            int raisedCount = 0;
            battle.Events.CardDrawn += _ => raisedCount++;

            battle.Request(new DrawCardCommand());

            Assert.AreEqual(0, raisedCount);
        }

        // During a turn: applied at the turn boundary

        [Test]
        public void Request_WhileTurnRunning_WaitsForTheTurnBoundary()
        {
            List<FunctionalCard> cards = FillDrawPile(1);

            CommandResult result = battle.Request(new DrawCardCommand());

            Assert.IsTrue(result.Accepted);
            Assert.IsEmpty(battle.Hand.Cards);
            Assert.AreEqual(1, battle.DrawPile.Count);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(cards, battle.Hand.Cards);
            Assert.AreEqual(0, battle.DrawPile.Count);
        }

        [Test]
        public void ResolveTurn_MoreDrawsThanCards_ExtraDrawsAreRejected()
        {
            List<FunctionalCard> cards = FillDrawPile(2);
            List<RejectReason> reasons = RecordRejections();
            RequestDraws(4);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(cards, battle.Hand.Cards);
            Assert.AreEqual(0, battle.DrawPile.Count);
            CollectionAssert.AreEqual(new[] { RejectReason.PileEmpty, RejectReason.PileEmpty }, reasons);
        }

        [Test]
        public void ResolveTurn_MoreDrawsThanRoom_NoCardIsLostOrDuplicated()
        {
            List<CardInstance> allCards = AddToHand(CardCategory.Functional, 4);
            allCards.AddRange(FillDrawPile(3));
            List<RejectReason> reasons = RecordRejections();
            RequestDraws(3);

            battle.ResolveTurn();

            Assert.AreEqual(5, battle.Hand.Cards.Count);
            Assert.AreEqual(2, battle.DrawPile.Count);
            CollectionAssert.AreEqual(new[] { RejectReason.HandFull, RejectReason.HandFull }, reasons);
            CollectionAssert.AreEquivalent(allCards, TakeAllCards());
        }

        // Helpers

        private void WaitBetweenTurns()
        {
            battle.RequestPause();
            battle.ResolveTurn();
        }

        // Every request is accepted at first, because nothing changes before the turn boundary.
        private void RequestDraws(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Assert.IsTrue(battle.Request(new DrawCardCommand()).Accepted);
            }
        }

        private List<RejectReason> RecordRejections()
        {
            var reasons = new List<RejectReason>();
            battle.Events.CommandRejected += result => reasons.Add(result.Reason);
            return reasons;
        }

        // Filled after the start of the battle, so the tests know the order of the cards.
        private List<FunctionalCard> FillDrawPile(int count)
        {
            var cards = new List<FunctionalCard>();
            for (int i = 0; i < count; i++)
            {
                cards.Add((FunctionalCard)CreateCard(CardCategory.Functional));
            }

            battle.DrawPile.Receive(cards);
            return cards;
        }

        private List<CardInstance> AddToHand(CardCategory category, int count)
        {
            var cards = new List<CardInstance>();
            for (int i = 0; i < count; i++)
            {
                CardInstance card = CreateCard(category);
                battle.Hand.Add(card);
                cards.Add(card);
            }

            return cards;
        }

        // Empties the draw pile, so it is called only at the end of a test.
        private List<CardInstance> TakeAllCards()
        {
            List<CardInstance> cards = battle.Hand.Cards.ToList();
            FunctionalCard card;
            while ((card = battle.DrawPile.TryDraw()) != null)
            {
                cards.Add(card);
            }

            return cards;
        }

        private CardInstance CreateCard(CardCategory category)
        {
            return factory.Create(new FakeCardDefinition("card_test", category, soul.Type), soul);
        }
    }
}