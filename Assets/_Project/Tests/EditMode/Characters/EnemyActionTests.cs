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
                () => new EnemyAction(effects, 0));
        }

        [Test]
        public void Constructor_SourceListChangedLater_EffectsUnchanged()
        {
            var effects = new List<IEffectDefinition>();
            var action = new EnemyAction(effects, 1);

            effects.Add(null);

            Assert.AreEqual(0, action.Effects.Count);
        }
    }
}