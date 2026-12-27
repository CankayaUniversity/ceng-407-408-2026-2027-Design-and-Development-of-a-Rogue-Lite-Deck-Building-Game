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
    public class GrowNazarTests
    {
        private BattleSystem battle;
        private Character soul;
        private int triggered;
        private int failed;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            var body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);

            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition(
                    "encounter_test",
                    new FakeEnemyDefinition("first", 10),
                    new FakeEnemyDefinition("second", 10)),
                new SeededRandom(1),
                3, 3, 3, 3, 3, 5,
                new CardInstance[0],
                new FunctionalCard[0]));

            battle.Start();

            triggered = 0;
            failed = 0;

            battle.Events.CardTriggered +=
                (card, order) => triggered++;

            battle.Events.CardTriggerFailed +=
                (card, order) => failed++;
        }

        private void PlaceGrowthCard(int percentage)
        {
            var properties = new CardProperties(
                new[] { (PropertyKey.DurationTurns, 3) });

            var effects = new IEffectDefinition[]
            {
                new FakeEffectDefinition(
                    EffectKind.GrowNazar,
                    percentage,
                    null,
                    EffectTrigger.EachTurn)
            };

            var definition = new FakeCardDefinition(
                "growth_test",
                CardCategory.Functional,
                properties,
                effects,
                soul.Type);

            var card = (FunctionalCard)new CardFactory()
                .Create(definition, soul);

            var slot = battle.Slots.Slots.First(
                item => item.Type == SlotType.Functional);

            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
            card.BeginActivation();
        }

        [Test]
        public void GrowthRoundsUp()
        {
            battle.Enemies[0].Nazar.Add(3);
            PlaceGrowthCard(50);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(5));
        }

        [Test]
        public void GrowthUsesExactPercentageWhenDivisible()
        {
            battle.Enemies[0].Nazar.Add(4);
            PlaceGrowthCard(50);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(6));
        }

        [Test]
        public void GrowthAffectsAllLivingEnemies()
        {
            battle.Enemies[0].Nazar.Add(3);
            battle.Enemies[1].Nazar.Add(6);
            PlaceGrowthCard(50);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(5));
            Assert.That(battle.Enemies[1].Nazar.Count, Is.EqualTo(9));
            Assert.That(triggered, Is.EqualTo(1));
            Assert.That(failed, Is.Zero);
        }

        [Test]
        public void GrowthWithoutChargesFailsToTrigger()
        {
            PlaceGrowthCard(50);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.Zero);
            Assert.That(battle.Enemies[1].Nazar.Count, Is.Zero);
            Assert.That(triggered, Is.Zero);
            Assert.That(failed, Is.EqualTo(1));
        }

        [Test]
        public void GrowthIgnoresDeadEnemies()
        {
            battle.Enemies[0].Nazar.Add(4);
            battle.Enemies[0].GetHealth(CharacterType.Soul).TakeDamage(10);
            battle.Enemies[0].GetHealth(CharacterType.Body).TakeDamage(10);
            battle.Enemies[0].GetHealth(CharacterType.Mind).TakeDamage(10);
            battle.Enemies[1].Nazar.Add(2);
            PlaceGrowthCard(50);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(4));
            Assert.That(battle.Enemies[1].Nazar.Count, Is.EqualTo(3));
        }

        [Test]
        public void GrowthWithOneChargeRoundsUp()
        {
            battle.Enemies[0].Nazar.Add(1);
            PlaceGrowthCard(10);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(2));
        }

        [Test]
        public void ZeroPercentGrowthFailsToTrigger()
        {
            battle.Enemies[0].Nazar.Add(5);
            PlaceGrowthCard(0);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(5));
            Assert.That(triggered, Is.Zero);
            Assert.That(failed, Is.EqualTo(1));
        }
    }
}
