using System.Collections.Generic;
using System.Linq;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    public class EvenSlotsArmorTests
    {
        private Character body;
        private CardFactory factory;
        private BattleSystem battle;
        private List<string> log;

        // One enemy hits Body with 30 damage in every turn.
        // 100 armor makes it 15, and 150 armor makes it 12.
        [SetUp]
        public void SetUp()
        {
            body = new Character(CharacterType.Body, 100);
            factory = new CardFactory();

            var damage = new FakeEffectDefinition(
                EffectKind.Damage, 30, new CharacterDamageType(CharacterType.Body), EffectTrigger.EachTurn);
            var action = new EnemyAction(new IEffectDefinition[] { damage }, 1, CharacterType.Body);
            battle = new BattleSystem(new BattleSetup(
                new[] { new Character(CharacterType.Soul, 100), body, new Character(CharacterType.Mind, 100) },
                new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 100, action)),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();

            log = new List<string>();
            battle.Events.CardTriggered += (card, order) => log.Add($"{card.Definition.Id} triggered {order}");
            battle.Events.CardTriggerFailed += (card, order) => log.Add($"{card.Definition.Id} failed {order}");
        }

        [TestCase(0, 88)]
        [TestCase(1, 85)]
        [TestCase(2, 88)]
        [TestCase(3, 85)]
        public void ResolveTurn_FunctionalCardCount_RaisesArmorOnlyWhenEven(int count, int bodyHealth)
        {
            PlaceDefense("symmetry", Armor(100), EvenSlots(50));
            for (int i = 0; i < count; i++)
            {
                PlaceFunctional(3);
            }

            battle.ResolveTurn();

            Assert.AreEqual(bodyHealth, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_CardWithoutEvenSlotsArmor_KeepsItsArmor()
        {
            PlaceDefense("armor", Armor(100));

            battle.ResolveTurn();

            Assert.AreEqual(85, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_OtherDefenseCard_GetsNoExtraArmor()
        {
            // 150 and 50 armor make 30 damage 10.
            PlaceDefense("symmetry", Armor(100), EvenSlots(50));
            PlaceDefense("armor", Armor(50));

            battle.ResolveTurn();

            Assert.AreEqual(90, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_FunctionalCardIsOver_NextTurnIsEven()
        {
            PlaceDefense("symmetry", Armor(100), EvenSlots(50));
            PlaceFunctional(1);

            battle.ResolveTurn();
            Assert.AreEqual(85, body.Health.Current);

            battle.ResolveTurn();
            Assert.AreEqual(73, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_FunctionalCardInHand_DoesNotCount()
        {
            PlaceDefense("symmetry", Armor(100), EvenSlots(50));
            battle.Hand.Add(Create("functional", CardCategory.Functional, 3));

            battle.ResolveTurn();

            Assert.AreEqual(88, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_EvenSlotsArmor_TriggersLikeEveryDefenseCard()
        {
            PlaceDefense("symmetry", Armor(100), EvenSlots(50));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "symmetry triggered 0" }, log);
        }

        // Helpers

        private static IEffectDefinition Armor(int amount)
        {
            return new FakeEffectDefinition(
                EffectKind.Armor, amount, new CharacterDamageType(CharacterType.Body));
        }

        private static IEffectDefinition EvenSlots(int percent)
        {
            return new FakeEffectDefinition(EffectKind.EvenSlotsArmor, percent);
        }

        private void PlaceDefense(string id, params IEffectDefinition[] effects)
        {
            Place(Create(id, CardCategory.Defense, 1, effects), SlotType.Defense);
        }

        private void PlaceFunctional(int turns)
        {
            CardInstance card = Create("functional", CardCategory.Functional, turns);
            Place(card, SlotType.Functional);
            ((FunctionalCard)card).BeginActivation();
        }

        private CardInstance Create(
            string id, CardCategory category, int turns, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, turns) });
            return factory.Create(
                new FakeCardDefinition(id, category, properties, effects, body.Type), body);
        }

        private void Place(CardInstance card, SlotType slotType)
        {
            CardSlot slot = battle.Slots.Slots.First(item => item.Type == slotType && item.IsEmpty);
            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
        }
    }
}