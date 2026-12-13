using System;
using NUnit.Framework;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Tests.Characters
{
    public class CharacterTests
    {
        [TestCase(CharacterType.Soul)]
        [TestCase(CharacterType.Body)]
        [TestCase(CharacterType.Mind)]
        public void Constructor_GivenType_KeepsType(CharacterType type)
        {
            var character = new Character(type, 10);

            Assert.AreEqual(type, character.Type);
        }

        [Test]
        public void Constructor_GivenMaximum_HealthStartsFull()
        {
            var character = new Character(CharacterType.Soul, 25);

            Assert.AreEqual(25, character.Health.Maximum);
            Assert.AreEqual(25, character.Health.Current);
        }

        [Test]
        public void Constructor_UndefinedType_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Character((CharacterType)99, 10));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Constructor_NonPositiveMaximum_Throws(int maximum)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Character(CharacterType.Soul, maximum));
        }

        [Test]
        public void Health_OfTwoCharacters_IsSeparate()
        {
            var soul = new Character(CharacterType.Soul, 10);
            var body = new Character(CharacterType.Body, 10);

            soul.Health.TakeDamage(4);

            Assert.AreEqual(10, body.Health.Current);
        }
    }
}