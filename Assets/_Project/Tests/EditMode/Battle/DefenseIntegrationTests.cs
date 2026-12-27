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
    public class DefenseIntegrationTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private CardFactory factory;
        private BattleSystem battle;
        private IDamageType physical;
        private IDamageType magical;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 100);
            body = new Character(CharacterType.Body, 100);
            mind = new Character(CharacterType.Mind, 100);

            factory = new CardFactory();

            physical = new FakeDamageType("damage_physical");
            magical = new FakeDamageType("damage_magical");
        }

        [Test]
        public void ResolveTurn_NoArmor_AppliesFullDamage()
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            battle.ResolveTurn();

            Assert.AreEqual(70, soul.Health.Current);
        }

        [TestCase(50, 80)]
        [TestCase(100, 85)]
        public void ResolveTurn_MatchingArmor_ReducesEnemyDamage(
            int armor, int expectedHealth)
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            PlaceDefense(soul, armor, physical);

            battle.ResolveTurn();

            Assert.AreEqual(expectedHealth, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_TwoDefenseCards_StacksArmor()
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            PlaceDefense(soul, 50, physical);
            PlaceDefense(soul, 50, physical);

            battle.ResolveTurn();

            Assert.AreEqual(85, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_DifferentOwner_AppliesFullDamage()
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            PlaceDefense(body, 100, physical);

            battle.ResolveTurn();

            Assert.AreEqual(70, soul.Health.Current);
            Assert.AreEqual(100, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_DifferentDamageType_AppliesFullDamage()
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            PlaceDefense(soul, 100, magical);

            battle.ResolveTurn();

            Assert.AreEqual(70, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_DefenseCard_RemainsInSlot()
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            CardInstance card = PlaceDefense(soul, 50, physical);

            CardSlot slot = battle.Slots.Slots.First(
                item => item.Occupant == card);

            battle.ResolveTurn();

            Assert.AreSame(card, slot.Occupant);
            Assert.AreEqual(80, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_SecondHit_ArmorStillProtects()
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            CardInstance card = PlaceDefense(soul, 50, physical);

            CardSlot slot = battle.Slots.Slots.First(
                item => item.Occupant == card);

            battle.ResolveTurn();

            Assert.AreEqual(80, soul.Health.Current);
            Assert.AreSame(card, slot.Occupant);

            battle.ResolveTurn();

            Assert.AreEqual(60, soul.Health.Current);
            Assert.AreSame(card, slot.Occupant);
        }

        [Test]
        public void ResolveTurn_TargetedCharacter_UsesOwnArmor()
        {
            battle = CreateBattle(CharacterType.Body, 30);

            PlaceDefense(soul, 100, physical);
            PlaceDefense(body, 50, physical);

            battle.ResolveTurn();

            Assert.AreEqual(100, soul.Health.Current);
            Assert.AreEqual(80, body.Health.Current);
            Assert.AreEqual(100, mind.Health.Current);
        }

        [Test]
        public void ResolveTurn_Armor_DoesNotReducePlayerDamage()
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            PlaceDefense(soul, 100, physical);

            var properties = new CardProperties(
                new[] { (PropertyKey.AttacksPerTurn, 1) });

            var damage = new FakeEffectDefinition(
                EffectKind.Damage,
                30,
                physical,
                EffectTrigger.EachTurn);

            var definition = new FakeCardDefinition(
                "card_attack",
                CardCategory.Attack,
                properties,
                new IEffectDefinition[] { damage },
                soul.Type);

            CardInstance attack = factory.Create(definition, soul);

            PlaceInSlot(attack, SlotType.Attack);

            battle.ResolveTurn();

            Assert.AreEqual(70, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(85, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_Armor_DoesNotChangeHealing()
        {
            battle = CreateBattle(CharacterType.Body, 30);

            soul.Health.TakeDamage(50);

            PlaceDefense(soul, 100, physical);

            var properties = new CardProperties(
                new[] { (PropertyKey.DurationTurns, 3) });

            var heal = new FakeEffectDefinition(
                EffectKind.Heal,
                20,
                null,
                EffectTrigger.EachTurn);

            var definition = new FakeCardDefinition(
                "card_heal",
                CardCategory.Functional,
                properties,
                new IEffectDefinition[] { heal },
                soul.Type);

            var card = (FunctionalCard)factory.Create(
                definition, soul);

            PlaceInSlot(card, SlotType.Functional);

            card.BeginActivation();

            battle.ResolveTurn();

            Assert.AreEqual(70, soul.Health.Current);
            Assert.AreEqual(70, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_DefenseCardInHand_ProvidesNoArmor()
        {
            battle = CreateBattle(CharacterType.Soul, 30);

            CardInstance card = CreateDefense(soul, 100, physical);

            battle.Hand.Add(card);

            battle.ResolveTurn();

            Assert.AreEqual(70, soul.Health.Current);
            Assert.IsTrue(battle.Hand.Contains(card));
        }

        private BattleSystem CreateBattle(
            CharacterType target, int damageAmount)
        {
            var damage = new FakeEffectDefinition(
                EffectKind.Damage,
                damageAmount,
                physical,
                EffectTrigger.EachTurn);

            var action = new EnemyAction(
                new IEffectDefinition[] { damage },
                1,
                target);

            var enemy = new FakeEnemyDefinition(
                "enemy_test",
                100,
                action,
                action);

            var encounter = new FakeEncounterDefinition(
                "encounter_test",
                new IEnemyDefinition[] { enemy });

            var created = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                encounter,
                new SeededRandom(1),
                3, 3, 3,
                2, 2, 5,
                new CardInstance[0],
                new FunctionalCard[0]));

            created.Start();

            return created;
        }

        private CardInstance CreateDefense(
            Character owner,
            int armor,
            IDamageType damageType)
        {
            var properties = new CardProperties(
                new (PropertyKey, int)[0]);

            var effect = new FakeEffectDefinition(
                EffectKind.Armor,
                armor,
                damageType);

            var definition = new FakeCardDefinition(
                "card_defense",
                CardCategory.Defense,
                properties,
                new IEffectDefinition[] { effect },
                owner.Type);

            return factory.Create(definition, owner);
        }

        private CardInstance PlaceDefense(
            Character owner,
            int armor,
            IDamageType damageType)
        {
            CardInstance card = CreateDefense(
                owner, armor, damageType);

            PlaceInSlot(card, SlotType.Defense);

            return card;
        }

        private void PlaceInSlot(CardInstance card, SlotType type)
        {
            CardSlot slot = battle.Slots.Slots.First(
                item => item.Type == type && item.IsEmpty);

            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
        }
    }
}