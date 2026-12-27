using System.Collections.Generic;
using System.Linq;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    /// <summary>The order of the draw pile at the start of a battle and after recycling.</summary>
    public class BattleShuffleTests
    {
        private const string CardId = "card_test";
        private const int CardCount = 10;

        // Start of the battle

        [Test]
        public void Start_StartingDrawPile_IsShuffled()
        {
            BattleSystem battle = StartBattle(1);

            CollectionAssert.AreNotEqual(UnshuffledIds(), TakeDrawPileIds(battle));
        }

        [Test]
        public void Start_StartingDrawPile_KeepsEveryCardExactlyOnce()
        {
            BattleSystem battle = StartBattle(1);

            CollectionAssert.AreEquivalent(UnshuffledIds(), TakeDrawPileIds(battle));
        }

        [Test]
        public void Start_SameSeed_GivesSameOrder()
        {
            BattleSystem first = StartBattle(42);
            BattleSystem second = StartBattle(42);

            CollectionAssert.AreEqual(TakeDrawPileIds(first), TakeDrawPileIds(second));
        }

        [Test]
        public void Start_DifferentSeeds_GiveDifferentOrders()
        {
            BattleSystem first = StartBattle(1);
            BattleSystem second = StartBattle(2);

            CollectionAssert.AreNotEqual(TakeDrawPileIds(first), TakeDrawPileIds(second));
        }

        // Recycling

        [Test]
        public void Recycle_DiscardedCards_AreShuffled()
        {
            BattleSystem battle = StartBattle(1);
            List<string> discardOrder = DiscardWholeDrawPile(battle);

            Recycle(battle);

            CollectionAssert.AreNotEqual(discardOrder, TakeDrawPileIds(battle));
        }

        [Test]
        public void Recycle_SameSeed_GivesSameOrder()
        {
            BattleSystem first = StartBattle(42);
            BattleSystem second = StartBattle(42);
            DiscardWholeDrawPile(first);
            DiscardWholeDrawPile(second);

            Recycle(first);
            Recycle(second);

            CollectionAssert.AreEqual(TakeDrawPileIds(first), TakeDrawPileIds(second));
        }

        // Helpers

        // Every battle gets its own factory, so the cards of two battles have the same ids.
        private static BattleSystem StartBattle(int seed)
        {
            var soul = new Character(CharacterType.Soul, 10);
            var body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);
            var factory = new CardFactory();
            var definition = new FakeCardDefinition(CardId, CardCategory.Functional, soul.Type);
            var cards = new List<FunctionalCard>();
            for (int i = 0; i < CardCount; i++)
            {
                cards.Add((FunctionalCard)factory.Create(definition, soul));
            }

            var battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 20)),
                new SeededRandom(seed), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], cards));
            battle.Start();
            return battle;
        }

        // CardFactory numbers the cards from 1, in the order they are created.
        private static List<string> UnshuffledIds()
        {
            return Enumerable.Range(1, CardCount).Select(number => CardId + "#" + number).ToList();
        }

        // Moves the cards without commands, because the hand has room for only five of them.
        private static List<string> DiscardWholeDrawPile(BattleSystem battle)
        {
            var ids = new List<string>();
            FunctionalCard card;
            while ((card = battle.DrawPile.TryDraw()) != null)
            {
                battle.DiscardPile.Add(card);
                ids.Add(card.InstanceId);
            }

            return ids;
        }

        private static void Recycle(BattleSystem battle)
        {
            Assert.IsTrue(battle.Request(new RecycleDiscardCommand()).Accepted);
            battle.ResolveTurn();
        }

        private static List<string> TakeDrawPileIds(BattleSystem battle)
        {
            var ids = new List<string>();
            FunctionalCard card;
            while ((card = battle.DrawPile.TryDraw()) != null)
            {
                ids.Add(card.InstanceId);
            }

            return ids;
        }
    }
}