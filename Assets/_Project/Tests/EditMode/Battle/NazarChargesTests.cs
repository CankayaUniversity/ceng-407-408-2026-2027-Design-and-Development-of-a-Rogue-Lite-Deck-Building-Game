using System;
using Corpanimente.Rules.Characters;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    public class NazarChargesTests
    {
        [Test]
        public void NewEnemyStartsWithZeroNazarCharges()
        {
            var enemy = new Enemy(
                new FakeEnemyDefinition("enemy", 10));

            Assert.That(enemy.Nazar.Count, Is.Zero);
        }

        [Test]
        public void AddingChargesIncreasesCount()
        {
            var enemy = new Enemy(
                new FakeEnemyDefinition("enemy", 10));

            enemy.Nazar.Add(3);

            Assert.That(enemy.Nazar.Count, Is.EqualTo(3));
        }

        [Test]
        public void AddingChargesSeveralTimesAccumulatesThem()
        {
            var enemy = new Enemy(
                new FakeEnemyDefinition("enemy", 10));

            enemy.Nazar.Add(2);
            enemy.Nazar.Add(3);

            Assert.That(enemy.Nazar.Count, Is.EqualTo(5));
        }

        [Test]
        public void EnemiesHaveIndependentNazarCharges()
        {
            var definition = new FakeEnemyDefinition("enemy", 10);
            var first = new Enemy(definition);
            var second = new Enemy(definition);

            first.Nazar.Add(4);

            Assert.That(first.Nazar.Count, Is.EqualTo(4));
            Assert.That(second.Nazar.Count, Is.Zero);
        }

        [Test]
        public void AddingZeroDoesNotChangeCharges()
        {
            var charges = new NazarCharges();

            charges.Add(3);
            charges.Add(0);

            Assert.That(charges.Count, Is.EqualTo(3));
        }

        [Test]
        public void NegativeAmountIsRejectedWithoutChangingCharges()
        {
            var charges = new NazarCharges();

            charges.Add(2);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => charges.Add(-3));

            Assert.That(charges.Count, Is.EqualTo(2));
        }
    }
}