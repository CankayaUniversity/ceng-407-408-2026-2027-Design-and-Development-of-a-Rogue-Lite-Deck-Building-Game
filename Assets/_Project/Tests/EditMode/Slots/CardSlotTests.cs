using System;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Slots
{
    public class CardSlotTests
    {
        private CardFactory factory;

        [SetUp]
        public void SetUp()
        {
            factory = new CardFactory();
        }

        private CardInstance CreateAttackCard()
        {
            var definition = new FakeCardDefinition("card_test_attack", CardCategory.Attack, CharacterType.Soul);
            var owner = new Character(CharacterType.Soul, 10);
            return factory.Create(definition, owner);
        }

        [Test]
        public void Constructor_GivenType_KeepsType()
        {
            var slot = new CardSlot(SlotType.Defense);

            Assert.AreEqual(SlotType.Defense, slot.Type);
        }

        [Test]
        public void Constructor_NewSlot_IsEmpty()
        {
            var slot = new CardSlot(SlotType.Attack);

            Assert.IsTrue(slot.IsEmpty);
            Assert.IsNull(slot.Occupant);
        }

        [Test]
        public void Constructor_UndefinedType_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CardSlot((SlotType)99));
        }

        [Test]
        public void Assign_EmptySlot_SetsOccupant()
        {
            var slot = new CardSlot(SlotType.Attack);
            var card = CreateAttackCard();

            slot.Assign(card);

            Assert.AreSame(card, slot.Occupant);
            Assert.IsFalse(slot.IsEmpty);
        }

        [Test]
        public void Assign_OccupiedSlot_ThrowsAndKeepsOccupant()
        {
            var slot = new CardSlot(SlotType.Attack);
            var first = CreateAttackCard();
            var second = CreateAttackCard();
            slot.Assign(first);

            Assert.Throws<InvalidOperationException>(() => slot.Assign(second));
            Assert.AreSame(first, slot.Occupant);
        }

        [Test]
        public void Assign_NullCard_Throws()
        {
            var slot = new CardSlot(SlotType.Attack);

            Assert.Throws<ArgumentNullException>(() => slot.Assign(null));
            Assert.IsTrue(slot.IsEmpty);
        }

        [Test]
        public void Clear_OccupiedSlot_EmptiesSlot()
        {
            var slot = new CardSlot(SlotType.Attack);
            slot.Assign(CreateAttackCard());

            slot.Clear();

            Assert.IsTrue(slot.IsEmpty);
            Assert.IsNull(slot.Occupant);
        }

        [Test]
        public void Clear_EmptySlot_Throws()
        {
            var slot = new CardSlot(SlotType.Attack);

            Assert.Throws<InvalidOperationException>(() => slot.Clear());
        }
    }
}