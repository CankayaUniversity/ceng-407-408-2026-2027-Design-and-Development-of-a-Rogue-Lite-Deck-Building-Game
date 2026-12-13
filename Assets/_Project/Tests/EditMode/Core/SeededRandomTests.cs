using System;
using System.Collections.Generic;
using NUnit.Framework;
using Corpanimente.Rules.Core;

namespace Corpanimente.Tests.EditMode.Core
{
    public class SeededRandomTests
    {
        [Test]
        public void Next_SameSeed_ReturnsSameSequence()
        {
            var first = new SeededRandom(42);
            var second = new SeededRandom(42);

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(
                    first.Next(0, 100),
                    second.Next(0, 100));
            }
        }

        [Test]
        public void Shuffle_SameSeed_ReturnsSameOrder()
        {
            var first = new SeededRandom(42);
            var second = new SeededRandom(42);

            var items1 = new List<int> { 1, 2, 3, 4, 5 };
            var items2 = new List<int> { 1, 2, 3, 4, 5 };

            first.Shuffle(items1);
            second.Shuffle(items2);

            CollectionAssert.AreEqual(items1, items2);
        }

        [Test]
        public void Next_ReturnsValueWithinRange()
        {
            var random = new SeededRandom(42);

            for (int i = 0; i < 100; i++)
            {
                int result = random.Next(5, 10);

                Assert.GreaterOrEqual(result, 5);
                Assert.Less(result, 10);
            }
        }

        [Test]
        public void Shuffle_PreservesAllItems()
        {
            var random = new SeededRandom(42);

            var original = new List<int> { 1, 2, 2, 3, 4, 5 };
            var items = new List<int>(original);

            random.Shuffle(items);

            CollectionAssert.AreEquivalent(original, items);
        }

        [Test]
        public void Shuffle_Null_ThrowsArgumentNullException()
        {
            var random = new SeededRandom(42);

            Assert.Throws<ArgumentNullException>(
                () => random.Shuffle<int>(null));
        }

        [TestCase(5, 5)]
        [TestCase(10, 5)]
        public void Next_InvalidRange_ThrowsArgumentOutOfRangeException(
            int minInclusive, int maxExclusive)
        {
            var random = new SeededRandom(42);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => random.Next(minInclusive, maxExclusive));
        }
    }
}