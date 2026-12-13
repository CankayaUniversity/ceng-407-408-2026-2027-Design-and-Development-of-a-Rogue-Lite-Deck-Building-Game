using System;
using NUnit.Framework;
using Corpanimente.Rules.Battle;

namespace Corpanimente.Tests.Battle
{
    public class TurnSystemTests
    {
        [Test]
        public void New_StartsRunningAtTurnZero()
        {
            var turns = new TurnSystem();

            Assert.AreEqual(TurnState.Running, turns.State);
            Assert.AreEqual(0, turns.TurnIndex);
        }

        [Test]
        public void CompleteTurn_WhileRunning_CountsTurnAndKeepsRunning()
        {
            var turns = new TurnSystem();

            turns.CompleteTurn();

            Assert.AreEqual(1, turns.TurnIndex);
            Assert.AreEqual(TurnState.Running, turns.State);
        }

        [Test]
        public void RequestPause_WhileRunning_DoesNotPauseImmediately()
        {
            var turns = new TurnSystem();

            turns.RequestPause();

            Assert.AreEqual(TurnState.PauseRequested, turns.State);
            Assert.AreEqual(0, turns.TurnIndex);
        }

        [Test]
        public void CompleteTurn_AfterPauseRequested_WaitsBetweenTurns()
        {
            var turns = new TurnSystem();
            turns.RequestPause();

            turns.CompleteTurn();

            Assert.AreEqual(TurnState.WaitingBetweenTurns, turns.State);
            Assert.AreEqual(1, turns.TurnIndex);
        }

        [Test]
        public void Resume_WhileWaiting_StartsNextTurn()
        {
            var turns = CreateWaiting();

            turns.Resume();

            Assert.AreEqual(TurnState.Running, turns.State);
        }

        [Test]
        public void PauseCycle_RunningToWaitingAndResume_ReturnsToRunning()
        {
            var turns = new TurnSystem();

            turns.RequestPause();
            turns.CompleteTurn();
            turns.Resume();
            turns.CompleteTurn();

            Assert.AreEqual(TurnState.Running, turns.State);
            Assert.AreEqual(2, turns.TurnIndex);
        }

        [Test]
        public void Resume_WhilePauseRequested_CancelsPause()
        {
            var turns = new TurnSystem();
            turns.RequestPause();

            turns.Resume();
            turns.CompleteTurn();

            Assert.AreEqual(TurnState.Running, turns.State);
        }

        [Test]
        public void CompleteTurn_WhileWaiting_Throws()
        {
            var turns = CreateWaiting();

            Assert.Throws<InvalidOperationException>(() => turns.CompleteTurn());

            Assert.AreEqual(TurnState.WaitingBetweenTurns, turns.State);
            Assert.AreEqual(1, turns.TurnIndex);
        }

        [Test]
        public void CompleteTurn_AfterStop_Throws()
        {
            var turns = new TurnSystem();
            turns.Stop();

            Assert.Throws<InvalidOperationException>(() => turns.CompleteTurn());

            Assert.AreEqual(TurnState.Stopped, turns.State);
            Assert.AreEqual(0, turns.TurnIndex);
        }

        [Test]
        public void RequestPause_WhileWaiting_DoesNothing()
        {
            var turns = CreateWaiting();

            turns.RequestPause();

            Assert.AreEqual(TurnState.WaitingBetweenTurns, turns.State);
        }

        [Test]
        public void Stop_WhileRunning_Stops()
        {
            var turns = new TurnSystem();

            turns.Stop();

            Assert.AreEqual(TurnState.Stopped, turns.State);
        }

        [Test]
        public void Stop_WhilePauseRequested_StopsWithoutWaiting()
        {
            var turns = new TurnSystem();
            turns.RequestPause();

            turns.Stop();

            Assert.AreEqual(TurnState.Stopped, turns.State);
        }

        [Test]
        public void Stop_WhileWaiting_Stops()
        {
            var turns = CreateWaiting();

            turns.Stop();

            Assert.AreEqual(TurnState.Stopped, turns.State);
        }

        [Test]
        public void AfterStop_PauseAndResume_ChangeNothing()
        {
            var turns = new TurnSystem();
            turns.Stop();

            turns.RequestPause();
            turns.Resume();

            Assert.AreEqual(TurnState.Stopped, turns.State);
            Assert.AreEqual(0, turns.TurnIndex);
        }

        // Builds a battle that has finished one turn and is waiting for the player.
        private static TurnSystem CreateWaiting()
        {
            var turns = new TurnSystem();
            turns.RequestPause();
            turns.CompleteTurn();
            return turns;
        }
    }
}