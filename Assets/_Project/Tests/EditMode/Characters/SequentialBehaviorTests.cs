using System;
using System.Collections.Generic;
using NUnit.Framework;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Tests.Characters
{
    public class SequentialBehaviorTests
    {
        private static EnemyAction CreateAction(int countdownTurns)
        {
            return new EnemyAction(new IEffectDefinition[0], countdownTurns, CharacterType.Soul);
        }

        [Test]
        public void ChooseAction_SeveralActions_FollowsWrittenOrderAndWraps()
        {
            var first = CreateAction(1);
            var second = CreateAction(2);
            var behavior = new SequentialBehavior(new[] { first, second });

            Assert.AreSame(first, behavior.ChooseAction(null, null));
            Assert.AreSame(second, behavior.ChooseAction(null, null));
            Assert.AreSame(first, behavior.ChooseAction(null, null));
        }

        [Test]
        public void ChooseAction_SingleAction_RepeatsIt()
        {
            var only = CreateAction(3);
            var behavior = new SequentialBehavior(new[] { only });

            Assert.AreSame(only, behavior.ChooseAction(null, null));
            Assert.AreSame(only, behavior.ChooseAction(null, null));
        }

        [Test]
        public void ChooseAction_NoActions_ReturnsNull()
        {
            var behavior = new SequentialBehavior(new EnemyAction[0]);

            Assert.IsNull(behavior.ChooseAction(null, null));
        }

        [Test]
        public void ChooseAction_SourceListChanged_KeepsOriginalActions()
        {
            var original = CreateAction(1);
            var source = new List<EnemyAction> { original };
            var behavior = new SequentialBehavior(source);

            source[0] = CreateAction(5);

            Assert.AreSame(original, behavior.ChooseAction(null, null));
        }

        [Test]
        public void Constructor_NullActions_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new SequentialBehavior(null));
        }
    }
}