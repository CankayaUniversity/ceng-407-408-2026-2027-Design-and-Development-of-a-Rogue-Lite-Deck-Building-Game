using System;
using System.Collections.Generic;
using NUnit.Framework;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;

namespace Corpanimente.Tests.Battle
{
    public class BattleSystemTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private CardFactory factory;
        private FakeEncounterDefinition encounter;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
            encounter = new FakeEncounterDefinition("encounter_test", new FakeEnemyDefinition("enemy_test", 20));
        }

        // ---------------------------------------------------------------- construction

        [Test]
        public void Constructor_NullSetup_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new BattleSystem(null));
        }

        [Test]
        public void Constructor_NewBattle_IsNotStarted()
        {
            var battle = new BattleSystem(CreateSetup());

            Assert.AreEqual(BattleStatus.NotStarted, battle.Status);
        }

        [Test]
        public void Constructor_NewBattle_TurnsRunningAtTurnZero()
        {
            var battle = new BattleSystem(CreateSetup());

            Assert.AreEqual(TurnState.Running, battle.Turns.State);
            Assert.AreEqual(0, battle.Turns.TurnIndex);
        }

        [Test]
        public void Constructor_Characters_AreSetupCharactersInOrder()
        {
            var battle = new BattleSystem(CreateSetup());

            CollectionAssert.AreEqual(new[] { soul, body, mind }, battle.Characters);
        }

        [Test]
        public void Constructor_SlotCapacities_MatchSetup()
        {
            var battle = new BattleSystem(CreateSetup());

            Assert.AreEqual(1, battle.Slots.GetCapacity(SlotType.Attack));
            Assert.AreEqual(2, battle.Slots.GetCapacity(SlotType.Defense));
            Assert.AreEqual(3, battle.Slots.GetCapacity(SlotType.Functional));
        }

        [Test]
        public void Constructor_HandLimits_ComeFromSetup()
        {
            var setup = new BattleSetup(
                new[] { soul, body, mind }, encounter, new SeededRandom(1), 3, 3, 3, 1, 2, 3,
                new CardInstance[0], new FunctionalCard[0]);
            var battle = new BattleSystem(setup);

            battle.Hand.Add(CreateCard(CardCategory.Attack, soul));
            battle.Hand.Add(CreateCard(CardCategory.Defense, soul));
            battle.Hand.Add(CreateCard(CardCategory.Defense, body));
            battle.Hand.Add(CreateCard(CardCategory.Functional, soul));
            battle.Hand.Add(CreateCard(CardCategory.Functional, body));
            battle.Hand.Add(CreateCard(CardCategory.Functional, mind));

            Assert.IsFalse(battle.Hand.CanAdd(CreateCard(CardCategory.Attack, body)));
            Assert.IsFalse(battle.Hand.CanAdd(CreateCard(CardCategory.Defense, mind)));
            Assert.IsFalse(battle.Hand.CanAdd(CreateCard(CardCategory.Functional, soul)));
        }

        [Test]
        public void Constructor_StartingHand_IsInHandInOrder()
        {
            CardInstance attack = CreateCard(CardCategory.Attack, soul);
            CardInstance functional = CreateCard(CardCategory.Functional, mind);

            var battle = new BattleSystem(CreateSetup(new[] { attack, functional }, new FunctionalCard[0]));

            CollectionAssert.AreEqual(new[] { attack, functional }, battle.Hand.Cards);
        }

        [Test]
        public void Constructor_StartingDrawPile_IsInDrawPileInOrder()
        {
            FunctionalCard first = CreateFunctionalCard(body);
            FunctionalCard second = CreateFunctionalCard(mind);

            var battle = new BattleSystem(CreateSetup(new CardInstance[0], new[] { first, second }));

            Assert.AreEqual(2, battle.DrawPile.Count);
            Assert.AreSame(first, battle.DrawPile.TryDraw());
            Assert.AreSame(second, battle.DrawPile.TryDraw());
        }

        [Test]
        public void Constructor_DiscardPile_IsEmpty()
        {
            var battle = new BattleSystem(CreateSetup(new CardInstance[0], new[] { CreateFunctionalCard(soul) }));

            Assert.AreEqual(0, battle.DiscardPile.Count);
        }

        [Test]
        public void Constructor_HandCardOwnerNotInSetup_Throws()
        {
            var stranger = new Character(CharacterType.Soul, 10);
            CardInstance card = CreateCard(CardCategory.Attack, stranger);

            Assert.Throws<ArgumentException>(
                () => new BattleSystem(CreateSetup(new[] { card }, new FunctionalCard[0])));
        }

        [Test]
        public void Constructor_DrawPileCardOwnerNotInSetup_Throws()
        {
            var stranger = new Character(CharacterType.Mind, 10);
            FunctionalCard card = CreateFunctionalCard(stranger);

            Assert.Throws<ArgumentException>(
                () => new BattleSystem(CreateSetup(new CardInstance[0], new[] { card })));
        }

        [Test]
        public void Constructor_StartingHandOverLimit_Throws()
        {
            // CreateSetup allows two attack cards in the hand.
            var hand = new[]
            {
                CreateCard(CardCategory.Attack, soul),
                CreateCard(CardCategory.Attack, body),
                CreateCard(CardCategory.Attack, mind),
            };

            Assert.Throws<InvalidOperationException>(
                () => new BattleSystem(CreateSetup(hand, new FunctionalCard[0])));
        }

        // ---------------------------------------------------------------- start

        [Test]
        public void Start_NotStartedBattle_BecomesActive()
        {
            var battle = new BattleSystem(CreateSetup());

            battle.Start();

            Assert.AreEqual(BattleStatus.Active, battle.Status);
        }

        [Test]
        public void Start_CalledTwice_ThrowsAndStaysActive()
        {
            var battle = new BattleSystem(CreateSetup());
            battle.Start();

            Assert.Throws<InvalidOperationException>(() => battle.Start());
            Assert.AreEqual(BattleStatus.Active, battle.Status);
        }

        // ---------------------------------------------------------------- request

        [Test]
        public void Request_NullCommand_Throws()
        {
            BattleSystem battle = CreateStartedBattle();

            Assert.Throws<ArgumentNullException>(() => battle.Request(null));
        }

        [Test]
        public void Request_BeforeStart_RejectedWithBattleNotActive()
        {
            var battle = new BattleSystem(CreateSetup());

            CommandResult result = battle.Request(new FakeBattleCommand());

            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(RejectReason.BattleNotActive, result.Reason);
        }

        [Test]
        public void Request_BeforeStart_CommandIsNotApplied()
        {
            var battle = new BattleSystem(CreateSetup());
            var command = new FakeBattleCommand();

            battle.Request(command);

            Assert.AreEqual(0, command.ApplyCount);
        }

        [Test]
        public void Request_BeforeStart_RaisesCommandRejected()
        {
            var battle = new BattleSystem(CreateSetup());
            CommandResult raised = null;
            battle.Events.CommandRejected += rejected => raised = rejected;

            CommandResult result = battle.Request(new FakeBattleCommand());

            Assert.AreSame(result, raised);
        }

        [Test]
        public void Request_ValidateFails_ReturnsValidateResult()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand { NextResult = CommandResult.Reject(RejectReason.SlotOccupied) };

            CommandResult result = battle.Request(command);

            Assert.AreSame(command.NextResult, result);
        }

        [Test]
        public void Request_ValidateFails_CommandIsNotApplied()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand { NextResult = CommandResult.Reject(RejectReason.SlotOccupied) };

            battle.Request(command);

            Assert.AreEqual(0, command.ApplyCount);
        }

        [Test]
        public void Request_ValidateFails_RaisesCommandRejected()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand { NextResult = CommandResult.Reject(RejectReason.SlotOccupied) };
            CommandResult raised = null;
            battle.Events.CommandRejected += rejected => raised = rejected;

            battle.Request(command);

            Assert.AreSame(command.NextResult, raised);
        }

        [Test]
        public void Request_ValidCommandWhileTurnRunning_AcceptedButNotAppliedYet()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand();

            CommandResult result = battle.Request(command);

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(1, command.ValidateCount);
            Assert.AreEqual(0, command.ApplyCount);
        }

        // ---------------------------------------------------------------- resolve turn

        [Test]
        public void ResolveTurn_BeforeStart_Throws()
        {
            var battle = new BattleSystem(CreateSetup());

            Assert.Throws<InvalidOperationException>(() => battle.ResolveTurn());
        }

        [Test]
        public void ResolveTurn_TurnStopped_ThrowsAndAppliesNothing()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand();
            battle.Request(command);
            // Only the battle end (a later step) stops the turns; the test stops them directly.
            battle.Turns.Stop();

            Assert.Throws<InvalidOperationException>(() => battle.ResolveTurn());
            Assert.AreEqual(0, command.ApplyCount);
        }

        [Test]
        public void ResolveTurn_RunningTurn_CompletesTurn()
        {
            BattleSystem battle = CreateStartedBattle();

            battle.ResolveTurn();

            Assert.AreEqual(1, battle.Turns.TurnIndex);
            Assert.AreEqual(TurnState.Running, battle.Turns.State);
        }

        [Test]
        public void ResolveTurn_QueuedCommand_IsApplied()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand();
            battle.Request(command);

            battle.ResolveTurn();

            Assert.AreEqual(1, command.ApplyCount);
        }

        [Test]
        public void ResolveTurn_QueuedCommand_IsValidatedAgain()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand();
            battle.Request(command);

            battle.ResolveTurn();

            Assert.AreEqual(2, command.ValidateCount);
        }

        [Test]
        public void ResolveTurn_QueuedCommands_AppliedInRequestOrder()
        {
            BattleSystem battle = CreateStartedBattle();
            var applied = new List<FakeBattleCommand>();
            var first = new FakeBattleCommand();
            var second = new FakeBattleCommand();
            first.OnApply = _ => applied.Add(first);
            second.OnApply = _ => applied.Add(second);
            battle.Request(first);
            battle.Request(second);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { first, second }, applied);
        }

        [Test]
        public void ResolveTurn_QueuedCommands_AppliedBeforeTurnCompletes()
        {
            BattleSystem battle = CreateStartedBattle();
            int turnIndexDuringApply = -1;
            var command = new FakeBattleCommand { OnApply = b => turnIndexDuringApply = b.Turns.TurnIndex };
            battle.Request(command);

            battle.ResolveTurn();

            Assert.AreEqual(0, turnIndexDuringApply);
        }

        [Test]
        public void ResolveTurn_CommandNoLongerValid_IsNotApplied()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand();
            battle.Request(command);
            command.NextResult = CommandResult.Reject(RejectReason.SlotOccupied);

            battle.ResolveTurn();

            Assert.AreEqual(0, command.ApplyCount);
        }

        [Test]
        public void ResolveTurn_CommandNoLongerValid_RaisesCommandRejected()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand();
            battle.Request(command);
            command.NextResult = CommandResult.Reject(RejectReason.SlotOccupied);
            CommandResult raised = null;
            battle.Events.CommandRejected += rejected => raised = rejected;

            battle.ResolveTurn();

            Assert.AreSame(command.NextResult, raised);
        }

        [Test]
        public void ResolveTurn_OneCommandNoLongerValid_OthersStillApplied()
        {
            BattleSystem battle = CreateStartedBattle();
            var first = new FakeBattleCommand();
            var invalid = new FakeBattleCommand();
            var last = new FakeBattleCommand();
            battle.Request(first);
            battle.Request(invalid);
            battle.Request(last);
            invalid.NextResult = CommandResult.Reject(RejectReason.SlotOccupied);

            battle.ResolveTurn();

            Assert.AreEqual(1, first.ApplyCount);
            Assert.AreEqual(0, invalid.ApplyCount);
            Assert.AreEqual(1, last.ApplyCount);
        }

        [Test]
        public void ResolveTurn_CalledAgain_DoesNotApplySameCommandTwice()
        {
            BattleSystem battle = CreateStartedBattle();
            var command = new FakeBattleCommand();
            battle.Request(command);

            battle.ResolveTurn();
            battle.ResolveTurn();

            Assert.AreEqual(1, command.ApplyCount);
        }

        [Test]
        public void ResolveTurn_CommandRequestedDuringResolution_WaitsForNextTurn()
        {
            BattleSystem battle = CreateStartedBattle();
            var later = new FakeBattleCommand();
            var first = new FakeBattleCommand { OnApply = b => b.Request(later) };
            battle.Request(first);

            battle.ResolveTurn();
            Assert.AreEqual(0, later.ApplyCount);

            battle.ResolveTurn();
            Assert.AreEqual(1, later.ApplyCount);
        }

        // ---------------------------------------------------------------- pause and resume

        [Test]
        public void RequestPause_RunningTurn_StateIsPauseRequested()
        {
            BattleSystem battle = CreateStartedBattle();

            battle.RequestPause();

            Assert.AreEqual(TurnState.PauseRequested, battle.Turns.State);
        }

        [Test]
        public void RequestPause_RunningTurn_RaisesTurnStateChanged()
        {
            BattleSystem battle = CreateStartedBattle();
            var raised = new List<TurnState>();
            battle.Events.TurnStateChanged += state => raised.Add(state);

            battle.RequestPause();

            CollectionAssert.AreEqual(new[] { TurnState.PauseRequested }, raised);
        }

        [Test]
        public void RequestPause_BeforeStart_ChangesNothing()
        {
            var battle = new BattleSystem(CreateSetup());
            int raisedCount = 0;
            battle.Events.TurnStateChanged += _ => raisedCount++;

            battle.RequestPause();

            Assert.AreEqual(TurnState.Running, battle.Turns.State);
            Assert.AreEqual(0, raisedCount);
        }

        [Test]
        public void RequestPause_AlreadyRequested_RaisesNothing()
        {
            BattleSystem battle = CreateStartedBattle();
            battle.RequestPause();
            int raisedCount = 0;
            battle.Events.TurnStateChanged += _ => raisedCount++;

            battle.RequestPause();

            Assert.AreEqual(TurnState.PauseRequested, battle.Turns.State);
            Assert.AreEqual(0, raisedCount);
        }

        [Test]
        public void ResolveTurn_PauseRequested_WaitsBetweenTurns()
        {
            BattleSystem battle = CreateStartedBattle();
            battle.RequestPause();

            battle.ResolveTurn();

            Assert.AreEqual(TurnState.WaitingBetweenTurns, battle.Turns.State);
            Assert.AreEqual(1, battle.Turns.TurnIndex);
        }

        [Test]
        public void ResolveTurn_PauseRequested_RaisesTurnStateChanged()
        {
            BattleSystem battle = CreateStartedBattle();
            battle.RequestPause();
            var raised = new List<TurnState>();
            battle.Events.TurnStateChanged += state => raised.Add(state);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { TurnState.WaitingBetweenTurns }, raised);
        }

        [Test]
        public void ResolveTurn_RunningTurn_RaisesNoTurnStateChanged()
        {
            BattleSystem battle = CreateStartedBattle();
            int raisedCount = 0;
            battle.Events.TurnStateChanged += _ => raisedCount++;

            battle.ResolveTurn();

            Assert.AreEqual(0, raisedCount);
        }

        [Test]
        public void ResolveTurn_WaitingBetweenTurns_ThrowsAndChangesNothing()
        {
            BattleSystem battle = CreateWaitingBattle();

            Assert.Throws<InvalidOperationException>(() => battle.ResolveTurn());
            Assert.AreEqual(TurnState.WaitingBetweenTurns, battle.Turns.State);
            Assert.AreEqual(1, battle.Turns.TurnIndex);
        }

        [Test]
        public void Resume_WaitingBetweenTurns_TurnRunsAgain()
        {
            BattleSystem battle = CreateWaitingBattle();

            battle.Resume();

            Assert.AreEqual(TurnState.Running, battle.Turns.State);
        }

        [Test]
        public void Resume_WaitingBetweenTurns_RaisesTurnStateChanged()
        {
            BattleSystem battle = CreateWaitingBattle();
            var raised = new List<TurnState>();
            battle.Events.TurnStateChanged += state => raised.Add(state);

            battle.Resume();

            CollectionAssert.AreEqual(new[] { TurnState.Running }, raised);
        }

        [Test]
        public void Resume_PauseRequested_WithdrawsRequest()
        {
            BattleSystem battle = CreateStartedBattle();
            battle.RequestPause();

            battle.Resume();

            Assert.AreEqual(TurnState.Running, battle.Turns.State);
        }

        // ---------------------------------------------------------------- request while waiting

        [Test]
        public void Request_WhileWaitingBetweenTurns_AppliedImmediately()
        {
            BattleSystem battle = CreateWaitingBattle();
            var command = new FakeBattleCommand();

            CommandResult result = battle.Request(command);

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(1, command.ApplyCount);
        }

        [Test]
        public void Request_WhileWaitingBetweenTurns_InvalidCommandIsNotApplied()
        {
            BattleSystem battle = CreateWaitingBattle();
            var command = new FakeBattleCommand { NextResult = CommandResult.Reject(RejectReason.SlotOccupied) };

            battle.Request(command);

            Assert.AreEqual(0, command.ApplyCount);
        }

        [Test]
        public void Request_WhileWaitingBetweenTurns_NotAppliedAgainAfterResume()
        {
            BattleSystem battle = CreateWaitingBattle();
            var command = new FakeBattleCommand();
            battle.Request(command);

            battle.Resume();
            battle.ResolveTurn();

            Assert.AreEqual(1, command.ApplyCount);
        }

        [Test]
        public void Request_WhilePauseRequested_WaitsForResolveTurn()
        {
            // A pause is not instant: the current turn is still running.
            BattleSystem battle = CreateStartedBattle();
            battle.RequestPause();
            var command = new FakeBattleCommand();

            battle.Request(command);
            Assert.AreEqual(0, command.ApplyCount);

            battle.ResolveTurn();
            Assert.AreEqual(1, command.ApplyCount);
        }

        // ---------------------------------------------------------------- enemies

        [Test]
        public void Constructor_Enemies_OnePerDefinitionInOrder()
        {
            var first = new FakeEnemyDefinition("enemy_first", 20);
            var second = new FakeEnemyDefinition("enemy_second", 30);
            encounter = new FakeEncounterDefinition("encounter_test", first, second);

            var battle = new BattleSystem(CreateSetup());

            Assert.AreEqual(2, battle.Enemies.Count);
            Assert.AreSame(first, battle.Enemies[0].Definition);
            Assert.AreSame(second, battle.Enemies[1].Definition);
        }

        [Test]
        public void Constructor_Enemies_HaveFullHealthAndNoActionYet()
        {
            encounter = new FakeEncounterDefinition(
                "encounter_test", new FakeEnemyDefinition("enemy_test", 20, CreateAction(2)));

            var battle = new BattleSystem(CreateSetup());

            Assert.AreEqual(20, battle.Enemies[0].GetHealth(CharacterType.Soul).Current);
            Assert.IsNull(battle.Enemies[0].NextAction);
        }

        [Test]
        public void Start_Enemies_ChooseFirstActionAndCountdown()
        {
            EnemyAction firstAction = CreateAction(2);
            EnemyAction secondAction = CreateAction(4);
            encounter = new FakeEncounterDefinition(
                "encounter_test",
                new FakeEnemyDefinition("enemy_first", 20, firstAction, CreateAction(1)),
                new FakeEnemyDefinition("enemy_second", 20, secondAction));

            BattleSystem battle = CreateStartedBattle();

            Assert.AreSame(firstAction, battle.Enemies[0].NextAction);
            Assert.AreEqual(2, battle.Enemies[0].TurnsUntilAction);
            Assert.AreSame(secondAction, battle.Enemies[1].NextAction);
            Assert.AreEqual(4, battle.Enemies[1].TurnsUntilAction);
        }

        [Test]
        public void Start_EnemyWithoutActions_HasNoNextAction()
        {
            BattleSystem battle = CreateStartedBattle();

            Assert.IsNull(battle.Enemies[0].NextAction);
            Assert.IsFalse(battle.Enemies[0].AdvanceCountdown());
        }

        [Test]
        public void Start_SameDefinitionTwice_CountdownsAreSeparate()
        {
            var definition = new FakeEnemyDefinition("enemy_test", 20, CreateAction(3));
            encounter = new FakeEncounterDefinition("encounter_test", definition, definition);
            BattleSystem battle = CreateStartedBattle();

            battle.Enemies[0].AdvanceCountdown();

            Assert.AreEqual(2, battle.Enemies[0].TurnsUntilAction);
            Assert.AreEqual(3, battle.Enemies[1].TurnsUntilAction);
        }

        [Test]
        public void ChooseNextAction_SameSeed_GivesSameChoices()
        {
            encounter = new FakeEncounterDefinition(
                "encounter_test",
                new FakeEnemyDefinition("enemy_test", 20, CreateAction(1), CreateAction(2), CreateAction(3)));

            CollectionAssert.AreEqual(ChooseFiveActions(), ChooseFiveActions());
        }

        private static EnemyAction CreateAction(int countdownTurns)
        {
            return new EnemyAction(new IEffectDefinition[0], countdownTurns, CharacterType.Soul);
        }

        // Every call builds a new battle; CreateSetup always uses the same seed.
        private List<EnemyAction> ChooseFiveActions()
        {
            BattleSetup setup = CreateSetup();
            var battle = new BattleSystem(setup);
            battle.Start();

            var actions = new List<EnemyAction>();
            for (int i = 0; i < 5; i++)
            {
                actions.Add(battle.Enemies[0].NextAction);
                battle.Enemies[0].ChooseNextAction(battle, setup.Random);
            }

            return actions;
        }

        // ---------------------------------------------------------------- helpers
        

        // Slots 1/2/3 so that a swapped number is visible; hand limits 2/2/5.
        private BattleSetup CreateSetup(IReadOnlyList<CardInstance> hand, IReadOnlyList<FunctionalCard> drawPile)
        {
            return new BattleSetup(new[] { soul, body, mind }, encounter, new SeededRandom(1), 1, 2, 3, 2, 2, 5, hand, drawPile);
        }

        private BattleSetup CreateSetup()
        {
            return CreateSetup(new CardInstance[0], new FunctionalCard[0]);
        }

        private BattleSystem CreateStartedBattle()
        {
            var battle = new BattleSystem(CreateSetup());
            battle.Start();
            return battle;
        }

        // Started, pause requested and one turn resolved: the battle waits between turns.
        private BattleSystem CreateWaitingBattle()
        {
            BattleSystem battle = CreateStartedBattle();
            battle.RequestPause();
            battle.ResolveTurn();
            return battle;
        }

        private CardInstance CreateCard(CardCategory category, Character owner)
        {
            var definition = new FakeCardDefinition("card_" + category.ToString().ToLowerInvariant(), category, owner.Type);
            return factory.Create(definition, owner);
        }

        private FunctionalCard CreateFunctionalCard(Character owner)
        {
            return (FunctionalCard)CreateCard(CardCategory.Functional, owner);
        }
    }
}