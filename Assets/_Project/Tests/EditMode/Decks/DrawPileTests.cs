using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Decks;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Decks
{
    public class DrawPileTests
    {
        private CardFactory factory;
        private Character soul;

        [SetUp]
        public void SetUp()
        {
            factory = new CardFactory();
            soul = new Character(CharacterType.Soul, 10);
        }

        [Test]
        public void TryDraw_EmptyPile_ReturnsNull()
        {
            var pile = new DrawPile();

            Assert.IsNull(pile.TryDraw());
        }

        [Test]
        public void Peek_EmptyPile_ReturnsNull()
        {
            var pile = new DrawPile();

            Assert.IsNull(pile.Peek());
        }

        [Test]
        public void Peek_CardsInPile_ReturnsTopCardAndKeepsIt()
        {
            var pile = new DrawPile();
            var cards = CreateCards(factory, 2);
            pile.Receive(cards);

            FunctionalCard top = pile.Peek();

            Assert.AreSame(cards[0], top);
            CollectionAssert.AreEqual(cards, DrawAll(pile));
        }

        [Test]
        public void Receive_Cards_IncreasesCount()
        {
            var pile = new DrawPile();

            pile.Receive(CreateCards(factory, 3));

            Assert.AreEqual(3, pile.Count);
        }

        [Test]
        public void TryDraw_AfterReceive_ReturnsCardsInReceivedOrder()
        {
            var pile = new DrawPile();
            var cards = CreateCards(factory, 3);
            pile.Receive(cards);

            List<FunctionalCard> drawn = DrawAll(pile);

            CollectionAssert.AreEqual(cards, drawn);
            Assert.AreEqual(0, pile.Count);
        }

        [Test]
        public void Receive_Null_Throws()
        {
            var pile = new DrawPile();

            Assert.Throws<ArgumentNullException>(() => pile.Receive(null));
        }

        [Test]
        public void Receive_ListWithNullCard_ThrowsAndChangesNothing()
        {
            var pile = new DrawPile();
            var cards = new List<FunctionalCard> { CreateCard(factory), null };

            Assert.Throws<ArgumentException>(() => pile.Receive(cards));
            Assert.AreEqual(0, pile.Count);
        }

        [Test]
        public void Receive_CardAlreadyInPile_ThrowsAndChangesNothing()
        {
            var pile = new DrawPile();
            var card = CreateCard(factory);
            pile.Receive(new[] { card });

            Assert.Throws<InvalidOperationException>(() => pile.Receive(new[] { CreateCard(factory), card }));
            Assert.AreEqual(1, pile.Count);
        }

        [Test]
        public void Receive_SameCardTwiceInList_ThrowsAndChangesNothing()
        {
            var pile = new DrawPile();
            var card = CreateCard(factory);

            Assert.Throws<InvalidOperationException>(() => pile.Receive(new[] { card, card }));
            Assert.AreEqual(0, pile.Count);
        }

        [Test]
        public void Shuffle_SameSeed_GivesSameOrder()
        {
            var first = new DrawPile();
            var second = new DrawPile();
            first.Receive(CreateCards(new CardFactory(), 10));
            second.Receive(CreateCards(new CardFactory(), 10));

            first.Shuffle(new SeededRandom(42));
            second.Shuffle(new SeededRandom(42));

            CollectionAssert.AreEqual(IdsOf(DrawAll(first)), IdsOf(DrawAll(second)));
        }

        [Test]
        public void Shuffle_AnyOrder_KeepsEveryCardExactlyOnce()
        {
            var pile = new DrawPile();
            var cards = CreateCards(factory, 10);
            pile.Receive(cards);

            pile.Shuffle(new SeededRandom(42));

            CollectionAssert.AreEquivalent(cards, DrawAll(pile));
        }

        [Test]
        public void Shuffle_NullRandom_Throws()
        {
            var pile = new DrawPile();

            Assert.Throws<ArgumentNullException>(() => pile.Shuffle(null));
        }

        private FunctionalCard CreateCard(CardFactory cardFactory)
        {
            var definition = new FakeCardDefinition("card_functional", CardCategory.Functional, CharacterType.Soul);
            return (FunctionalCard)cardFactory.Create(definition, soul);
        }

        private List<FunctionalCard> CreateCards(CardFactory cardFactory, int count)
        {
            var cards = new List<FunctionalCard>();
            for (int i = 0; i < count; i++)
            {
                cards.Add(CreateCard(cardFactory));
            }

            return cards;
        }

        private static List<FunctionalCard> DrawAll(DrawPile pile)
        {
            var drawn = new List<FunctionalCard>();
            FunctionalCard card;
            while ((card = pile.TryDraw()) != null)
            {
                drawn.Add(card);
            }

            return drawn;
        }

        private static List<string> IdsOf(List<FunctionalCard> cards)
        {
            return cards.Select(card => card.InstanceId).ToList();
        }
    }
}