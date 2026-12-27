using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using NUnit.Framework;

namespace Corpanimente.Tests.Cards
{
    public class CardPropertiesTests
    {
        [Test]
        public void Constructor_NullEntries_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new CardProperties(null));
        }

        [Test]
        public void Constructor_DuplicateKey_Throws()
        {
            var entries = new[]
            {
                (PropertyKey.DurationTurns, 2),
                (PropertyKey.DurationTurns, 3)
            };

            Assert.Throws<ArgumentException>(() => new CardProperties(entries));
        }

        [Test]
        public void Constructor_SourceChangedLater_KeepsOriginalValue()
        {
            var entries = new List<(PropertyKey Key, int Value)> { (PropertyKey.DurationTurns, 2) };
            var properties = new CardProperties(entries);

            entries[0] = (PropertyKey.DurationTurns, 9);

            Assert.AreEqual(2, properties.Get(PropertyKey.DurationTurns));
        }

        [Test]
        public void Get_ExistingKey_ReturnsValue()
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, 1) });

            Assert.AreEqual(1, properties.Get(PropertyKey.AttacksPerTurn));
        }

        [Test]
        public void Get_MissingKey_Throws()
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, 1) });

            Assert.Throws<ArgumentException>(() => properties.Get(PropertyKey.DurationTurns));
        }

        [Test]
        public void With_ExistingKey_ReturnsNewValue()
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, 2) });

            CardProperties upgraded = properties.With(PropertyKey.DurationTurns, 3);

            Assert.AreEqual(3, upgraded.Get(PropertyKey.DurationTurns));
        }

        [Test]
        public void With_ExistingKey_LeavesOriginalUnchanged()
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, 2) });

            properties.With(PropertyKey.DurationTurns, 3);

            Assert.AreEqual(2, properties.Get(PropertyKey.DurationTurns));
        }

        [Test]
        public void With_MissingKey_Throws()
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, 1) });

            Assert.Throws<ArgumentException>(() => properties.With(PropertyKey.DurationTurns, 3));
        }

        [Test]
        public void Contains_ExistingKeyWithValueZero_ReturnsTrue()
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, 0) });

            Assert.IsTrue(properties.Contains(PropertyKey.AttacksPerTurn));
        }

        [Test]
        public void Contains_MissingKey_ReturnsFalse()
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, 1) });

            Assert.IsFalse(properties.Contains(PropertyKey.DurationTurns));
        }
    }
}