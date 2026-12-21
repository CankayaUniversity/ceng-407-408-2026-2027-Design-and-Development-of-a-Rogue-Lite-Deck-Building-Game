using System;
using System.Collections.Generic;
using NUnit.Framework;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Map;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Battle
{
    public class BattleSetupTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private IEncounterDefinition encounter;
        private IRandom random;
        private CardFactory factory;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            mind = new Character(CharacterType.Mind, 10);
            encounter = new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 20));
            random = new SeededRandom(1);
            factory = new CardFactory();
        }

        [Test]
        public void Constructor_ValidArguments_KeepsGivenValues()
        {
            CardInstance attackCard = CreateAttackCard(soul);
            FunctionalCard functionalCard = CreateFunctionalCard(body);

            var setup = new BattleSetup(
                ThreeCharacters(), encounter, random, 1, 2, 3, 4, 5, 6,
                new[] { attackCard }, new[] { functionalCard });

            Assert.AreEqual(1, setup.AttackSlots);
            Assert.AreEqual(2, setup.DefenseSlots);
            Assert.AreEqual(3, setup.FunctionalSlots);
            Assert.AreEqual(4, setup.AttackHandLimit);
            Assert.AreEqual(5, setup.DefenseHandLimit);
            Assert.AreEqual(6, setup.FunctionalHandLimit);
            Assert.AreSame(encounter, setup.Encounter);
            Assert.AreSame(random, setup.Random);
            CollectionAssert.AreEqual(new[] { soul, body, mind }, setup.Characters);
            CollectionAssert.AreEqual(new[] { attackCard }, setup.StartingHand);
            CollectionAssert.AreEqual(new[] { functionalCard }, setup.StartingDrawPile);
        }

        [Test]
        public void Constructor_NullCharacters_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Create(null, random, NoHand(), NoDrawPile()));
        }

        [Test]
        public void Constructor_NullEncounter_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CreateWithEncounter(null));
        }

        [Test]
        public void Constructor_EncounterWithoutEnemies_Throws()
        {
            var empty = new FakeEncounterDefinition("encounter_test");

            Assert.Throws<ArgumentException>(() => CreateWithEncounter(empty));
        }

        [Test]
        public void Constructor_NullEnemyInEncounter_Throws()
        {
            var withNull = new FakeEncounterDefinition("encounter_test", new IEnemyDefinition[] { null });

            Assert.Throws<ArgumentException>(() => CreateWithEncounter(withNull));
        }

        [Test]
        public void Constructor_NullRandom_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Create(ThreeCharacters(), null, NoHand(), NoDrawPile()));
        }

        [Test]
        public void Constructor_NullStartingHand_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Create(ThreeCharacters(), random, null, NoDrawPile()));
        }

        [Test]
        public void Constructor_NullStartingDrawPile_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Create(ThreeCharacters(), random, NoHand(), null));
        }

        [Test]
        public void Constructor_NullCharacterInList_Throws()
        {
            var characters = new[] { soul, null, mind };

            Assert.Throws<ArgumentException>(() => Create(characters, random, NoHand(), NoDrawPile()));
        }

        [Test]
        public void Constructor_NullCardInStartingHand_Throws()
        {
            var hand = new CardInstance[] { null };

            Assert.Throws<ArgumentException>(() => Create(ThreeCharacters(), random, hand, NoDrawPile()));
        }

        [Test]
        public void Constructor_NullCardInStartingDrawPile_Throws()
        {
            var drawPile = new FunctionalCard[] { null };

            Assert.Throws<ArgumentException>(() => Create(ThreeCharacters(), random, NoHand(), drawPile));
        }

        [TestCase(2)]
        [TestCase(4)]
        public void Constructor_NotThreeCharacters_Throws(int count)
        {
            var pool = new[] { soul, body, mind, new Character(CharacterType.Soul, 10) };
            var characters = new List<Character>();
            for (int i = 0; i < count; i++)
            {
                characters.Add(pool[i]);
            }

            Assert.Throws<ArgumentException>(() => Create(characters, random, NoHand(), NoDrawPile()));
        }

        [Test]
        public void Constructor_RepeatedCharacterType_Throws()
        {
            var characters = new[] { soul, body, new Character(CharacterType.Soul, 10) };

            Assert.Throws<ArgumentException>(() => Create(characters, random, NoHand(), NoDrawPile()));
        }

        [Test]
        public void Constructor_SameCardInHandAndDrawPile_Throws()
        {
            FunctionalCard card = CreateFunctionalCard(mind);

            Assert.Throws<ArgumentException>(
                () => Create(ThreeCharacters(), random, new CardInstance[] { card }, new[] { card }));
        }

        [Test]
        public void Constructor_SourceListsChangedLater_SetupKeepsCopies()
        {
            var characters = new List<Character> { soul, body, mind };
            var hand = new List<CardInstance> { CreateAttackCard(soul) };
            var drawPile = new List<FunctionalCard> { CreateFunctionalCard(body) };
            BattleSetup setup = Create(characters, random, hand, drawPile);

            characters.Clear();
            hand.Clear();
            drawPile.Clear();

            Assert.AreEqual(3, setup.Characters.Count);
            Assert.AreEqual(1, setup.StartingHand.Count);
            Assert.AreEqual(1, setup.StartingDrawPile.Count);
        }

        private BattleSetup Create(
            IReadOnlyList<Character> characters,
            IRandom setupRandom,
            IReadOnlyList<CardInstance> hand,
            IReadOnlyList<FunctionalCard> drawPile)
        {
            return new BattleSetup(characters, encounter, setupRandom, 1, 2, 3, 4, 5, 6, hand, drawPile);
        }

        private BattleSetup CreateWithEncounter(IEncounterDefinition setupEncounter)
        {
            return new BattleSetup(
                ThreeCharacters(), setupEncounter, random, 1, 2, 3, 4, 5, 6, NoHand(), NoDrawPile());
        }

        private Character[] ThreeCharacters()
        {
            return new[] { soul, body, mind };
        }

        private static CardInstance[] NoHand()
        {
            return new CardInstance[0];
        }

        private static FunctionalCard[] NoDrawPile()
        {
            return new FunctionalCard[0];
        }

        private CardInstance CreateAttackCard(Character owner)
        {
            var definition = new FakeCardDefinition("card_attack", CardCategory.Attack, owner.Type);
            return factory.Create(definition, owner);
        }

        private FunctionalCard CreateFunctionalCard(Character owner)
        {
            var definition = new FakeCardDefinition("card_functional", CardCategory.Functional, owner.Type);
            return (FunctionalCard)factory.Create(definition, owner);
        }
    }
}