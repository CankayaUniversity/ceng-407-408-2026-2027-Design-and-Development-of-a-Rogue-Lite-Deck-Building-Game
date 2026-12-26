using System;
using System.Linq;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Decks;
using Corpanimente.Rules.Effects;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Effects
{
    public class DefenseCalculatorTests
    {
        private DefenseCalculator calculator;
        private SlotArea slots;
        private Character soul;
        private Character body;
        private IDamageType physical;
        private IDamageType magical;

        [SetUp]
        public void SetUp()
        {
            calculator = new DefenseCalculator();
            slots = new SlotArea(3, 3, 3);
            soul = new Character(CharacterType.Soul, 100);
            body = new Character(CharacterType.Body, 100);
            physical = new FakeDamageType("damage_physical");
            magical = new FakeDamageType("damage_magical");
        }

        [Test]
        public void GetDamageEffect_NoArmor_KeepsDamage()
        {
            var damage = Damage(30, physical);

            var result = calculator.GetDamageEffect(damage, soul, slots);

            Assert.AreEqual(30, result.Amount);
        }

        [TestCase(50, 20)]
        [TestCase(100, 15)]
        [TestCase(200, 10)]
        public void GetDamageEffect_MatchingArmor_ReducesDamage(
            int armor, int expectedDamage)
        {
            PlaceDefense(soul, armor, physical);
            var damage = Damage(30, physical);

            var result = calculator.GetDamageEffect(damage, soul, slots);

            Assert.AreEqual(expectedDamage, result.Amount);
        }

        [Test]
        public void GetDamageEffect_TwoDefenseCards_StacksArmor()
        {
            PlaceDefense(soul, 50, physical);
            PlaceDefense(soul, 50, physical);

            var result = calculator.GetDamageEffect(
                Damage(30, physical), soul, slots);

            Assert.AreEqual(15, result.Amount);
        }

        [Test]
        public void GetDamageEffect_DifferentOwner_ChangesNothing()
        {
            PlaceDefense(body, 100, physical);

            var result = calculator.GetDamageEffect(
                Damage(30, physical), soul, slots);

            Assert.AreEqual(30, result.Amount);
        }

        [Test]
        public void GetDamageEffect_DifferentDamageType_ChangesNothing()
        {
            PlaceDefense(soul, 100, magical);

            var result = calculator.GetDamageEffect(
                Damage(30, physical), soul, slots);

            Assert.AreEqual(30, result.Amount);
        }

        [Test]
        public void GetDamageEffect_CardInHand_ChangesNothing()
        {
            var hand = new PlayerHand(3, 3, 3);
            var card = CreateDefense(soul, 100, physical);

            hand.Add(card);

            var result = calculator.GetDamageEffect(
                Damage(30, physical), soul, slots);

            Assert.IsTrue(hand.Contains(card));
            Assert.AreEqual(30, result.Amount);
        }

        [Test]
        public void GetDamageEffect_MixedArmor_CountsOnlyMatchingCards()
        {
            PlaceDefense(soul, 50, physical);
            PlaceDefense(body, 100, physical);
            PlaceDefense(soul, 100, magical);

            var result = calculator.GetDamageEffect(
                Damage(30, physical), soul, slots);

            Assert.AreEqual(20, result.Amount);
        }

        [Test]
        public void GetDamageEffect_HalfValue_RoundsUp()
        {
            PlaceDefense(soul, 100, physical);

            var result = calculator.GetDamageEffect(
                Damage(5, physical), soul, slots);

            Assert.AreEqual(3, result.Amount);
        }

        [Test]
        public void GetDamageEffect_WithArmor_KeepsOriginalEffect()
        {
            PlaceDefense(soul, 50, physical);
            var damage = Damage(30, physical);

            var result = calculator.GetDamageEffect(damage, soul, slots);

            Assert.AreEqual(30, damage.Amount);
            Assert.AreEqual(20, result.Amount);
            Assert.AreSame(physical, result.DamageType);
            Assert.AreEqual(EffectKind.Damage, result.Kind);
        }

        [Test]
        public void GetDamageEffect_DefenseCard_RemainsInSlot()
        {
            var card = PlaceDefense(soul, 50, physical);
            var slot = slots.Slots.First(item => item.Occupant == card);

            calculator.GetDamageEffect(Damage(30, physical), soul, slots);

            Assert.AreSame(card, slot.Occupant);
        }

        [Test]
        public void GetDamageEffect_RemovedCard_StopsProvidingArmor()
        {
            var card = PlaceDefense(soul, 50, physical);
            var slot = slots.Slots.First(item => item.Occupant == card);

            slots.TryRemove(slot);

            var result = calculator.GetDamageEffect(
                Damage(30, physical), soul, slots);

            Assert.AreEqual(30, result.Amount);
        }

        [Test]
        public void GetDamageEffect_NotDamage_Throws()
        {
            var heal = new FakeEffectDefinition(EffectKind.Heal, 10);

            Assert.Throws<ArgumentException>(
                () => calculator.GetDamageEffect(heal, soul, slots));
        }

        [Test]
        public void GetDamageEffect_NullArgument_Throws()
        {
            var damage = Damage(30, physical);

            Assert.Throws<ArgumentNullException>(
                () => calculator.GetDamageEffect(null, soul, slots));

            Assert.Throws<ArgumentNullException>(
                () => calculator.GetDamageEffect(damage, null, slots));

            Assert.Throws<ArgumentNullException>(
                () => calculator.GetDamageEffect(damage, soul, null));
        }

        private static IEffectDefinition Damage(
            int amount, IDamageType damageType)
        {
            return new FakeEffectDefinition(
                EffectKind.Damage, amount, damageType);
        }

        private static BaseCard CreateDefense(
            Character owner, int armor, IDamageType damageType)
        {
            var properties = new CardProperties(
                Array.Empty<(PropertyKey, int)>());

            var effects = new IEffectDefinition[]
            {
                new FakeEffectDefinition(
                    EffectKind.Armor, armor, damageType)
            };

            var definition = new FakeCardDefinition(
                "card_defense",
                CardCategory.Defense,
                properties,
                effects,
                owner.Type);

            return new BaseCard(
                "card_defense#" + Guid.NewGuid().ToString("N"),
                definition,
                owner);
        }

        private BaseCard PlaceDefense(
            Character owner, int armor, IDamageType damageType)
        {
            var card = CreateDefense(owner, armor, damageType);

            CardSlot emptySlot = slots.Slots.First(
                slot => slot.Type == SlotType.Defense && slot.IsEmpty);

            Assert.IsTrue(slots.TryPlace(card, emptySlot));

            return card;
        }
    }
}