using System;
using System.Linq;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Effects;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Effects
{
    public class AttackCalculatorTests
    {
        private AttackCalculator calculator;
        private SlotArea slots;
        private Character soul;
        private Character body;

        [SetUp]
        public void SetUp()
        {
            calculator = new AttackCalculator();
            slots = new SlotArea(3, 3, 3);
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
        }

        // Attack count

        [Test]
        public void GetAttackCount_NoModifiers_ReturnsCardValue()
        {
            BaseCard attack = CreateAttack(soul, 2);

            Assert.AreEqual(2, calculator.GetAttackCount(attack, slots));
        }

        [Test]
        public void GetAttackCount_SeveralModifiers_AddsAll()
        {
            BaseCard attack = CreateAttack(soul, 1);
            PlaceActive(soul, AddAttacks(1), AddAttacks(2));
            PlaceActive(body, AddAttacks(3));

            Assert.AreEqual(7, calculator.GetAttackCount(attack, slots));
        }

        [Test]
        public void GetAttackCount_AddDamageModifier_ChangesNothing()
        {
            BaseCard attack = CreateAttack(soul, 1);
            PlaceActive(soul, AddDamage(5));

            Assert.AreEqual(1, calculator.GetAttackCount(attack, slots));
        }

        // Damage

        [Test]
        public void GetDamageEffect_NoModifiers_KeepsAmount()
        {
            BaseCard attack = CreateAttack(soul);

            Assert.AreEqual(4, calculator.GetDamageEffect(Damage(4), attack, slots).Amount);
        }

        [Test]
        public void GetDamageEffect_SeveralModifiers_AddsAll()
        {
            BaseCard attack = CreateAttack(soul);
            PlaceActive(soul, AddDamage(1), AddDamage(2));
            PlaceActive(body, AddDamage(3));

            Assert.AreEqual(10, calculator.GetDamageEffect(Damage(4), attack, slots).Amount);
        }

        [Test]
        public void GetDamageEffect_AddAttacksModifier_ChangesNothing()
        {
            BaseCard attack = CreateAttack(soul);
            PlaceActive(soul, AddAttacks(5));

            Assert.AreEqual(4, calculator.GetDamageEffect(Damage(4), attack, slots).Amount);
        }

        [Test]
        public void GetDamageEffect_WithModifier_KeepsDamageType()
        {
            var damageType = new FakeDamageType("damage_test");
            var effect = new FakeEffectDefinition(EffectKind.Damage, 4, damageType);
            BaseCard attack = CreateAttack(soul);
            PlaceActive(soul, AddDamage(1));

            IEffectDefinition result = calculator.GetDamageEffect(effect, attack, slots);

            Assert.AreEqual(EffectKind.Damage, result.Kind);
            Assert.AreSame(damageType, result.DamageType);
        }

        // Scope

        [Test]
        public void Scope_OwnerAttackCards_ChangesOnlySameOwner()
        {
            PlaceActive(soul, AddDamage(3, ModifierScope.OwnerAttackCards));

            Assert.AreEqual(7, calculator.GetDamageEffect(Damage(4), CreateAttack(soul), slots).Amount);
            Assert.AreEqual(4, calculator.GetDamageEffect(Damage(4), CreateAttack(body), slots).Amount);
        }

        [Test]
        public void Scope_AllAttackCards_ChangesEveryOwner()
        {
            PlaceActive(soul, AddDamage(3, ModifierScope.AllAttackCards));

            Assert.AreEqual(7, calculator.GetDamageEffect(Damage(4), CreateAttack(soul), slots).Amount);
            Assert.AreEqual(7, calculator.GetDamageEffect(Damage(4), CreateAttack(body), slots).Amount);
        }

        // Which functional cards count

        [Test]
        public void Modifier_CardNotActive_ChangesNothing()
        {
            BaseCard attack = CreateAttack(soul, 1);
            Place(soul, AddDamage(3), AddAttacks(2));

            Assert.AreEqual(4, calculator.GetDamageEffect(Damage(4), attack, slots).Amount);
            Assert.AreEqual(1, calculator.GetAttackCount(attack, slots));
        }

        [Test]
        public void Modifier_CardRemovedFromSlot_ChangesNothing()
        {
            BaseCard attack = CreateAttack(soul, 1);
            FunctionalCard functional = PlaceActive(soul, AddDamage(3), AddAttacks(2));

            // The card stays active here, so only leaving the slot can stop it.
            slots.TryRemove(slots.Slots.First(slot => slot.Occupant == functional));

            Assert.IsTrue(functional.IsActive);
            Assert.AreEqual(4, calculator.GetDamageEffect(Damage(4), attack, slots).Amount);
            Assert.AreEqual(1, calculator.GetAttackCount(attack, slots));
        }

        // Nothing is changed permanently

        [Test]
        public void Calculation_WithModifiers_LeavesEffectAndCardUnchanged()
        {
            IEffectDefinition effect = Damage(4);
            BaseCard attack = CreateAttack(soul, 1);
            PlaceActive(soul, AddDamage(3), AddAttacks(2));

            calculator.GetDamageEffect(effect, attack, slots);
            calculator.GetAttackCount(attack, slots);

            Assert.AreEqual(4, effect.Amount);
            Assert.AreEqual(1, attack.Properties.Get(PropertyKey.AttacksPerTurn));
        }

        // Invalid arguments

        [TestCase(EffectKind.Heal)]
        [TestCase(EffectKind.AddDamage)]
        public void GetDamageEffect_NotDamage_Throws(EffectKind kind)
        {
            var effect = new FakeEffectDefinition(kind, 4);
            BaseCard attack = CreateAttack(soul);

            Assert.Throws<ArgumentException>(() => calculator.GetDamageEffect(effect, attack, slots));
        }

        [Test]
        public void GetDamageEffect_NullArgument_Throws()
        {
            IEffectDefinition effect = Damage(4);
            BaseCard attack = CreateAttack(soul);

            Assert.Throws<ArgumentNullException>(() => calculator.GetDamageEffect(null, attack, slots));
            Assert.Throws<ArgumentNullException>(() => calculator.GetDamageEffect(effect, null, slots));
            Assert.Throws<ArgumentNullException>(() => calculator.GetDamageEffect(effect, attack, null));
        }

        [Test]
        public void GetAttackCount_NullArgument_Throws()
        {
            BaseCard attack = CreateAttack(soul);

            Assert.Throws<ArgumentNullException>(() => calculator.GetAttackCount(null, slots));
            Assert.Throws<ArgumentNullException>(() => calculator.GetAttackCount(attack, null));
        }

        // Helpers

        private static IEffectDefinition Damage(int amount)
        {
            return new FakeEffectDefinition(EffectKind.Damage, amount);
        }

        private static IEffectDefinition AddDamage(int amount, ModifierScope scope = ModifierScope.AllAttackCards)
        {
            return new FakeEffectDefinition(EffectKind.AddDamage, amount, scope: scope);
        }

        private static IEffectDefinition AddAttacks(int amount)
        {
            return new FakeEffectDefinition(EffectKind.AddAttacks, amount);
        }

        private static BaseCard CreateAttack(Character owner, int attacksPerTurn = 1)
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, attacksPerTurn) });
            var definition = new FakeCardDefinition("card_attack", CardCategory.Attack, properties, owner.Type);
            return new BaseCard("card_attack#1", definition, owner);
        }

        private FunctionalCard Place(Character owner, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, 3) });
            var definition = new FakeCardDefinition(
                "card_functional", CardCategory.Functional, properties, effects, owner.Type);
            var card = new FunctionalCard("card_functional#1", definition, owner);

            CardSlot emptySlot = slots.Slots.First(slot => slot.Type == SlotType.Functional && slot.IsEmpty);
            Assert.IsTrue(slots.TryPlace(card, emptySlot));
            return card;
        }

        private FunctionalCard PlaceActive(Character owner, params IEffectDefinition[] effects)
        {
            FunctionalCard card = Place(owner, effects);
            card.BeginActivation();
            return card;
        }
    }
}