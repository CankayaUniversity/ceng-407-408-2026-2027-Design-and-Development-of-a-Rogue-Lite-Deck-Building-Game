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
    public class AddNazarTests
    {
        private Character soul;
        private BattleSystem battle;

        private void StartBattle(int firstHealth, int secondHealth)
        {
            soul = new Character(CharacterType.Soul, 10);
            var body = new Character(CharacterType.Body, 10);
            var mind = new Character(CharacterType.Mind, 10);

            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition(
                    "encounter_test",
                    new FakeEnemyDefinition("first", firstHealth),
                    new FakeEnemyDefinition("second", secondHealth)),
                new SeededRandom(1),
                3, 3, 3, 3, 3, 5,
                new CardInstance[0],
                new FunctionalCard[0]));

            battle.Start();
        }

        private void PlaceAttack(int hits, int damage, int charges)
        {
            var properties = new CardProperties(
                new[] { (PropertyKey.AttacksPerTurn, hits) });

            var effects = new IEffectDefinition[]
            {
                new FakeEffectDefinition(
                    EffectKind.Damage,
                    damage,
                    new FakeDamageType("damage_test"),
                    EffectTrigger.EachTurn),

                new FakeEffectDefinition(
                    EffectKind.AddNazar,
                    charges,
                    null,
                    EffectTrigger.EachTurn)
            };

            var definition = new FakeCardDefinition(
                "attack_test",
                CardCategory.Attack,
                properties,
                effects,
                soul.Type);

            var card = new CardFactory().Create(definition, soul);

            var slot = battle.Slots.Slots.First(
                item => item.Type == SlotType.Attack);

            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
        }

        [Test]
        public void SingleHitAddsNazarCharges()
        {
            StartBattle(10, 10);
            PlaceAttack(1, 2, 3);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(3));
            Assert.That(battle.Enemies[0].GetHealth(CharacterType.Soul).Current, Is.EqualTo(8));
        }

        [Test]
        public void MultipleHitsAccumulateNazarCharges()
        {
            StartBattle(20, 10);
            PlaceAttack(3, 2, 2);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(6));
            Assert.That(battle.Enemies[0].GetHealth(CharacterType.Soul).Current, Is.EqualTo(14));
        }

        [Test]
        public void OnlyTheDamagedEnemyReceivesCharges()
        {
            StartBattle(10, 10);
            PlaceAttack(1, 2, 3);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(3));
            Assert.That(battle.Enemies[1].Nazar.Count, Is.Zero);
            Assert.That(battle.Enemies[1].GetHealth(CharacterType.Soul).Current, Is.EqualTo(10));
        }

        [Test]
        public void NextHitAddsChargesToTheNextLivingEnemy()
        {
            StartBattle(2, 10);
            PlaceAttack(2, 2, 3);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].GetHealth(CharacterType.Soul).IsAlive, Is.False);
            Assert.That(battle.Enemies[0].Nazar.Count, Is.EqualTo(3));

            Assert.That(battle.Enemies[1].GetHealth(CharacterType.Soul).Current, Is.EqualTo(8));
            Assert.That(battle.Enemies[1].Nazar.Count, Is.EqualTo(3));
        }

        [Test]
        public void ChargesAreAppliedBeforeLethalDamage()
        {
            StartBattle(2, 10);
            PlaceAttack(1, 2, 4);

            int chargesAtDeath = -1;

            battle.Enemies[0].GetHealth(CharacterType.Soul).Died += health =>
                chargesAtDeath = battle.Enemies[0].Nazar.Count;

            battle.ResolveTurn();

            Assert.That(chargesAtDeath, Is.EqualTo(4));
            Assert.That(battle.Enemies[1].Nazar.Count, Is.Zero);
        }

        [Test]
        public void ZeroChargesDoNotPreventDamage()
        {
            StartBattle(10, 10);
            PlaceAttack(1, 2, 0);

            battle.ResolveTurn();

            Assert.That(battle.Enemies[0].Nazar.Count, Is.Zero);
            Assert.That(battle.Enemies[0].GetHealth(CharacterType.Soul).Current, Is.EqualTo(8));
        }
    }
}