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

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 10);
            body = new Character(CharacterType.Body, 10);
            mind = new Character(CharacterType.Mind, 10);
            factory = new CardFactory();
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
                new[] { soul, body, mind }, new SeededRandom(1), 3, 3, 3, 1, 2, 3,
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

        // ---------------------------------------------------------------- helpers

        // Slots 1/2/3 so that a swapped number is visible; hand limits 2/2/5.
        private BattleSetup CreateSetup(IReadOnlyList<CardInstance> hand, IReadOnlyList<FunctionalCard> drawPile)
        {
            return new BattleSetup(new[] { soul, body, mind }, new SeededRandom(1), 1, 2, 3, 2, 2, 5, hand, drawPile);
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