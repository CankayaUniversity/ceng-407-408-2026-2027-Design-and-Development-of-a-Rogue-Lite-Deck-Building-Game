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
    public class NazarArmorTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private BattleSystem battle;
        private CardFactory factory;
        private IDamageType soulDamage;
        private IDamageType bodyDamage;
        private List<string> log;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 100);
            body = new Character(CharacterType.Body, 100);
            mind = new Character(CharacterType.Mind, 100);

            factory = new CardFactory();

            soulDamage = new FakeDamageType("damage_soul");
            bodyDamage = new FakeDamageType("damage_body");

            log = new List<string>();
        }

        [Test]
        public void ResolveTurn_NoChargesKeepsNormalArmor()
        {
            StartBattle(66, soulDamage);
            PlaceAmulet(soul, 10, 4);

            battle.ResolveTurn();

            Assert.AreEqual(40, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_ChargesIncreaseNormalArmor()
        {
            StartBattle(66, soulDamage);
            battle.Enemies[0].Nazar.Add(3);

            PlaceAmulet(soul, 10, 4);

            battle.ResolveTurn();

            // 10 + 3 * 4 = 22 armor.
            // 66 * 100 / 122 rounds to 54 damage.
            Assert.AreEqual(46, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_SumsChargesFromTwoLivingEnemies()
        {
            StartBattle(66, soulDamage);

            battle.Enemies[0].Nazar.Add(3);
            battle.Enemies[1].Nazar.Add(2);

            PlaceAmulet(soul, 10, 4);

            battle.ResolveTurn();

            // 10 + (3 + 2) * 4 = 30 armor.
            // 66 * 100 / 130 rounds to 51 damage.
            Assert.AreEqual(49, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_IgnoresChargesOnDeadEnemies()
        {
            StartBattle(66, soulDamage);

            battle.Enemies[0].Nazar.Add(3);
            battle.Enemies[1].Nazar.Add(10);
            battle.Enemies[1].GetHealth(CharacterType.Soul).TakeDamage(100);
            battle.Enemies[1].GetHealth(CharacterType.Body).TakeDamage(100);
            battle.Enemies[1].GetHealth(CharacterType.Mind).TakeDamage(100);

            PlaceAmulet(soul, 10, 4);

            battle.ResolveTurn();

            Assert.AreEqual(46, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_DoesNotConsumeCharges()
        {
            StartBattle(66, soulDamage);

            battle.Enemies[0].Nazar.Add(3);
            battle.Enemies[1].Nazar.Add(2);

            PlaceAmulet(soul, 10, 4);

            battle.ResolveTurn();

            Assert.AreEqual(3, battle.Enemies[0].Nazar.Count);
            Assert.AreEqual(2, battle.Enemies[1].Nazar.Count);
        }

        [Test]
        public void ResolveTurn_OtherDamageTypeGetsNoBonus()
        {
            StartBattle(66, bodyDamage);

            battle.Enemies[0].Nazar.Add(5);

            PlaceAmulet(soul, 10, 4);

            battle.ResolveTurn();

            Assert.AreEqual(34, soul.Health.Current);
            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_OtherOwnerGetsNoProtection()
        {
            StartBattle(66, soulDamage);

            battle.Enemies[0].Nazar.Add(5);

            PlaceAmulet(body, 10, 4);

            battle.ResolveTurn();

            Assert.AreEqual(34, soul.Health.Current);
            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_WithoutMatchingArmorGetsNoBonus()
        {
            StartBattle(66, soulDamage);

            battle.Enemies[0].Nazar.Add(5);

            var properties = new CardProperties(
                new (PropertyKey, int)[0]);

            var effects = new IEffectDefinition[]
            {
                new FakeEffectDefinition(
                    EffectKind.NazarArmor, 4)
            };

            var card = factory.Create(
                new FakeCardDefinition(
                    "bonusOnly",
                    CardCategory.Defense,
                    properties,
                    effects,
                    soul.Type),
                soul);

            PlaceDefense(card);

            battle.ResolveTurn();

            Assert.AreEqual(34, soul.Health.Current);
            CollectionAssert.IsEmpty(log);
        }

        private void StartBattle(int damage, IDamageType damageType)
        {
            var effects = new IEffectDefinition[]
            {
                new FakeEffectDefinition(
                    EffectKind.Damage,
                    damage,
                    damageType,
                    EffectTrigger.EachTurn)
            };

            var action = new EnemyAction(
                effects, 1, CharacterType.Soul);

            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition(
                    "encounter_test",
                    new FakeEnemyDefinition("first", 100, action),
                    new FakeEnemyDefinition("second", 100)),
                new SeededRandom(1),
                3, 3, 3, 3, 3, 5,
                new CardInstance[0],
                new FunctionalCard[0]));

            battle.Start();

            battle.Events.CardTriggered += (card, order) =>
                log.Add($"{card.Definition.Id} triggered {order}");

            battle.Events.CardTriggerFailed += (card, order) =>
                log.Add($"{card.Definition.Id} failed {order}");
        }

        private void PlaceAmulet(
            Character owner,
            int armor,
            int multiplier)
        {
            var properties = new CardProperties(
                new (PropertyKey, int)[0]);

            var effects = new IEffectDefinition[]
            {
                new FakeEffectDefinition(
                    EffectKind.Armor,
                    armor,
                    soulDamage),

                new FakeEffectDefinition(
                    EffectKind.NazarArmor,
                    multiplier)
            };

            var card = factory.Create(
                new FakeCardDefinition(
                    "amulet",
                    CardCategory.Defense,
                    properties,
                    effects,
                    owner.Type),
                owner);

            PlaceDefense(card);
        }

        private void PlaceDefense(CardInstance card)
        {
            CardSlot slot = battle.Slots.Slots
                .First(item => item.Type == SlotType.Defense);

            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
        }
    }
}
