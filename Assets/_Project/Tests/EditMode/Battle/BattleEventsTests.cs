using System;
using NUnit.Framework;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Battle
{
    public class BattleEventsTests
    {
        [Test]
        public void RaiseCommandRejected_WithSubscriber_PassesResult()
        {
            var events = new BattleEvents();
            CommandResult received = null;
            events.CommandRejected += result => received = result;
            CommandResult rejected = CommandResult.Reject(RejectReason.BattleNotActive);

            events.RaiseCommandRejected(rejected);

            Assert.AreSame(rejected, received);
        }

        [Test]
        public void RaiseCommandRejected_Null_Throws()
        {
            var events = new BattleEvents();

            Assert.Throws<ArgumentNullException>(() => events.RaiseCommandRejected(null));
        }

        [Test]
        public void RaiseCommandRejected_AcceptedResult_ThrowsAndRaisesNothing()
        {
            var events = new BattleEvents();
            int raisedCount = 0;
            events.CommandRejected += _ => raisedCount++;

            Assert.Throws<ArgumentException>(() => events.RaiseCommandRejected(CommandResult.Accept()));
            Assert.AreEqual(0, raisedCount);
        }

        [Test]
        public void RaiseCardTriggered_WithSubscriber_PassesCardAndOrder()
        {
            var events = new BattleEvents();
            CardInstance receivedCard = null;
            int receivedOrder = -1;
            events.CardTriggered += (sentCard, sentOrder) =>
            {
                receivedCard = sentCard;
                receivedOrder = sentOrder;
            };
            CardInstance card = CreateCard();

            events.RaiseCardTriggered(card, 2);

            Assert.AreSame(card, receivedCard);
            Assert.AreEqual(2, receivedOrder);
        }

        [Test]
        public void RaiseCardTriggerFailed_WithSubscriber_PassesCardAndOrder()
        {
            var events = new BattleEvents();
            CardInstance receivedCard = null;
            int receivedOrder = -1;
            events.CardTriggerFailed += (sentCard, sentOrder) =>
            {
                receivedCard = sentCard;
                receivedOrder = sentOrder;
            };
            CardInstance card = CreateCard();

            events.RaiseCardTriggerFailed(card, 3);

            Assert.AreSame(card, receivedCard);
            Assert.AreEqual(3, receivedOrder);
        }

        [Test]
        public void RaiseTurnStateChanged_WithSubscriber_PassesState()
        {
            var events = new BattleEvents();
            TurnState received = TurnState.Running;
            events.TurnStateChanged += state => received = state;

            events.RaiseTurnStateChanged(TurnState.WaitingBetweenTurns);

            Assert.AreEqual(TurnState.WaitingBetweenTurns, received);
        }

        [Test]
        public void RaiseBattleEnded_WithSubscriber_PassesResult()
        {
            var events = new BattleEvents();
            BattleResult received = BattleResult.Victory;
            events.BattleEnded += result => received = result;

            events.RaiseBattleEnded(BattleResult.Defeat);

            Assert.AreEqual(BattleResult.Defeat, received);
        }

        [Test]
        public void Raise_WithoutSubscribers_DoesNotThrow()
        {
            var events = new BattleEvents();
            CardInstance card = CreateCard();

            Assert.DoesNotThrow(() =>
            {
                events.RaiseCardTriggered(card, 0);
                events.RaiseCardTriggerFailed(card, 1);
                events.RaiseCommandRejected(CommandResult.Reject(RejectReason.BattleNotActive));
                events.RaiseTurnStateChanged(TurnState.PauseRequested);
                events.RaiseBattleEnded(BattleResult.Victory);
            });
        }

        private static CardInstance CreateCard()
        {
            var definition = new FakeCardDefinition("card_test", CardCategory.Attack, CharacterType.Soul);
            return new CardFactory().Create(definition, new Character(CharacterType.Soul, 10));
        }
    }
}