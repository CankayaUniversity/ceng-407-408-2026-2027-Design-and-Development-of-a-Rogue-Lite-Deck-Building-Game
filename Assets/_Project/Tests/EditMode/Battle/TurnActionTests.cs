using System;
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
    public class TurnActionTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private CardFactory factory;
        private BattleSystem battle;

        // A started battle with two enemies that never act. Enemy tests build their own battle.
        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            battle = CreateBattle(
                new FakeEnemyDefinition("enemy_first", 10),
                new FakeEnemyDefinition("enemy_second", 10));
        }

        // Functional cards

        [Test]
        public void ResolveTurn_FunctionalHealCard_HealsItsOwner()
        {
            soul.Health.TakeDamage(5);
            body.Health.TakeDamage(5);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
            Assert.AreEqual(5, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_FunctionalDamageCard_DamagesFirstEnemy()
        {
            PlaceActive(CreateFunctionalCard(soul, DamageEachTurn(3)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(7, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(10, battle.Enemies[1].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_FunctionalCards_ActFromLeftToRight()
        {
            soul.Health.TakeDamage(5);

            // The right card is placed first, so placement order cannot pass this test.
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2)), 1);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(1)), 0);
            var seenHealth = new List<int>();
            soul.Health.Changed += health => seenHealth.Add(health.Current);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { 6, 8 }, seenHealth);
        }

        [Test]
        public void ResolveTurn_FunctionalCardWithTwoEffects_RunsBoth()
        {
            soul.Health.TakeDamage(5);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2), DamageEachTurn(3)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
            Assert.AreEqual(7, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [TestCase(EffectKind.AddDamage)]
        [TestCase(EffectKind.AddAttacks)]
        public void ResolveTurn_FunctionalModifierEffect_IsNotRun(EffectKind kind)
        {
            PlaceActive(CreateFunctionalCard(soul, ModifierEachTurn(kind, 2)), 0);

            Assert.DoesNotThrow(() => battle.ResolveTurn());
        }

        [Test]
        public void ResolveTurn_OnPlacedEffect_IsNotRun()
        {
            soul.Health.TakeDamage(5);
            var onPlaced = new FakeEffectDefinition(EffectKind.Heal, 2, null, EffectTrigger.OnPlaced);
            PlaceActive(CreateFunctionalCard(soul, onPlaced), 0);

            battle.ResolveTurn();

            Assert.AreEqual(5, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_InactiveFunctionalCard_DoesNotAct()
        {
            soul.Health.TakeDamage(5);
            PlaceInSlot(CreateFunctionalCard(soul, HealEachTurn(2)), SlotType.Functional, 0);

            battle.ResolveTurn();

            Assert.AreEqual(5, soul.Health.Current);
        }

        // Attack cards

        [Test]
        public void ResolveTurn_AttackCard_HitsAsOftenAsAttacksPerTurn()
        {
            PlaceInSlot(CreateAttackCard(soul, 2, DamageEachTurn(3)), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.AreEqual(4, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_FunctionalCards_ActBeforeAttackCards()
        {
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(3)), SlotType.Attack, 0);
            PlaceActive(CreateFunctionalCard(soul, DamageEachTurn(4)), 0);
            var seenHealth = new List<int>();
            battle.Enemies[0].GetHealth(CharacterType.Soul).Changed += health => seenHealth.Add(health.Current);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { 6, 3 }, seenHealth);
        }

        [Test]
        public void ResolveTurn_AttackCards_ActFromLeftToRight()
        {
            // The right card is placed first, so placement order cannot pass this test.
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(2)), SlotType.Attack, 1);
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(1)), SlotType.Attack, 0);
            var seenHealth = new List<int>();
            battle.Enemies[0].GetHealth(CharacterType.Soul).Changed += health => seenHealth.Add(health.Current);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { 9, 7 }, seenHealth);
        }

        [Test]
        public void ResolveTurn_FirstAttackCardDefeatsEnemy_SecondCardHitsNextEnemy()
        {
            EmptyOtherBars(0);
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(10)), SlotType.Attack, 0);
            PlaceInSlot(CreateAttackCard(body, 1, DamageEachTurn(3)), SlotType.Attack, 1);

            battle.ResolveTurn();

            Assert.IsFalse(battle.Enemies[0].IsAlive);
            Assert.AreEqual(7, battle.Enemies[1].GetHealth(CharacterType.Body).Current);
        }

        [Test]
        public void ResolveTurn_FirstHitDefeatsEnemy_SecondHitOfSameCardHitsNextEnemy()
        {
            EmptyOtherBars(0);
            battle.Enemies[0].GetHealth(CharacterType.Soul).TakeDamage(5);
            PlaceInSlot(CreateAttackCard(soul, 2, DamageEachTurn(6)), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.IsFalse(battle.Enemies[0].IsAlive);
            Assert.AreEqual(4, battle.Enemies[1].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_AddedDamage_IncreasesEveryHit()
        {
            PlaceInSlot(CreateAttackCard(soul, 2, DamageEachTurn(2)), SlotType.Attack, 0);
            PlaceActive(CreateFunctionalCard(soul, ModifierEachTurn(EffectKind.AddDamage, 1)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(4, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_AddedAttacks_IncreaseNumberOfHits()
        {
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(3)), SlotType.Attack, 0);
            PlaceActive(CreateFunctionalCard(soul, ModifierEachTurn(EffectKind.AddAttacks, 1)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(4, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_AttackCardHealEffect_RunsUnchangedOnEveryHit()
        {
            soul.Health.TakeDamage(5);
            PlaceInSlot(CreateAttackCard(soul, 2, HealEachTurn(2)), SlotType.Attack, 0);
            PlaceActive(CreateFunctionalCard(soul, ModifierEachTurn(EffectKind.AddDamage, 3)), 0);

            battle.ResolveTurn();

            Assert.AreEqual(9, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_AttackCardOnPlacedEffect_IsNotRun()
        {
            var onPlaced = new FakeEffectDefinition(
                EffectKind.Damage, 3, new FakeDamageType("damage_test"), EffectTrigger.OnPlaced);
            PlaceInSlot(CreateAttackCard(soul, 1, onPlaced), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.AreEqual(10, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_AttackCardWithoutAttacksPerTurn_Throws()
        {
            CardInstance card = CreateCard(
                CardCategory.Attack, soul, CreateNoProperties(), DamageEachTurn(3));
            PlaceInSlot(card, SlotType.Attack, 0);

            // Missing card data must be visible, not skipped.
            Assert.Throws<ArgumentException>(() => battle.ResolveTurn());
        }

        // Defense cards

        [Test]
        public void ResolveTurn_DefenseCard_ChangesNothing()
        {
            CardInstance card = CreateCard(
                CardCategory.Defense, soul, CreateNoProperties(), DamageEachTurn(3));
            PlaceInSlot(card, SlotType.Defense, 0);

            battle.ResolveTurn();

            Assert.AreEqual(10, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
            Assert.AreSame(card, GetSlot(SlotType.Defense, 0).Occupant);
        }

        // Enemies

        [Test]
        public void ResolveTurn_EnemyCountdownAboveZero_OnlyCountsDown()
        {
            battle = CreateBattle(new FakeEnemyDefinition(
                "enemy_test", 10, CreateAction(2, CharacterType.Soul, DamageEachTurn(3))));

            battle.ResolveTurn();

            Assert.AreEqual(10, soul.Health.Current);
            Assert.AreEqual(1, battle.Enemies[0].TurnsUntilAction);
        }

        [Test]
        public void ResolveTurn_EnemyCountdownReachesZero_HitsNamedCharacter()
        {
            battle = CreateBattle(new FakeEnemyDefinition(
                "enemy_test", 10, CreateAction(2, CharacterType.Body, DamageEachTurn(3))));

            battle.ResolveTurn();
            battle.ResolveTurn();

            Assert.AreEqual(7, body.Health.Current);
            Assert.AreEqual(10, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_EnemyActed_StartsCountdownOfNextAction()
        {
            EnemyAction second = CreateAction(3, CharacterType.Body, DamageEachTurn(1));
            battle = CreateBattle(new FakeEnemyDefinition(
                "enemy_test", 10, CreateAction(1, CharacterType.Soul, DamageEachTurn(1)), second));

            battle.ResolveTurn();

            Assert.AreSame(second, battle.Enemies[0].NextAction);
            Assert.AreEqual(3, battle.Enemies[0].TurnsUntilAction);
        }

        [Test]
        public void ResolveTurn_EnemyActionWithTwoEffects_BothHitItsOwnTarget()
        {
            // The next action has another target, so choosing it too early is visible.
            battle = CreateBattle(new FakeEnemyDefinition(
                "enemy_test", 10,
                CreateAction(1, CharacterType.Soul, DamageEachTurn(1), DamageEachTurn(2)),
                CreateAction(3, CharacterType.Body, DamageEachTurn(5))));

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
            Assert.AreEqual(10, body.Health.Current);
        }

        [Test]
        public void ResolveTurn_EnemyEffect_RunsWithAnyTrigger()
        {
            var onPlaced = new FakeEffectDefinition(
                EffectKind.Damage, 3, new FakeDamageType("damage_test"), EffectTrigger.OnPlaced);
            battle = CreateBattle(new FakeEnemyDefinition(
                "enemy_test", 10, CreateAction(1, CharacterType.Soul, onPlaced)));

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_Enemies_ActInEncounterOrder()
        {
            battle = CreateBattle(
                new FakeEnemyDefinition(
                    "enemy_first", 10, CreateAction(1, CharacterType.Soul, DamageEachTurn(1))),
                new FakeEnemyDefinition(
                    "enemy_second", 10, CreateAction(1, CharacterType.Soul, DamageEachTurn(2))));
            var seenHealth = new List<int>();
            soul.Health.Changed += health => seenHealth.Add(health.Current);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { 9, 7 }, seenHealth);
        }

        [Test]
        public void ResolveTurn_EnemyDefeatedByCardsInItsOwnTurn_DoesNotAct()
        {
            battle = CreateBattle(
                new FakeEnemyDefinition(
                    "enemy_first", 10, CreateAction(1, CharacterType.Soul, DamageEachTurn(3))),
                new FakeEnemyDefinition("enemy_second", 10));
            EmptyOtherBars(0);
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(10)), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.IsFalse(battle.Enemies[0].IsAlive);
            Assert.AreEqual(10, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_EnemyActsInThisTurn_AttackCardsActToo()
        {
            battle = CreateBattle(new FakeEnemyDefinition(
                "enemy_test", 10, CreateAction(1, CharacterType.Soul, DamageEachTurn(1))));
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(3)), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.AreEqual(9, soul.Health.Current);
            Assert.AreEqual(7, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        // Duration of functional cards

        [Test]
        public void ResolveTurn_FunctionalCardWithDurationThree_WorksForExactlyThreeTurns()
        {
            soul.Health.TakeDamage(9);
            PlaceActive(CreateTimedCard(soul, 3, HealEachTurn(1)), 0);

            for (int i = 0; i < 4; i++)
            {
                battle.ResolveTurn();
            }

            Assert.AreEqual(4, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_FunctionalCardWithTurnsLeft_StaysInSlot()
        {
            FunctionalCard card = CreateTimedCard(soul, 3, HealEachTurn(1));
            PlaceActive(card, 0);

            battle.ResolveTurn();
            battle.ResolveTurn();

            Assert.AreEqual(1, card.RemainingTurns);
            Assert.AreSame(card, GetSlot(SlotType.Functional, 0).Occupant);
            Assert.AreEqual(0, battle.DiscardPile.Count);
        }

        [Test]
        public void ResolveTurn_FunctionalCardExpires_LeavesSlotAndGoesToDiscardPile()
        {
            FunctionalCard card = CreateTimedCard(soul, 1, HealEachTurn(1));
            PlaceActive(card, 0);

            battle.ResolveTurn();

            Assert.IsFalse(card.IsActive);
            Assert.IsTrue(GetSlot(SlotType.Functional, 0).IsEmpty);
            Assert.AreEqual(1, battle.DiscardPile.Count);
        }

        [Test]
        public void ResolveTurn_FunctionalCardExpires_RaisesCardRemovedAfterTheChange()
        {
            FunctionalCard card = CreateTimedCard(soul, 1, HealEachTurn(1));
            PlaceActive(card, 0);
            var removed = new List<CardInstance>();
            bool wasSlotEmpty = false;
            int discardCount = 0;
            battle.Events.CardRemoved += sent =>
            {
                removed.Add(sent);
                wasSlotEmpty = GetSlot(SlotType.Functional, 0).IsEmpty;
                discardCount = battle.DiscardPile.Count;
            };

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { card }, removed);
            Assert.IsTrue(wasSlotEmpty);
            Assert.AreEqual(1, discardCount);
        }

        [Test]
        public void ResolveTurn_AddedDamageWithDurationOne_ChangesOnlyOneTurn()
        {
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(2)), SlotType.Attack, 0);
            PlaceActive(CreateTimedCard(soul, 1, ModifierEachTurn(EffectKind.AddDamage, 1)), 0);

            battle.ResolveTurn();
            battle.ResolveTurn();

            // 3 damage in the first turn, 2 in the second.
            Assert.AreEqual(5, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
        }

        [Test]
        public void ResolveTurn_BattleEnds_DurationDoesNotAdvance()
        {
            battle = CreateBattle(new FakeEnemyDefinition("enemy_test", 10));
            EmptyOtherBars(0);
            FunctionalCard card = CreateTimedCard(soul, 3, DamageEachTurn(10));
            PlaceActive(card, 0);

            battle.ResolveTurn();

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(3, card.RemainingTurns);
        }

        [Test]
        public void ResolveTurn_FunctionalCardExpires_TurnResolvedIsRaisedLast()
        {
            PlaceActive(CreateTimedCard(soul, 1, HealEachTurn(1)), 0);
            var raised = new List<string>();
            battle.Events.CardRemoved += _ => raised.Add("CardRemoved");
            battle.Events.TurnResolved += _ => raised.Add("TurnResolved");

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "CardRemoved", "TurnResolved" }, raised);
        }

        [Test]
        public void ResolveTurn_CardRemovedListenerEndsBattle_DoesNotRaiseTurnResolved()
        {
            battle = CreateBattle(new FakeEnemyDefinition("enemy_test", 10));
            PlaceActive(CreateTimedCard(soul, 1, HealEachTurn(1)), 0);
            int raisedCount = 0;
            battle.Events.TurnResolved += _ => raisedCount++;
            EmptyOtherBars(0);
            battle.Events.CardRemoved += _ => battle.Enemies[0].GetHealth(CharacterType.Soul).TakeDamage(10);

            battle.ResolveTurn();

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(0, raisedCount);
        }

        // Queued commands run before the cards

        [Test]
        public void ResolveTurn_FunctionalCardPlacedByQueuedCommand_ActsInSameTurn()
        {
            soul.Health.TakeDamage(5);
            FunctionalCard card = CreateFunctionalCard(soul, HealEachTurn(2));
            battle.Hand.Add(card);
            battle.Request(new PlaceCardCommand(card, soul, GetSlot(SlotType.Functional, 0)));

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
        }

        [Test]
        public void ResolveTurn_FunctionalCardRemovedByQueuedCommand_DoesNotAct()
        {
            soul.Health.TakeDamage(5);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2)), 0);
            battle.Request(new RemoveCardCommand(GetSlot(SlotType.Functional, 0)));

            battle.ResolveTurn();

            Assert.AreEqual(5, soul.Health.Current);
        }

        // Outcome

        [Test]
        public void ResolveTurn_LastEnemyFalls_BattleEndsAfterAllCardsActed()
        {
            EmptyOtherBars(0);
            EmptyOtherBars(1);
            battle.Enemies[1].GetHealth(CharacterType.Soul).TakeDamage(10);
            soul.Health.TakeDamage(5);
            PlaceActive(CreateFunctionalCard(soul, DamageEachTurn(10)), 0);
            PlaceActive(CreateFunctionalCard(soul, HealEachTurn(2)), 1);
            int healthWhenEnded = 0;
            battle.Events.BattleEnded += _ => healthWhenEnded = soul.Health.Current;

            battle.ResolveTurn();

            Assert.AreEqual(7, healthWhenEnded);
        }

        [Test]
        public void ResolveTurn_HitsLeftAfterLastEnemyFalls_EndsWithVictory()
        {
            EmptyOtherBars(0);
            EmptyOtherBars(1);
            PlaceInSlot(CreateAttackCard(soul, 3, DamageEachTurn(10)), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Victory, battle.Result);
        }

        [Test]
        public void ResolveTurn_EnemyDefeatsCharacter_EndsWithDefeat()
        {
            battle = CreateBattle(new FakeEnemyDefinition(
                "enemy_test", 10, CreateAction(1, CharacterType.Mind, DamageEachTurn(10))));

            battle.ResolveTurn();

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Defeat, battle.Result);
        }

        [Test]
        public void ResolveTurn_CharacterAndLastEnemyFallInSameStep_GivesDefeat()
        {
            battle = CreateBattle(new FakeEnemyDefinition("enemy_test", 10));
            EmptyOtherBars(0);
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(10)), SlotType.Attack, 0);

            // The character falls after the enemy, so an outcome checked too early would be victory.
            battle.Enemies[0].GetHealth(CharacterType.Soul).Died += _ => body.Health.TakeDamage(10);

            battle.ResolveTurn();

            Assert.AreEqual(BattleResult.Defeat, battle.Result);
        }

        [TestCase(CharacterType.Soul)]
        [TestCase(CharacterType.Body)]
        [TestCase(CharacterType.Mind)]
        public void ResolveTurn_AttackDamagesOnlyOwnersBar(CharacterType type)
        {
            Character owner = battle.Characters.First(c => c.Type == type);
            PlaceInSlot(CreateAttackCard(owner, 1, DamageEachTurn(3)), SlotType.Attack, 0);

            battle.ResolveTurn();

            foreach (Character character in battle.Characters)
            {
                int expected = character.Type == type ? 7 : 10;
                Assert.AreEqual(expected, battle.Enemies[0].GetHealth(character.Type).Current);
            }
        }

        [TestCase(CharacterType.Soul)]
        [TestCase(CharacterType.Body)]
        [TestCase(CharacterType.Mind)]
        public void ResolveTurn_EmptyBar_TargetsNextEnemy(CharacterType type)
        {
            Character owner = battle.Characters.First(c => c.Type == type);
            battle.Enemies[0].GetHealth(type).TakeDamage(10);
            PlaceInSlot(CreateAttackCard(owner, 1, DamageEachTurn(3)), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.IsTrue(battle.Enemies[0].IsAlive);
            Assert.AreEqual(0, battle.Enemies[0].GetHealth(type).Current);
            Assert.AreEqual(7, battle.Enemies[1].GetHealth(type).Current);
        }

        [TestCase(CharacterType.Soul)]
        [TestCase(CharacterType.Body)]
        [TestCase(CharacterType.Mind)]
        public void ResolveTurn_AllMatchingBarsEmpty_SkipsDamage(CharacterType type)
        {
            Character owner = battle.Characters.First(c => c.Type == type);
            foreach (Enemy enemy in battle.Enemies)
            {
                enemy.GetHealth(type).TakeDamage(10);
            }

            PlaceInSlot(CreateAttackCard(owner, 1, DamageEachTurn(3)), SlotType.Attack, 0);

            battle.ResolveTurn();

            foreach (Enemy enemy in battle.Enemies)
            {
                foreach (Character character in battle.Characters)
                {
                    int expected = character.Type == type ? 0 : 10;
                    Assert.AreEqual(expected, enemy.GetHealth(character.Type).Current);
                }
            }

            Assert.AreEqual(BattleStatus.Active, battle.Status);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void ResolveTurn_EnemyWithEmptyBars_StillActs(int emptyBars)
        {
            battle = CreateBattle(new FakeEnemyDefinition(
                "enemy_test", 10, CreateAction(2, CharacterType.Soul, DamageEachTurn(3))));
            Enemy enemy = battle.Enemies[0];
            enemy.GetHealth(CharacterType.Soul).TakeDamage(10);
            if (emptyBars == 2)
            {
                enemy.GetHealth(CharacterType.Body).TakeDamage(10);
            }

            battle.ResolveTurn();

            Assert.IsTrue(enemy.IsAlive);
            Assert.AreEqual(1, enemy.TurnsUntilAction);
            Assert.AreEqual(10, soul.Health.Current);

            battle.ResolveTurn();

            Assert.AreEqual(7, soul.Health.Current);
            Assert.AreEqual(BattleStatus.Active, battle.Status);
        }

        [Test]
        public void ResolveTurn_ExcessDamage_DoesNotHitNextEnemy()
        {
            PlaceInSlot(CreateAttackCard(soul, 1, DamageEachTurn(30)), SlotType.Attack, 0);

            battle.ResolveTurn();

            Assert.AreEqual(0, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
            Assert.AreEqual(10, battle.Enemies[1].GetHealth(CharacterType.Soul).Current);
            Assert.IsTrue(battle.Enemies[0].IsAlive);
        }

        [Test]
        public void Battle_EndsOnlyWhenAllEnemyBarsAreEmpty()
        {
            Enemy first = battle.Enemies[0];
            Enemy second = battle.Enemies[1];

            EmptyOtherBars(0);
            first.GetHealth(CharacterType.Soul).TakeDamage(10);

            Assert.IsFalse(first.IsAlive);
            Assert.AreEqual(BattleStatus.Active, battle.Status);

            second.GetHealth(CharacterType.Soul).TakeDamage(10);
            second.GetHealth(CharacterType.Body).TakeDamage(10);

            Assert.IsTrue(second.IsAlive);
            Assert.AreEqual(BattleStatus.Active, battle.Status);

            second.GetHealth(CharacterType.Mind).TakeDamage(10);

            Assert.IsFalse(second.IsAlive);
            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Victory, battle.Result);
        }

        // Helpers

        private void EmptyOtherBars(int index)
        {
            Enemy enemy = battle.Enemies[index];
            Health bodyBar = enemy.GetHealth(CharacterType.Body);
            Health mindBar = enemy.GetHealth(CharacterType.Mind);
            bodyBar.TakeDamage(bodyBar.Maximum);
            mindBar.TakeDamage(mindBar.Maximum);
        }

        private BattleSystem CreateBattle(params IEnemyDefinition[] enemies)
        {
            var created = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", enemies),
                new SeededRandom(1), 3, 3, 3, 2, 2, 5,
                new CardInstance[0], new FunctionalCard[0]));
            created.Start();
            return created;
        }

        private static EnemyAction CreateAction(
            int countdownTurns, CharacterType target, params IEffectDefinition[] effects)
        {
            return new EnemyAction(effects, countdownTurns, target);
        }

        // The default trigger of FakeEffectDefinition is OnPlaced, so EachTurn is always given.
        private static FakeEffectDefinition DamageEachTurn(int amount)
        {
            return new FakeEffectDefinition(
                EffectKind.Damage, amount, new FakeDamageType("damage_test"), EffectTrigger.EachTurn);
        }

        private static FakeEffectDefinition HealEachTurn(int amount)
        {
            return new FakeEffectDefinition(EffectKind.Heal, amount, null, EffectTrigger.EachTurn);
        }

        private static FakeEffectDefinition ModifierEachTurn(EffectKind kind, int amount)
        {
            return new FakeEffectDefinition(kind, amount, null, EffectTrigger.EachTurn);
        }

        private static CardProperties CreateNoProperties()
        {
            return new CardProperties(new (PropertyKey, int)[0]);
        }

        // For tests that do not depend on the duration: long enough for one turn.
        private FunctionalCard CreateFunctionalCard(Character owner, params IEffectDefinition[] effects)
        {
            return CreateTimedCard(owner, 3, effects);
        }

        private FunctionalCard CreateTimedCard(
            Character owner, int durationTurns, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, durationTurns) });
            return (FunctionalCard)CreateCard(CardCategory.Functional, owner, properties, effects);
        }

        private CardInstance CreateAttackCard(
            Character owner, int attacksPerTurn, params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { (PropertyKey.AttacksPerTurn, attacksPerTurn) });
            return CreateCard(CardCategory.Attack, owner, properties, effects);
        }

        private CardInstance CreateCard(
            CardCategory category, Character owner, CardProperties properties, params IEffectDefinition[] effects)
        {
            var definition = new FakeCardDefinition("card_test", category, properties, effects, owner.Type);
            return factory.Create(definition, owner);
        }

        // Puts the card into the slot without a command, so a test does not depend on the hand.
        private void PlaceInSlot(CardInstance card, SlotType type, int slotIndex)
        {
            Assert.IsTrue(battle.Slots.TryPlace(card, GetSlot(type, slotIndex)));
        }

        private void PlaceActive(FunctionalCard card, int slotIndex)
        {
            PlaceInSlot(card, SlotType.Functional, slotIndex);
            card.BeginActivation();
        }

        private CardSlot GetSlot(SlotType type, int index)
        {
            return battle.Slots.Slots.Where(slot => slot.Type == type).ElementAt(index);
        }
    }
}
