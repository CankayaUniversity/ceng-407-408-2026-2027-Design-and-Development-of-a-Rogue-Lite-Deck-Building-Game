using System;
using System.Linq;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Slots
{
    public class SlotAreaTests
    {
        private CardFactory factory;
        private Character owner;
        private SlotArea area;

        [SetUp]
        public void SetUp()
        {
            factory = new CardFactory();
            owner = new Character(CharacterType.Soul, 10);
            area = new SlotArea(3, 3, 3);
        }

        private CardInstance CreateCard(CardCategory category)
        {
            var definition = new FakeCardDefinition("card_test", category, CharacterType.Soul);
            return factory.Create(definition, owner);
        }

        private static CardSlot GetSlot(SlotArea source, SlotType type, int index = 0)
        {
            return source.Slots.Where(slot => slot.Type == type).ElementAt(index);
        }

        [Test]
        public void Constructor_GivenCapacities_GroupsSlotsByType()
        {
            var small = new SlotArea(2, 1, 1);

            var expected = new[] { SlotType.Attack, SlotType.Attack, SlotType.Defense, SlotType.Functional };
            CollectionAssert.AreEqual(expected, small.Slots.Select(slot => slot.Type).ToArray());
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void Constructor_NegativeCapacity_Throws(int attack, int defense, int functional)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotArea(attack, defense, functional));
        }

        [Test]
        public void Constructor_ZeroCapacity_CreatesNoSlots()
        {
            var empty = new SlotArea(0, 0, 0);

            Assert.AreEqual(0, empty.Slots.Count);
        }

        [Test]
        public void GetCapacity_NewArea_ReturnsStartingCapacity()
        {
            var mixed = new SlotArea(3, 2, 1);

            Assert.AreEqual(3, mixed.GetCapacity(SlotType.Attack));
            Assert.AreEqual(2, mixed.GetCapacity(SlotType.Defense));
            Assert.AreEqual(1, mixed.GetCapacity(SlotType.Functional));
        }

        [Test]
        public void CountEmpty_AfterPlacing_DecreasesOnlyThatType()
        {
            area.TryPlace(CreateCard(CardCategory.Attack), GetSlot(area, SlotType.Attack));

            Assert.AreEqual(2, area.CountEmpty(SlotType.Attack));
            Assert.AreEqual(3, area.CountEmpty(SlotType.Defense));
            Assert.AreEqual(3, area.CountEmpty(SlotType.Functional));
            Assert.AreEqual(3, area.GetCapacity(SlotType.Attack));
        }

        [TestCase(CardCategory.Attack, SlotType.Attack)]
        [TestCase(CardCategory.Defense, SlotType.Defense)]
        [TestCase(CardCategory.Functional, SlotType.Functional)]
        public void TryPlace_MatchingSlot_PlacesCard(CardCategory category, SlotType type)
        {
            var card = CreateCard(category);
            var slot = GetSlot(area, type);

            bool placed = area.TryPlace(card, slot);

            Assert.IsTrue(placed);
            Assert.AreSame(card, slot.Occupant);
        }

        [Test]
        public void TryPlace_SlotOfAnotherType_ReturnsFalseAndKeepsSlotEmpty()
        {
            var slot = GetSlot(area, SlotType.Defense);

            bool placed = area.TryPlace(CreateCard(CardCategory.Attack), slot);

            Assert.IsFalse(placed);
            Assert.IsTrue(slot.IsEmpty);
        }

        [Test]
        public void TryPlace_Tarot_IsRejectedByEverySlot()
        {
            var tarot = CreateCard(CardCategory.Tarot);

            foreach (CardSlot slot in area.Slots)
            {
                Assert.IsFalse(area.TryPlace(tarot, slot));
                Assert.IsTrue(slot.IsEmpty);
            }
        }

        [Test]
        public void TryPlace_OccupiedSlot_ReturnsFalseAndKeepsOccupant()
        {
            var first = CreateCard(CardCategory.Attack);
            var slot = GetSlot(area, SlotType.Attack);
            area.TryPlace(first, slot);

            bool placed = area.TryPlace(CreateCard(CardCategory.Attack), slot);

            Assert.IsFalse(placed);
            Assert.AreSame(first, slot.Occupant);
        }

        [Test]
        public void TryPlace_TwoCardsOfSameOwner_BothStayInSlots()
        {
            var firstSlot = GetSlot(area, SlotType.Attack, 0);
            var secondSlot = GetSlot(area, SlotType.Attack, 1);

            Assert.IsTrue(area.TryPlace(CreateCard(CardCategory.Attack), firstSlot));
            Assert.IsTrue(area.TryPlace(CreateCard(CardCategory.Attack), secondSlot));

            Assert.AreSame(owner, firstSlot.Occupant.Owner);
            Assert.AreSame(owner, secondSlot.Occupant.Owner);
        }

        [Test]
        public void TryPlace_CardInAnotherSlot_ThrowsAndChangesNothing()
        {
            var card = CreateCard(CardCategory.Attack);
            var firstSlot = GetSlot(area, SlotType.Attack, 0);
            var secondSlot = GetSlot(area, SlotType.Attack, 1);
            area.TryPlace(card, firstSlot);

            Assert.Throws<InvalidOperationException>(() => area.TryPlace(card, secondSlot));
            Assert.AreSame(card, firstSlot.Occupant);
            Assert.IsTrue(secondSlot.IsEmpty);
        }

        [Test]
        public void TryPlace_CardInSameSlot_Throws()
        {
            var card = CreateCard(CardCategory.Attack);
            var slot = GetSlot(area, SlotType.Attack);
            area.TryPlace(card, slot);

            Assert.Throws<InvalidOperationException>(() => area.TryPlace(card, slot));
        }

        [Test]
        public void TryPlace_SlotOfAnotherArea_ThrowsAndKeepsSlotEmpty()
        {
            var otherSlot = GetSlot(new SlotArea(1, 0, 0), SlotType.Attack);

            Assert.Throws<ArgumentException>(() => area.TryPlace(CreateCard(CardCategory.Attack), otherSlot));
            Assert.IsTrue(otherSlot.IsEmpty);
        }

        [Test]
        public void TryPlace_NullArgument_Throws()
        {
            var card = CreateCard(CardCategory.Attack);
            var slot = GetSlot(area, SlotType.Attack);

            Assert.Throws<ArgumentNullException>(() => area.TryPlace(null, slot));
            Assert.Throws<ArgumentNullException>(() => area.TryPlace(card, null));
        }

        [Test]
        public void TryRemove_OccupiedSlot_ReturnsCardAndEmptiesSlot()
        {
            var card = CreateCard(CardCategory.Attack);
            var slot = GetSlot(area, SlotType.Attack);
            area.TryPlace(card, slot);

            var removed = area.TryRemove(slot);

            Assert.AreSame(card, removed);
            Assert.IsTrue(slot.IsEmpty);
        }

        [Test]
        public void TryRemove_EmptySlot_ReturnsNull()
        {
            Assert.IsNull(area.TryRemove(GetSlot(area, SlotType.Attack)));
        }

        [Test]
        public void TryRemove_SlotOfAnotherArea_ThrowsAndKeepsOccupant()
        {
            var otherArea = new SlotArea(1, 0, 0);
            var otherSlot = GetSlot(otherArea, SlotType.Attack);
            var card = CreateCard(CardCategory.Attack);
            otherArea.TryPlace(card, otherSlot);

            Assert.Throws<ArgumentException>(() => area.TryRemove(otherSlot));
            Assert.AreSame(card, otherSlot.Occupant);
        }

        [Test]
        public void TryRemove_NullSlot_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => area.TryRemove(null));
        }
    }
}