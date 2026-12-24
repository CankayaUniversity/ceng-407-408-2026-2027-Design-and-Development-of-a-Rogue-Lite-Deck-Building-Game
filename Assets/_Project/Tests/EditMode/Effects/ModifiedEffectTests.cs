using System;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Effects;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Effects
{
    public class ModifiedEffectTests
    {
        [Test]
        public void Amount_GivenAmount_ReplacesOriginalAmount()
        {
            var original = new FakeEffectDefinition(EffectKind.Damage, 4);

            var modified = new ModifiedEffect(original, 7);

            Assert.AreEqual(7, modified.Amount);
        }

        [Test]
        public void OtherValues_OfOriginal_StayTheSame()
        {
            // No value here is the default of its type, so a property that is not passed on is noticed.
            var damageType = new FakeDamageType("damage_test");
            var original = new FakeEffectDefinition(
                EffectKind.Heal,
                4,
                damageType,
                EffectTrigger.EachTurn,
                actsInEnemyTurn: true,
                scope: ModifierScope.OwnerAttackCards);

            var modified = new ModifiedEffect(original, 7);

            Assert.AreEqual(EffectKind.Heal, modified.Kind);
            Assert.AreEqual(EffectTrigger.EachTurn, modified.Trigger);
            Assert.AreSame(damageType, modified.DamageType);
            Assert.IsTrue(modified.ActsInEnemyTurn);
            Assert.AreEqual(ModifierScope.OwnerAttackCards, modified.Scope);
        }

        [Test]
        public void Constructor_NullOriginal_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new ModifiedEffect(null, 7));
        }
    }
}