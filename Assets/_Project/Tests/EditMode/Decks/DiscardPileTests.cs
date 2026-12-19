using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Decks;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Decks
{
    public class DiscardPileTests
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
        public void Add_Card_IncreasesCount()
        {
            var discard = new DiscardPile();

            discard.Add(CreateCard());

            Assert.AreEqual(1, discard.Count);
        }

        [Test]
        public void Add_SameCardTwice_ThrowsAndChangesNothing()
        {
            var discard = new DiscardPile();
            var card = CreateCard();
            discard.Add(card);

            Assert.Throws<InvalidOperationException>(() => discard.Add(card));
            Assert.AreEqual(1, discard.Count);
        }

        [Test]
        public void Add_Null_Throws()
        {
            var discard = new DiscardPile();

            Assert.Throws<ArgumentNullException>(() => discard.Add(null));
        }

        [Test]
        public void TransferAllTo_EmptyDrawPile_MovesEveryCardExactlyOnce()
        {
            var discard = new DiscardPile();
            var drawPile = new DrawPile();
            var cards = new List<FunctionalCard> { CreateCard(), CreateCard(), CreateCard() };
            foreach (FunctionalCard card in cards)
            {
                discard.Add(card);
            }

            discard.TransferAllTo(drawPile);

            Assert.AreEqual(0, discard.Count);
            CollectionAssert.AreEqual(cards, DrawAll(drawPile));
        }

        [Test]
        public void TransferAllTo_EmptyDiscardPile_ChangesNothing()
        {
            var discard = new DiscardPile();
            var drawPile = new DrawPile();

            discard.TransferAllTo(drawPile);

            Assert.AreEqual(0, discard.Count);
            Assert.AreEqual(0, drawPile.Count);
        }

        [Test]
        public void TransferAllTo_DrawPileNotEmpty_ThrowsAndChangesNothing()
        {
            var discard = new DiscardPile();
            var drawPile = new DrawPile();
            drawPile.Receive(new[] { CreateCard() });
            discard.Add(CreateCard());
            discard.Add(CreateCard());

            Assert.Throws<InvalidOperationException>(() => discard.TransferAllTo(drawPile));
            Assert.AreEqual(2, discard.Count);
            Assert.AreEqual(1, drawPile.Count);
        }

        [Test]
        public void TransferAllTo_Null_Throws()
        {
            var discard = new DiscardPile();

            Assert.Throws<ArgumentNullException>(() => discard.TransferAllTo(null));
        }

        [Test]
        public void TryDraw_EmptyDrawPile_DoesNotTakeFromDiscardPile()
        {
            var discard = new DiscardPile();
            var drawPile = new DrawPile();
            discard.Add(CreateCard());
            discard.Add(CreateCard());

            FunctionalCard drawn = drawPile.TryDraw();

            Assert.IsNull(drawn);
            Assert.AreEqual(2, discard.Count);
            Assert.AreEqual(0, drawPile.Count);
        }

        [Test]
        public void PileMembers_CardTypes_AreFunctionalCardsOnly()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo receive = typeof(DrawPile).GetMethod("Receive", flags);
            MethodInfo tryDraw = typeof(DrawPile).GetMethod("TryDraw", flags);
            MethodInfo add = typeof(DiscardPile).GetMethod("Add", flags);

            Assert.AreEqual(typeof(IReadOnlyList<FunctionalCard>), receive.GetParameters()[0].ParameterType);
            Assert.AreEqual(typeof(FunctionalCard), tryDraw.ReturnType);
            Assert.AreEqual(typeof(FunctionalCard), add.GetParameters()[0].ParameterType);
        }

        private FunctionalCard CreateCard()
        {
            var definition = new FakeCardDefinition("card_functional", CardCategory.Functional, CharacterType.Soul);
            return (FunctionalCard)factory.Create(definition, soul);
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
    }
}