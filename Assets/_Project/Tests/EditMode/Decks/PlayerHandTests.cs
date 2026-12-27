using System;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Decks;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Decks
{
    public class PlayerHandTests
    {
        private CardFactory factory;
        private Character soul;
        private Character body;

        [SetUp]
        public void SetUp()
        {
            factory = new CardFactory();
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void Constructor_NegativeLimit_Throws(int attackLimit, int defenseLimit, int functionalLimit)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerHand(attackLimit, defenseLimit, functionalLimit));
        }

        [Test]
        public void Add_NewCard_HandContainsIt()
        {
            var hand = CreateHand();
            var card = CreateCard(CardCategory.Attack, soul);

            hand.Add(card);

            Assert.IsTrue(hand.Contains(card));
        }

        [Test]
        public void Contains_CardNeverAdded_ReturnsFalse()
        {
            var hand = CreateHand();
            var card = CreateCard(CardCategory.Attack, soul);

            Assert.IsFalse(hand.Contains(card));
        }

        [Test]
        public void Cards_AfterAdds_KeepAddedOrder()
        {
            var hand = CreateHand();
            var first = CreateCard(CardCategory.Functional, soul);
            var second = CreateCard(CardCategory.Attack, body);

            hand.Add(first);
            hand.Add(second);

            CollectionAssert.AreEqual(new[] { first, second }, hand.Cards);
        }

        [Test]
        public void Add_SameCardTwice_ThrowsAndKeepsOneCard()
        {
            var hand = CreateHand();
            var card = CreateCard(CardCategory.Attack, soul);
            hand.Add(card);

            Assert.Throws<InvalidOperationException>(() => hand.Add(card));
            Assert.AreEqual(1, hand.Cards.Count);
        }

        [Test]
        public void Add_TwoCardsFromSameDefinition_HandHoldsBoth()
        {
            var hand = CreateHand();
            var definition = new FakeCardDefinition("card_attack", CardCategory.Attack, CharacterType.Soul);
            var first = factory.Create(definition, soul);
            var second = factory.Create(definition, soul);

            hand.Add(first);
            hand.Add(second);

            Assert.AreEqual(2, hand.Cards.Count);
        }

        [Test]
        public void Add_Tarot_Throws()
        {
            var hand = CreateHand();
            var tarot = factory.Create(new FakeCardDefinition("card_tarot", CardCategory.Tarot, CharacterType.Soul), null);

            Assert.Throws<ArgumentException>(() => hand.Add(tarot));
        }

        [Test]
        public void Add_Null_Throws()
        {
            var hand = CreateHand();

            Assert.Throws<ArgumentNullException>(() => hand.Add(null));
        }

        [TestCase(CardCategory.Attack, 2)]
        [TestCase(CardCategory.Defense, 2)]
        [TestCase(CardCategory.Functional, 5)]
        public void Add_CategoryAtLimit_ThrowsAndChangesNothing(CardCategory category, int limit)
        {
            var hand = CreateHand();
            for (int i = 0; i < limit; i++)
            {
                hand.Add(CreateCard(category, soul));
            }

            var extra = CreateCard(category, soul);

            Assert.Throws<InvalidOperationException>(() => hand.Add(extra));
            Assert.AreEqual(limit, hand.Cards.Count);
        }

        [Test]
        public void Add_AttackLimitReached_DefenseCardStillAccepted()
        {
            var hand = CreateHand();
            hand.Add(CreateCard(CardCategory.Attack, soul));
            hand.Add(CreateCard(CardCategory.Attack, soul));
            var defense = CreateCard(CardCategory.Defense, soul);

            hand.Add(defense);

            Assert.IsTrue(hand.Contains(defense));
        }

        [Test]
        public void Add_CardsOfDifferentOwners_ShareOneLimit()
        {
            var hand = CreateHand();
            hand.Add(CreateCard(CardCategory.Attack, soul));
            hand.Add(CreateCard(CardCategory.Attack, body));
            var third = CreateCard(CardCategory.Attack, body);

            Assert.Throws<InvalidOperationException>(() => hand.Add(third));
        }

        [Test]
        public void CanAdd_CategoryHasRoom_ReturnsTrue()
        {
            var hand = CreateHand();
            hand.Add(CreateCard(CardCategory.Attack, soul));

            Assert.IsTrue(hand.CanAdd(CreateCard(CardCategory.Attack, soul)));
        }

        [Test]
        public void CanAdd_CategoryFull_ReturnsFalse()
        {
            var hand = CreateHand();
            hand.Add(CreateCard(CardCategory.Attack, soul));
            hand.Add(CreateCard(CardCategory.Attack, soul));

            Assert.IsFalse(hand.CanAdd(CreateCard(CardCategory.Attack, soul)));
        }

        [Test]
        public void CanAdd_Tarot_Throws()
        {
            var hand = CreateHand();
            var tarot = factory.Create(new FakeCardDefinition("card_tarot", CardCategory.Tarot, CharacterType.Soul), null);

            Assert.Throws<ArgumentException>(() => hand.CanAdd(tarot));
        }

        [Test]
        public void Remove_CardInHand_NoLongerInHand()
        {
            var hand = CreateHand();
            var card = CreateCard(CardCategory.Defense, soul);
            hand.Add(card);

            hand.Remove(card);

            Assert.IsFalse(hand.Contains(card));
        }

        [Test]
        public void Remove_CardNotInHand_Throws()
        {
            var hand = CreateHand();
            var card = CreateCard(CardCategory.Defense, soul);

            Assert.Throws<InvalidOperationException>(() => hand.Remove(card));
        }

        [Test]
        public void CountFree_EmptyHand_ReturnsCategoryLimits()
        {
            var hand = CreateHand();

            Assert.AreEqual(2, hand.CountFree(CardCategory.Attack));
            Assert.AreEqual(2, hand.CountFree(CardCategory.Defense));
            Assert.AreEqual(5, hand.CountFree(CardCategory.Functional));
        }

        [Test]
        public void CountFree_FourFunctionalCards_ReturnsOne()
        {
            var hand = CreateHand();

            for (int i = 0; i < 4; i++)
            {
                hand.Add(CreateCard(CardCategory.Functional, soul));
            }

            Assert.AreEqual(1, hand.CountFree(CardCategory.Functional));
        }

        [Test]
        public void CountFree_FullCategory_ReturnsZero()
        {
            var hand = CreateHand();
            hand.Add(CreateCard(CardCategory.Attack, soul));
            hand.Add(CreateCard(CardCategory.Attack, soul));

            Assert.AreEqual(0, hand.CountFree(CardCategory.Attack));
        }

        [Test]
        public void CountFree_OtherCategories_DoNotAffectCapacity()
        {
            var hand = CreateHand();
            hand.Add(CreateCard(CardCategory.Attack, soul));
            hand.Add(CreateCard(CardCategory.Defense, soul));

            Assert.AreEqual(5, hand.CountFree(CardCategory.Functional));
        }

        [Test]
        public void CountFree_AfterRemoval_RestoresCapacity()
        {
            var hand = CreateHand();
            var card = CreateCard(CardCategory.Defense, soul);
            hand.Add(card);

            hand.Remove(card);

            Assert.AreEqual(2, hand.CountFree(CardCategory.Defense));
        }

        [Test]
        public void CountFree_Tarot_Throws()
        {
            var hand = CreateHand();

            Assert.Throws<ArgumentException>(
                () => hand.CountFree(CardCategory.Tarot));
        }

        private static PlayerHand CreateHand()
        {
            return new PlayerHand(2, 2, 5);
        }

        private CardInstance CreateCard(CardCategory category, Character owner)
        {
            var definition = new FakeCardDefinition("card_test", category, owner.Type);
            return factory.Create(definition, owner);
        }
    }
}