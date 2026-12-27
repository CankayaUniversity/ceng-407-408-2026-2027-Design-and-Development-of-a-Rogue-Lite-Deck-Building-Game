using System.Collections.Generic;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    public class RecycleDiscardCommandTests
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

        // Between turns: applied at once

        [Test]
        public void Request_EmptyDrawPile_MovesEveryCardExactlyOnce()
        {
            List<FunctionalCard> cards = FillDiscardPile(5);
            WaitBetweenTurns();

            CommandResult result = battle.Request(new RecycleDiscardCommand());

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(0, battle.DiscardPile.Count);
            CollectionAssert.AreEquivalent(cards, TakeDrawPile());
        }

        [Test]
        public void Request_DrawPileNotEmpty_RejectedAndChangesNothing()
        {
            battle.DrawPile.Receive(new[] { CreateCard() });
            FillDiscardPile(2);
            WaitBetweenTurns();

            CommandResult result = battle.Request(new RecycleDiscardCommand());

            Assert.AreEqual(RejectReason.DrawPileNotEmpty, result.Reason);
            Assert.AreEqual(1, battle.DrawPile.Count);
            Assert.AreEqual(2, battle.DiscardPile.Count);
        }

        [Test]
        public void Request_BothPilesEmpty_RejectedWithPileEmpty()
        {
            WaitBetweenTurns();

            CommandResult result = battle.Request(new RecycleDiscardCommand());

            Assert.AreEqual(RejectReason.PileEmpty, result.Reason);
        }

        // Event

        [Test]
        public void Request_EmptyDrawPile_RaisesDiscardRecycledAfterTheChange()
        {
            FillDiscardPile(3);
            WaitBetweenTurns();
            int raisedCount = 0;
            int drawCount = -1;
            int discardCount = -1;
            battle.Events.DiscardRecycled += () =>
            {
                raisedCount++;
                drawCount = battle.DrawPile.Count;
                discardCount = battle.DiscardPile.Count;
            };

            battle.Request(new RecycleDiscardCommand());

            Assert.AreEqual(1, raisedCount);
            Assert.AreEqual(3, drawCount);
            Assert.AreEqual(0, discardCount);
        }

        [Test]
        public void Request_Rejected_RaisesNoDiscardRecycled()
        {
            WaitBetweenTurns();
            int raisedCount = 0;
            battle.Events.DiscardRecycled += () => raisedCount++;

            battle.Request(new RecycleDiscardCommand());

            Assert.AreEqual(0, raisedCount);
        }

        // During a turn: applied at the turn boundary

        [Test]
        public void Request_WhileTurnRunning_WaitsForTheTurnBoundary()
        {
            FillDiscardPile(3);

            RequestAccepted(new RecycleDiscardCommand());

            Assert.AreEqual(0, battle.DrawPile.Count);
            Assert.AreEqual(3, battle.DiscardPile.Count);

            battle.ResolveTurn();

            Assert.AreEqual(3, battle.DrawPile.Count);
            Assert.AreEqual(0, battle.DiscardPile.Count);
        }

        [Test]
        public void ResolveTurn_RequestedTwice_SecondIsRejectedAndNoCardIsLost()
        {
            List<FunctionalCard> cards = FillDiscardPile(3);
            var reasons = new List<RejectReason>();
            battle.Events.CommandRejected += result => reasons.Add(result.Reason);
            RequestAccepted(new RecycleDiscardCommand());
            RequestAccepted(new RecycleDiscardCommand());

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { RejectReason.DrawPileNotEmpty }, reasons);
            Assert.AreEqual(0, battle.DiscardPile.Count);
            CollectionAssert.AreEquivalent(cards, TakeDrawPile());
        }

        [Test]
        public void ResolveTurn_CardDiscardedBeforeRecycle_ReturnsWithTheOthers()
        {
            List<FunctionalCard> cards = FillDiscardPile(2);
            FunctionalCard handCard = CreateCard();
            battle.Hand.Add(handCard);
            cards.Add(handCard);
            RequestAccepted(new DiscardCardCommand(handCard));
            RequestAccepted(new RecycleDiscardCommand());

            battle.ResolveTurn();

            Assert.IsEmpty(battle.Hand.Cards);
            Assert.AreEqual(0, battle.DiscardPile.Count);
            CollectionAssert.AreEquivalent(cards, TakeDrawPile());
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

        private List<FunctionalCard> FillDiscardPile(int count)
        {
            var cards = new List<FunctionalCard>();
            for (int i = 0; i < count; i++)
            {
                FunctionalCard card = CreateCard();
                battle.DiscardPile.Add(card);
                cards.Add(card);
            }

            return cards;
        }

        // Empties the draw pile, so it is called only at the end of a test.
        private List<FunctionalCard> TakeDrawPile()
        {
            var cards = new List<FunctionalCard>();
            FunctionalCard card;
            while ((card = battle.DrawPile.TryDraw()) != null)
            {
                cards.Add(card);
            }

            return cards;
        }

        private FunctionalCard CreateCard()
        {
            var definition = new FakeCardDefinition("card_test", CardCategory.Functional, soul.Type);
            return (FunctionalCard)factory.Create(definition, soul);
        }
    }
}