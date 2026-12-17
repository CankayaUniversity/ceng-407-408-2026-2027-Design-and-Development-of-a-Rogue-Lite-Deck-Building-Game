using System;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Cards
{
    public class CardFactoryTests
    {
        private static Character NewCharacter(CharacterType type)
        {
            return new Character(type, 10);
        }

        [TestCase(CardCategory.Attack, typeof(BaseCard))]
        [TestCase(CardCategory.Defense, typeof(BaseCard))]
        [TestCase(CardCategory.Functional, typeof(FunctionalCard))]
        [TestCase(CardCategory.Tarot, typeof(TarotCard))]
        public void Create_EachCategory_CreatesMatchingClass(CardCategory category, Type expectedClass)
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", category, CharacterType.Soul);

            CardInstance card = factory.Create(definition, NewCharacter(CharacterType.Soul));

            Assert.IsInstanceOf(expectedClass, card);
        }

        [Test]
        public void Create_FirstCard_IdIsDefinitionIdAndOne()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", CardCategory.Attack, CharacterType.Soul);

            CardInstance card = factory.Create(definition, NewCharacter(CharacterType.Soul));

            Assert.AreEqual("card_test#1", card.InstanceId);
        }

        [Test]
        public void Create_SameDefinitionTwice_GivesDifferentIds()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", CardCategory.Attack, CharacterType.Soul);
            Character owner = NewCharacter(CharacterType.Soul);

            CardInstance first = factory.Create(definition, owner);
            CardInstance second = factory.Create(definition, owner);

            Assert.AreNotEqual(first.InstanceId, second.InstanceId);
        }

        [Test]
        public void Create_DifferentDefinitions_ShareOneCounter()
        {
            var factory = new CardFactory();
            var first = new FakeCardDefinition("card_a", CardCategory.Attack, CharacterType.Soul);
            var second = new FakeCardDefinition("card_b", CardCategory.Defense, CharacterType.Soul);
            Character owner = NewCharacter(CharacterType.Soul);

            factory.Create(first, owner);
            CardInstance card = factory.Create(second, owner);

            Assert.AreEqual("card_b#2", card.InstanceId);
        }

        [Test]
        public void Create_AfterRejectedCall_DoesNotUseNumber()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", CardCategory.Attack, CharacterType.Soul);
            Assert.Throws<ArgumentException>(() => factory.Create(definition, NewCharacter(CharacterType.Body)));

            CardInstance card = factory.Create(definition, NewCharacter(CharacterType.Soul));

            Assert.AreEqual("card_test#1", card.InstanceId);
        }

        [TestCase(CardCategory.Attack)]
        [TestCase(CardCategory.Defense)]
        [TestCase(CardCategory.Functional)]
        public void Create_NonTarotCard_KeepsOwner(CardCategory category)
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", category, CharacterType.Soul);
            Character owner = NewCharacter(CharacterType.Soul);

            CardInstance card = factory.Create(definition, owner);

            Assert.AreSame(owner, card.Owner);
        }

        [TestCase(CardCategory.Attack)]
        [TestCase(CardCategory.Defense)]
        [TestCase(CardCategory.Functional)]
        public void Create_NonTarotWithoutOwner_Throws(CardCategory category)
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", category, CharacterType.Soul);

            Assert.Throws<ArgumentNullException>(() => factory.Create(definition, null));
        }

        [Test]
        public void Create_TarotWithoutOwner_HasNoOwner()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", CardCategory.Tarot, CharacterType.Soul);

            CardInstance card = factory.Create(definition, null);

            Assert.IsNull(card.Owner);
        }

        [Test]
        public void Create_OwnerCannotUseCard_Throws()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", CardCategory.Attack, CharacterType.Soul);

            Assert.Throws<ArgumentException>(() => factory.Create(definition, NewCharacter(CharacterType.Body)));
        }

        [Test]
        public void Create_BaseCard_StartsWithDefinitionProperties()
        {
            var factory = new CardFactory();
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, 2) });
            var definition = new FakeCardDefinition("card_test", CardCategory.Attack, properties, CharacterType.Soul);

            var card = (BaseCard)factory.Create(definition, NewCharacter(CharacterType.Soul));

            Assert.AreEqual(2, card.Properties.Get(PropertyKey.AttacksPerTurn));
        }

        [Test]
        public void Category_OfCard_ComesFromDefinition()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", CardCategory.Defense, CharacterType.Soul);

            CardInstance card = factory.Create(definition, NewCharacter(CharacterType.Soul));

            Assert.AreEqual(CardCategory.Defense, card.Category);
        }

        [Test]
        public void CanBeUsedBy_OfCard_FollowsDefinition()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition(
                "card_test", CardCategory.Attack, CharacterType.Soul, CharacterType.Mind);

            CardInstance card = factory.Create(definition, NewCharacter(CharacterType.Soul));

            Assert.IsTrue(card.CanBeUsedBy(CharacterType.Mind));
            Assert.IsFalse(card.CanBeUsedBy(CharacterType.Body));
        }

        [Test]
        public void Create_NullDefinition_Throws()
        {
            var factory = new CardFactory();

            Assert.Throws<ArgumentNullException>(() => factory.Create(null, NewCharacter(CharacterType.Soul)));
        }

        [Test]
        public void Create_UnknownCategory_Throws()
        {
            var factory = new CardFactory();
            var definition = new FakeCardDefinition("card_test", (CardCategory)99, CharacterType.Soul);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => factory.Create(definition, NewCharacter(CharacterType.Soul)));
        }
    }
}