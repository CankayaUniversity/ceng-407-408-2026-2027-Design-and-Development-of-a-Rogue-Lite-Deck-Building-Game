using System;
using NUnit.Framework;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Effects;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Effects
{
    public class BattleTargetSelectorTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private BattleTargetSelector selector;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            mind = new Character(CharacterType.Mind, 10);
            selector = new BattleTargetSelector();
        }

        // ---------------------------------------------------------------- damage from a card

        [Test]
        public void SelectTarget_CardDamage_ReturnsFirstEnemy()
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_first"), CreateEnemy("enemy_second"));

            Health target = selector.SelectTarget(CreateDamage(), CreateCardContext(battle, soul));

            Assert.AreSame(battle.Enemies[0].GetHealth(CharacterType.Soul), target);
        }

        [Test]
        public void SelectTarget_CardDamageFirstEnemyDead_ReturnsNextLivingEnemy()
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_first"), CreateEnemy("enemy_second"));
            battle.Enemies[0].GetHealth(CharacterType.Soul).TakeDamage(20);
            battle.Enemies[0].GetHealth(CharacterType.Body).TakeDamage(20);
            battle.Enemies[0].GetHealth(CharacterType.Mind).TakeDamage(20);

            Health target = selector.SelectTarget(CreateDamage(), CreateCardContext(battle, soul));

            Assert.AreSame(battle.Enemies[1].GetHealth(CharacterType.Soul), target);
        }

        [Test]
        public void SelectTarget_CardDamageNoLivingEnemy_ReturnsNull()
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_first"), CreateEnemy("enemy_second"));
            battle.Enemies[0].GetHealth(CharacterType.Soul).TakeDamage(20);
            battle.Enemies[0].GetHealth(CharacterType.Body).TakeDamage(20);
            battle.Enemies[0].GetHealth(CharacterType.Mind).TakeDamage(20);
            battle.Enemies[1].GetHealth(CharacterType.Soul).TakeDamage(20);
            battle.Enemies[1].GetHealth(CharacterType.Body).TakeDamage(20);
            battle.Enemies[1].GetHealth(CharacterType.Mind).TakeDamage(20);

            Health target = selector.SelectTarget(CreateDamage(), CreateCardContext(battle, soul));

            Assert.IsNull(target);
        }

        [Test]
        public void Resolve_CardDamageNoLivingEnemy_ChangesNoHealth()
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_test"));
            battle.Enemies[0].GetHealth(CharacterType.Soul).TakeDamage(20);
            battle.Enemies[0].GetHealth(CharacterType.Body).TakeDamage(20);
            battle.Enemies[0].GetHealth(CharacterType.Mind).TakeDamage(20);
            var resolver = new EffectResolver(new IEffectHandler[] { new DamageHandler() }, selector);

            resolver.Resolve(CreateDamage(), CreateCardContext(battle, soul));

            Assert.AreEqual(0, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(10, soul.Health.Current);
            Assert.AreEqual(10, body.Health.Current);
            Assert.AreEqual(10, mind.Health.Current);
        }

        // ---------------------------------------------------------------- damage from an enemy

        [TestCase(CharacterType.Soul)]
        [TestCase(CharacterType.Body)]
        [TestCase(CharacterType.Mind)]
        public void SelectTarget_EnemyDamage_ReturnsNamedCharacter(CharacterType targetType)
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_test", CreateAction(targetType)));
            battle.Start();

            Health target = selector.SelectTarget(CreateDamage(), CreateEnemyContext(battle, battle.Enemies[0]));

            Assert.AreSame(GetCharacter(targetType).Health, target);
        }

        [Test]
        public void SelectTarget_SecondEnemyActs_UsesItsOwnAction()
        {
            BattleSystem battle = CreateBattle(
                CreateEnemy("enemy_first", CreateAction(CharacterType.Soul)),
                CreateEnemy("enemy_second", CreateAction(CharacterType.Mind)));
            battle.Start();

            Health target = selector.SelectTarget(CreateDamage(), CreateEnemyContext(battle, battle.Enemies[1]));

            Assert.AreSame(mind.Health, target);
        }

        [Test]
        public void SelectTarget_EnemyWithoutAction_Throws()
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_test"));
            battle.Start();

            var exception = Assert.Throws<InvalidOperationException>(
                () => selector.SelectTarget(CreateDamage(), CreateEnemyContext(battle, battle.Enemies[0])));

            StringAssert.Contains("no action", exception.Message);
        }

        // ---------------------------------------------------------------- heal and other kinds

        [Test]
        public void SelectTarget_CardHeal_ReturnsOwner()
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_test"));
            var effect = new FakeEffectDefinition(EffectKind.Heal, 3);

            Health target = selector.SelectTarget(effect, CreateCardContext(battle, body));

            Assert.AreSame(body.Health, target);
        }

        [Test]
        public void SelectTarget_EnemyHeal_Throws()
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_test", CreateAction(CharacterType.Soul)));
            battle.Start();
            var effect = new FakeEffectDefinition(EffectKind.Heal, 3);

            var exception = Assert.Throws<InvalidOperationException>(
                () => selector.SelectTarget(effect, CreateEnemyContext(battle, battle.Enemies[0])));

            StringAssert.Contains("healing of an enemy", exception.Message);
        }

        [Test]
        public void SelectTarget_UnsupportedKind_Throws()
        {
            BattleSystem battle = CreateBattle(CreateEnemy("enemy_test"));
            var effect = new FakeEffectDefinition(EffectKind.Upgrade, 1);

            var exception = Assert.Throws<InvalidOperationException>(
                () => selector.SelectTarget(effect, CreateCardContext(battle, soul)));

            StringAssert.Contains("Upgrade", exception.Message);
        }

        // ---------------------------------------------------------------- helpers

        private BattleSystem CreateBattle(params FakeEnemyDefinition[] enemies)
        {
            var setup = new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", enemies),
                new SeededRandom(1), 3, 3, 3, 2, 2, 5,
                new CardInstance[0], new FunctionalCard[0]);

            return new BattleSystem(setup);
        }

        private static FakeEnemyDefinition CreateEnemy(string id, params EnemyAction[] actions)
        {
            return new FakeEnemyDefinition(id, 20, actions);
        }

        private static EnemyAction CreateAction(CharacterType targetCharacter)
        {
            return new EnemyAction(new IEffectDefinition[0], 1, targetCharacter);
        }

        private static FakeEffectDefinition CreateDamage()
        {
            return new FakeEffectDefinition(EffectKind.Damage, 3, new FakeDamageType("damage_test"));
        }

        private static EffectContext CreateCardContext(BattleSystem battle, Character owner)
        {
            return new EffectContext(battle, null, owner, null, null, 0);
        }

        private static EffectContext CreateEnemyContext(BattleSystem battle, Enemy enemy)
        {
            return new EffectContext(battle, null, null, enemy, null, 0);
        }

        private Character GetCharacter(CharacterType type)
        {
            switch (type)
            {
                case CharacterType.Soul:
                    return soul;
                case CharacterType.Body:
                    return body;
                default:
                    return mind;
            }
        }
    }
}