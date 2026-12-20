using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Decks;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Battle
{
    /// <summary>The single entry point for everything that changes a battle.</summary>
    public sealed class BattleSystem
    {
        // Accepted commands that wait for the turn boundary, in the order they were requested.
        private readonly List<IBattleCommand> pendingCommands = new List<IBattleCommand>();

        public BattleStatus Status { get; private set; }
        public TurnSystem Turns { get; }
        public SlotArea Slots { get; }
        public PlayerHand Hand { get; }
        public DrawPile DrawPile { get; }
        public DiscardPile DiscardPile { get; }
        public IReadOnlyList<Character> Characters { get; }
        public BattleEvents Events { get; }

        public BattleSystem(BattleSetup setup)
        {
            if (setup == null)
            {
                throw new ArgumentNullException(nameof(setup));
            }

            // Every starting card is checked before anything is built.
            CheckOwners(setup);

            // BattleSetup already holds read-only copies, so the list can be shared.
            Characters = setup.Characters;

            // SlotArea and PlayerHand check their own numbers in their constructors.
            Slots = new SlotArea(setup.AttackSlots, setup.DefenseSlots, setup.FunctionalSlots);
            Hand = new PlayerHand(setup.AttackHandLimit, setup.DefenseHandLimit, setup.FunctionalHandLimit);
            foreach (CardInstance card in setup.StartingHand)
            {
                Hand.Add(card);
            }

            DrawPile = new DrawPile();
            DrawPile.Receive(setup.StartingDrawPile);
            DiscardPile = new DiscardPile();

            Turns = new TurnSystem();
            Events = new BattleEvents();
            Status = BattleStatus.NotStarted;
        }

        public void Start()
        {
            // Start is called once by the code that builds the battle, not by the player.
            if (Status != BattleStatus.NotStarted)
            {
                throw new InvalidOperationException($"Start cannot be called while the battle is {Status}.");
            }

            Status = BattleStatus.Active;
        }

        public CommandResult Request(IBattleCommand command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (Status != BattleStatus.Active)
            {
                return ReportRejection(CommandResult.Reject(RejectReason.BattleNotActive));
            }

            // The command is checked at once, so the player gets an answer at once.
            CommandResult result = command.Validate(this);
            if (!result.Accepted)
            {
                return ReportRejection(result);
            }

            // A turn is running: the command waits and is applied at the turn boundary.
            pendingCommands.Add(command);
            return result;
        }

        private CommandResult ReportRejection(CommandResult result)
        {
            Events.RaiseCommandRejected(result);
            return result;
        }

        private static void CheckOwners(BattleSetup setup)
        {
            foreach (CardInstance card in setup.StartingHand)
            {
                CheckOwner(card, setup.Characters);
            }

            foreach (FunctionalCard card in setup.StartingDrawPile)
            {
                CheckOwner(card, setup.Characters);
            }
        }

        private static void CheckOwner(CardInstance card, IReadOnlyList<Character> characters)
        {
            foreach (Character character in characters)
            {
                if (ReferenceEquals(card.Owner, character))
                {
                    return;
                }
            }

            throw new ArgumentException(
                $"The owner of card {card.InstanceId} is not one of the battle characters.", "setup");
        }
    }
}