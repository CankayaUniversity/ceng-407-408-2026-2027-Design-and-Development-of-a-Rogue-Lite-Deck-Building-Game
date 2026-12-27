using System;
using System.Collections.Generic;
using NUnit.Framework;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Battle
{
    public class BattleOutcomeTests
    {
        private BattleSystem battle;

        // A started battle: three characters with 10 health, two enemies with 20 health.
        [SetUp]
        public void SetUp()
        {
            var characters = new[]
            {
                new Character(CharacterType.Soul, 10),
                new Character(CharacterType.Body, 10),
                new Character(CharacterType.Mind, 10),
            };
            var encounter = new FakeEncounterDefinition(
                "encounter_test",
                new FakeEnemyDefinition("enemy_first", 20),
                new FakeEnemyDefinition("enemy_second", 20));
            var setup = new BattleSetup(
                characters, encounter, new SeededRandom(1), 1, 2, 3, 2, 2, 5,
                new CardInstance[0], new FunctionalCard[0]);

            battle = new BattleSystem(setup);
            battle.Start();
        }

        // ---------------------------------------------------------------- result

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ResolveTurn_CharacterFalls_EndsWithDefeat(int characterIndex)
        {
            ResolveTurnWith(() => KillCharacter(characterIndex));

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Defeat, battle.Result);
        }

        [Test]
        public void ResolveTurn_AllEnemiesFall_EndsWithVictory()
        {
            ResolveTurnWith(KillAllEnemies);

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Victory, battle.Result);
        }

        [Test]
        public void ResolveTurn_OneEnemyStillAlive_BattleGoesOn()
        {
            ResolveTurnWith(() => KillEnemy(0));

            Assert.AreEqual(BattleStatus.Active, battle.Status);
            Assert.AreEqual(1, battle.Turns.TurnIndex);
        }

        [Test]
        public void ResolveTurn_BothSidesFall_EndsWithDefeat()
        {
            // The enemies fall first, so the order inside the step must not matter.
            ResolveTurnWith(() =>
            {
                KillAllEnemies();
                KillCharacter(0);
            });

            Assert.AreEqual(BattleResult.Defeat, battle.Result);
        }

        // ---------------------------------------------------------------- end of the battle

        [Test]
        public void ResolveTurn_BattleEnds_RaisesBattleEndedOnce()
        {
            var raised = new List<BattleResult>();
            battle.Events.BattleEnded += result => raised.Add(result);

            ResolveTurnWith(() =>
            {
                KillCharacter(0);
                KillCharacter(1);
            });

            CollectionAssert.AreEqual(new[] { BattleResult.Defeat }, raised);
        }

        [Test]
        public void ResolveTurn_BattleEnds_StateIsCompleteWhenBattleEndedIsRaised()
        {
            BattleStatus status = BattleStatus.NotStarted;
            BattleResult result = BattleResult.Victory;
            TurnState turnState = TurnState.Running;
            battle.Events.BattleEnded += _ =>
            {
                status = battle.Status;
                result = battle.Result;
                turnState = battle.Turns.State;
            };

            ResolveTurnWith(() => KillCharacter(0));

            Assert.AreEqual(BattleStatus.Ended, status);
            Assert.AreEqual(BattleResult.Defeat, result);
            Assert.AreEqual(TurnState.Stopped, turnState);
        }

        [Test]
        public void ResolveTurn_BattleEnds_TurnIsNotCompleted()
        {
            ResolveTurnWith(KillAllEnemies);

            Assert.AreEqual(TurnState.Stopped, battle.Turns.State);
            Assert.AreEqual(0, battle.Turns.TurnIndex);
        }

        // ---------------------------------------------------------------- outside ResolveTurn

        [Test]
        public void CharacterFalls_OutsideResolveTurn_EndsAtOnceWithDefeat()
        {
            KillCharacter(1);

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Defeat, battle.Result);
            Assert.AreEqual(TurnState.Stopped, battle.Turns.State);
        }

        [Test]
        public void LastEnemyFalls_OutsideResolveTurn_EndsAtOnceWithVictory()
        {
            KillEnemy(0);
            Assert.AreEqual(BattleStatus.Active, battle.Status);

            KillEnemy(1);
            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Victory, battle.Result);
        }

        [Test]
        public void Request_WhileWaitingBetweenTurns_FallEndsBattleAtOnce()
        {
            battle.RequestPause();
            battle.ResolveTurn();

            battle.Request(new FakeBattleCommand { OnApply = _ => KillAllEnemies() });

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Victory, battle.Result);
        }

        [Test]
        public void CharacterFalls_InsideResolveTurn_BattleIsActiveUntilStepEnds()
        {
            BattleStatus statusInsideStep = BattleStatus.NotStarted;

            ResolveTurnWith(() =>
            {
                KillCharacter(0);
                statusInsideStep = battle.Status;
            });

            Assert.AreEqual(BattleStatus.Active, statusInsideStep);
            Assert.AreEqual(BattleStatus.Ended, battle.Status);
        }

        [Test]
        public void MoreFalls_AfterEnd_ChangeNothing()
        {
            var raised = new List<BattleResult>();
            battle.Events.BattleEnded += result => raised.Add(result);

            KillAllEnemies();
            KillCharacter(0);
            KillCharacter(1);

            CollectionAssert.AreEqual(new[] { BattleResult.Victory }, raised);
            Assert.AreEqual(BattleResult.Victory, battle.Result);
        }

                [Test]
        public void Request_BothSidesFallBetweenTurns_EndsWithDefeat()
        {
            battle.RequestPause();
            battle.ResolveTurn();

            // The enemies fall first, so the order inside the command must not matter.
            battle.Request(new FakeBattleCommand
            {
                OnApply = _ =>
                {
                    KillAllEnemies();
                    KillCharacter(0);
                }
            });

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(BattleResult.Defeat, battle.Result);
        }

        // ---------------------------------------------------------------- turn resolved

        [Test]
        public void ResolveTurn_TurnCompletes_RaisesTurnResolvedOncePerTurn()
        {
            var raised = new List<int>();
            battle.Events.TurnResolved += turnIndex => raised.Add(turnIndex);

            battle.ResolveTurn();
            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { 1, 2 }, raised);
        }

        [Test]
        public void ResolveTurn_PauseRequested_TurnIsWaitingWhenTurnResolvedIsRaised()
        {
            TurnState stateWhenRaised = TurnState.Running;
            battle.Events.TurnResolved += _ => stateWhenRaised = battle.Turns.State;
            battle.RequestPause();

            battle.ResolveTurn();

            Assert.AreEqual(TurnState.WaitingBetweenTurns, stateWhenRaised);
        }

        [Test]
        public void ResolveTurn_BattleEnds_DoesNotRaiseTurnResolved()
        {
            int raisedCount = 0;
            battle.Events.TurnResolved += _ => raisedCount++;

            ResolveTurnWith(KillAllEnemies);

            Assert.AreEqual(0, raisedCount);
        }

        [Test]
        public void ResolveTurn_ListenerEndsBattle_DoesNotRaiseTurnResolved()
        {
            int raisedCount = 0;
            battle.Events.TurnResolved += _ => raisedCount++;
            battle.Events.TurnStateChanged += state =>
            {
                if (state == TurnState.WaitingBetweenTurns)
                {
                    KillAllEnemies();
                }
            };
            battle.RequestPause();

            battle.ResolveTurn();

            Assert.AreEqual(BattleStatus.Ended, battle.Status);
            Assert.AreEqual(0, raisedCount);
        }

        // ---------------------------------------------------------------- after the end

        [Test]
        public void Request_AfterEnd_RejectedWithBattleNotActive()
        {
            ResolveTurnWith(KillAllEnemies);
            var command = new FakeBattleCommand();

            CommandResult result = battle.Request(command);

            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(RejectReason.BattleNotActive, result.Reason);
            Assert.AreEqual(0, command.ApplyCount);
        }

        [Test]
        public void ResolveTurn_AfterEnd_Throws()
        {
            ResolveTurnWith(KillAllEnemies);

            Assert.Throws<InvalidOperationException>(() => battle.ResolveTurn());
        }

        [Test]
        public void PauseAndResume_AfterEnd_ChangeNothing()
        {
            ResolveTurnWith(KillAllEnemies);

            battle.RequestPause();
            Assert.AreEqual(TurnState.Stopped, battle.Turns.State);

            battle.Resume();
            Assert.AreEqual(TurnState.Stopped, battle.Turns.State);
        }

        // ---------------------------------------------------------------- helpers

        // The damage happens inside ResolveTurn, while the queued command is applied.
        private void ResolveTurnWith(Action damage)
        {
            battle.Request(new FakeBattleCommand { OnApply = _ => damage() });
            battle.ResolveTurn();
        }

        private void KillCharacter(int index)
        {
            Health health = battle.Characters[index].Health;
            health.TakeDamage(health.Maximum);
        }

        private void KillEnemy(int index)
        {
            foreach (CharacterType type in new[] { CharacterType.Soul, CharacterType.Body, CharacterType.Mind })
            {
                Health health = battle.Enemies[index].GetHealth(type);
                health.TakeDamage(health.Maximum);
            }
        }

        private void KillAllEnemies()
        {
            for (int i = 0; i < battle.Enemies.Count; i++)
            {
                KillEnemy(i);
            }
        }
    }
}