using Corpanimente.Rules.Characters;
using NUnit.Framework;

namespace Corpanimente.Tests.Characters
{
    public class EnemyHealthBarsTests
    {
        [Test]
        public void Constructor_CreatesThreeIndependentHealthBars()
        {
            var bars = new EnemyHealthBars(10, 20, 30);

            Assert.AreEqual(10, bars.GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(20, bars.GetHealth(CharacterType.Body).Current);
            Assert.AreEqual(30, bars.GetHealth(CharacterType.Mind).Current);
            Assert.IsTrue(bars.IsAlive);
        }

        [Test]
        public void TakeDamage_OnlyChangesSelectedBar()
        {
            var bars = new EnemyHealthBars(10, 20, 30);

            bars.GetHealth(CharacterType.Body).TakeDamage(5);

            Assert.AreEqual(10, bars.GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(15, bars.GetHealth(CharacterType.Body).Current);
            Assert.AreEqual(30, bars.GetHealth(CharacterType.Mind).Current);
        }

        [Test]
        public void ExcessDamage_DoesNotCarryOverToOtherBars()
        {
            var bars = new EnemyHealthBars(10, 20, 30);

            bars.GetHealth(CharacterType.Soul).TakeDamage(100);

            Assert.AreEqual(0, bars.GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(20, bars.GetHealth(CharacterType.Body).Current);
            Assert.AreEqual(30, bars.GetHealth(CharacterType.Mind).Current);
        }

        [Test]
        public void IsAlive_OneEmptyBar_ReturnsTrue()
        {
            var bars = new EnemyHealthBars(10, 20, 30);

            bars.GetHealth(CharacterType.Soul).TakeDamage(10);

            Assert.IsTrue(bars.IsAlive);
        }

        [Test]
        public void IsAlive_TwoEmptyBars_ReturnsTrue()
        {
            var bars = new EnemyHealthBars(10, 20, 30);

            bars.GetHealth(CharacterType.Soul).TakeDamage(10);
            bars.GetHealth(CharacterType.Body).TakeDamage(20);

            Assert.IsTrue(bars.IsAlive);
        }

        [Test]
        public void IsAlive_AllBarsEmpty_ReturnsFalse()
        {
            var bars = new EnemyHealthBars(10, 20, 30);

            bars.GetHealth(CharacterType.Soul).TakeDamage(10);
            bars.GetHealth(CharacterType.Body).TakeDamage(20);
            bars.GetHealth(CharacterType.Mind).TakeDamage(30);

            Assert.IsFalse(bars.IsAlive);
        }
    }
}