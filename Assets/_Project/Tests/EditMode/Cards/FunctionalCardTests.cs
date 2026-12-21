using System;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Cards
{
    public class FunctionalCardTests
    {
        private static FunctionalCard CreateCard(int duration)
        {
            var factory = new CardFactory();
            var properties = new CardProperties(
                new[] { (PropertyKey.DurationTurns, duration) });

            var definition = new FakeCardDefinition(
                "card_test",
                CardCategory.Functional,
                properties,
                CharacterType.Soul);

            return (FunctionalCard)factory.Create(
                definition, new Character(CharacterType.Soul, 10));
        }

        [Test]
        public void NewCard_StartsInactive()
        {
            var card = CreateCard(3);

            Assert.IsFalse(card.IsActive);
            Assert.IsFalse(card.IsExpired);
            Assert.AreEqual(0, card.RemainingTurns);
            Assert.AreEqual(0, card.ActivationId);
        }

        [Test]
        public void BeginActivation_StartsDurationAndActivationId()
        {
            var card = CreateCard(3);

            card.BeginActivation();

            Assert.IsTrue(card.IsActive);
            Assert.IsFalse(card.IsExpired);
            Assert.AreEqual(3, card.RemainingTurns);
            Assert.AreEqual(1, card.ActivationId);
        }

        [Test]
        public void BeginActivation_MissingDuration_Throws()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition(
                "card_test", CardCategory.Functional, CharacterType.Soul);

            var card = (FunctionalCard)factory.Create(
                definition, new Character(CharacterType.Soul, 10));

            Assert.Throws<ArgumentException>(
                () => card.BeginActivation());

            Assert.IsFalse(card.IsActive);
            Assert.AreEqual(0, card.ActivationId);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void BeginActivation_InvalidDuration_Throws(int duration)
        {
            var card = CreateCard(duration);

            Assert.Throws<InvalidOperationException>(
                () => card.BeginActivation());

            Assert.IsFalse(card.IsActive);
            Assert.AreEqual(0, card.ActivationId);
        }

        [Test]
        public void BeginActivation_AlreadyActive_Throws()
        {
            var card = CreateCard(3);
            card.BeginActivation();

            Assert.Throws<InvalidOperationException>(
                () => card.BeginActivation());

            Assert.AreEqual(1, card.ActivationId);
            Assert.AreEqual(3, card.RemainingTurns);
        }

        [Test]
        public void AdvanceDuration_ActiveCard_DecreasesRemainingTurns()
        {
            var card = CreateCard(3);
            card.BeginActivation();

            card.AdvanceDuration();

            Assert.AreEqual(2, card.RemainingTurns);
            Assert.IsTrue(card.IsActive);
            Assert.IsFalse(card.IsExpired);
        }

        [Test]
        public void AdvanceDuration_InactiveCard_Throws()
        {
            var card = CreateCard(3);

            Assert.Throws<InvalidOperationException>(
                () => card.AdvanceDuration());
        }

        [Test]
        public void AdvanceDuration_ReachesZero_CardExpiresButStaysActive()
        {
            var card = CreateCard(2);
            card.BeginActivation();

            card.AdvanceDuration();
            card.AdvanceDuration();

            Assert.AreEqual(0, card.RemainingTurns);
            Assert.IsTrue(card.IsExpired);
            Assert.IsTrue(card.IsActive);
        }

        [Test]
        public void AdvanceDuration_ExpiredCard_Throws()
        {
            var card = CreateCard(1);
            card.BeginActivation();
            card.AdvanceDuration();

            Assert.Throws<InvalidOperationException>(
                () => card.AdvanceDuration());

            Assert.AreEqual(0, card.RemainingTurns);
        }

        [Test]
        public void EndActivation_ActiveCard_ResetsDuration()
        {
            var card = CreateCard(3);
            card.BeginActivation();
            card.AdvanceDuration();

            card.EndActivation();

            Assert.IsFalse(card.IsActive);
            Assert.IsFalse(card.IsExpired);
            Assert.AreEqual(0, card.RemainingTurns);
            Assert.AreEqual(1, card.ActivationId);
        }

        [Test]
        public void EndActivation_InactiveCard_Throws()
        {
            var card = CreateCard(3);

            Assert.Throws<InvalidOperationException>(
                () => card.EndActivation());
        }

        [Test]
        public void BeginActivation_AfterEnding_StartsFreshActivation()
        {
            var card = CreateCard(3);
            card.BeginActivation();
            card.AdvanceDuration();
            card.EndActivation();

            card.BeginActivation();

            Assert.AreEqual(3, card.RemainingTurns);
            Assert.AreEqual(2, card.ActivationId);
            Assert.IsTrue(card.IsActive);
            Assert.IsFalse(card.IsExpired);
        }

        [Test]
        public void ActivationId_DifferentCards_HaveIndependentCounters()
        {
            var first = CreateCard(3);
            var second = CreateCard(3);

            first.BeginActivation();
            first.EndActivation();
            first.BeginActivation();

            second.BeginActivation();

            Assert.AreEqual(2, first.ActivationId);
            Assert.AreEqual(1, second.ActivationId);
        }
    }
}