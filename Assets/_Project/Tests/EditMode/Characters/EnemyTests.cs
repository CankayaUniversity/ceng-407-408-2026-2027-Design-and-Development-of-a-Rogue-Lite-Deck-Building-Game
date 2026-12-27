using System;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Characters
{
    public class EnemyTests
    {
        private static EnemyAction CreateAction(int countdownTurns)
        {
            return new EnemyAction(new IEffectDefinition[0], countdownTurns, CharacterType.Soul);
        }

        private static Enemy CreateEnemy(params EnemyAction[] actions)
        {
            return new Enemy(new FakeEnemyDefinition("enemy_test", 20, actions));
        }

        [Test]
        public void Constructor_GivenDefinition_StartsWithFullHealth()
        {
            var definition = new FakeEnemyDefinition("enemy_test", 20);

            var enemy = new Enemy(definition);

            Assert.AreSame(definition, enemy.Definition);
            Assert.AreEqual(20, enemy.GetHealth(CharacterType.Soul).Maximum);
            Assert.AreEqual(20, enemy.GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void Constructor_NullDefinition_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new Enemy(null));
        }

        [Test]
        public void Health_OfTwoEnemiesWithSameDefinition_IsSeparate()
        {
            var definition = new FakeEnemyDefinition("enemy_test", 20);
            var first = new Enemy(definition);
            var second = new Enemy(definition);

            first.GetHealth(CharacterType.Soul).TakeDamage(5);

            Assert.AreEqual(15, first.GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(20, second.GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ChooseNextAction_FirstCall_SetsActionAndCountdown()
        {
            var first = CreateAction(3);
            var enemy = CreateEnemy(first, CreateAction(1));

            enemy.ChooseNextAction(null, null);

            Assert.AreSame(first, enemy.NextAction);
            Assert.AreEqual(3, enemy.TurnsUntilAction);
        }

        [Test]
        public void ChooseNextAction_SecondCall_MovesToNextAction()
        {
            var second = CreateAction(5);
            var enemy = CreateEnemy(CreateAction(3), second);
            enemy.ChooseNextAction(null, null);

            enemy.ChooseNextAction(null, null);

            Assert.AreSame(second, enemy.NextAction);
            Assert.AreEqual(5, enemy.TurnsUntilAction);
        }

        [Test]
        public void ChooseNextAction_SeveralCalls_ReadsDefinitionOnce()
        {
            var definition = new FakeEnemyDefinition("enemy_test", 20, CreateAction(1), CreateAction(2));
            var enemy = new Enemy(definition);

            enemy.ChooseNextAction(null, null);
            enemy.ChooseNextAction(null, null);
            enemy.ChooseNextAction(null, null);

            Assert.AreEqual(1, definition.ActionsReadCount);
        }

        [Test]
        public void AdvanceCountdown_BeforeZero_LowersByOneAndReturnsFalse()
        {
            var enemy = CreateEnemy(CreateAction(3));
            enemy.ChooseNextAction(null, null);

            bool acts = enemy.AdvanceCountdown();

            Assert.IsFalse(acts);
            Assert.AreEqual(2, enemy.TurnsUntilAction);
        }

        [Test]
        public void AdvanceCountdown_ReachesZero_ReturnsTrue()
        {
            var enemy = CreateEnemy(CreateAction(2));
            enemy.ChooseNextAction(null, null);

            Assert.IsFalse(enemy.AdvanceCountdown());
            Assert.IsTrue(enemy.AdvanceCountdown());
            Assert.AreEqual(0, enemy.TurnsUntilAction);
        }

        [Test]
        public void AdvanceCountdown_AfterZero_Throws()
        {
            var enemy = CreateEnemy(CreateAction(1));
            enemy.ChooseNextAction(null, null);
            enemy.AdvanceCountdown();

            Assert.Throws<InvalidOperationException>(() => enemy.AdvanceCountdown());
        }

        [Test]
        public void AdvanceCountdown_NoActions_ReturnsFalse()
        {
            var enemy = CreateEnemy();
            enemy.ChooseNextAction(null, null);

            Assert.IsNull(enemy.NextAction);
            Assert.IsFalse(enemy.AdvanceCountdown());
        }
    }
}