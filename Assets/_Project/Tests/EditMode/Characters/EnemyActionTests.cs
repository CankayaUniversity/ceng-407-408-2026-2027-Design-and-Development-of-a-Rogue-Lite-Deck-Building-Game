using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using NUnit.Framework;

namespace Corpanimente.Tests.Characters
{
    public class EnemyActionTests
    {
        [Test]
        public void Constructor_ZeroCountdown_ThrowsArgumentOutOfRangeException()
        {
            var effects = Array.Empty<IEffectDefinition>();

            Assert.Throws<ArgumentOutOfRangeException>(
                () => new EnemyAction(effects, 0, CharacterType.Soul));
        }

        [Test]
        public void Constructor_SourceListChangedLater_EffectsUnchanged()
        {
            var effects = new List<IEffectDefinition>();
            var action = new EnemyAction(effects, 1, CharacterType.Soul);

            effects.Add(null);

            Assert.AreEqual(0, action.Effects.Count);
        }

        [TestCase(CharacterType.Soul)]
        [TestCase(CharacterType.Body)]
        [TestCase(CharacterType.Mind)]
        public void Constructor_GivenTargetCharacter_KeepsTargetCharacter(CharacterType target)
        {
            var action = new EnemyAction(Array.Empty<IEffectDefinition>(), 1, target);

            Assert.AreEqual(target, action.TargetCharacter);
        }

        [Test]
        public void Constructor_UndefinedTargetCharacter_ThrowsArgumentOutOfRangeException()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new EnemyAction(Array.Empty<IEffectDefinition>(), 1, (CharacterType)99));

            Assert.AreEqual("targetCharacter", exception.ParamName);
        }
    }
}