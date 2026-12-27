using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Decks;
using Corpanimente.Rules.Effects;
using Corpanimente.Rules.Map;
using Corpanimente.Rules.Slots;

namespace Corpanimente.Rules.Battle
{
    /// <summary>The single entry point for everything that changes a battle.</summary>
    public sealed class BattleSystem
    {
        // Accepted commands that wait for the turn boundary, in the order they were requested.
        private readonly List<IBattleCommand> pendingCommands = new List<IBattleCommand>();
        private readonly EffectResolver effectResolver;
        private readonly AttackCalculator attackCalculator;
        private readonly DefenseCalculator defenseCalculator;

        // True while a step runs; falls in a step are checked together after it.
        private bool isResolvingStep;

        // The next number for CardTriggered and CardTriggerFailed. Starts at 0 in every turn.
        private int nextTriggerOrder;

        // True when the Aim card was already shown in this turn.
        private bool isAimReported;

        public BattleStatus Status { get; private set; }

        // Meaningful only when Status is Ended.
        public BattleResult Result { get; private set; }
        public TurnSystem Turns { get; }
        public SlotArea Slots { get; }
        public PlayerHand Hand { get; }
        public DrawPile DrawPile { get; }
        public DiscardPile DiscardPile { get; }
        public IReadOnlyList<Character> Characters { get; }
        public IReadOnlyList<Enemy> Enemies { get; }
        public BattleEvents Events { get; }

        // Internal: only the rules may use it. A view that read a number would change the battle.
        internal IRandom Random { get; }

        public BattleSystem(BattleSetup setup)
        {
            if (setup == null)
            {
                throw new ArgumentNullException(nameof(setup));
            }

            // Every starting card is checked before anything is built.
            CheckOwners(setup);

            Random = setup.Random;

            // BattleSetup already holds read-only copies, so the list can be shared.
            Characters = setup.Characters;
            Enemies = CreateEnemies(setup.Encounter);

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

            effectResolver = new EffectResolver(
                new IEffectHandler[]
                {
                    new DamageHandler(),
                    new HealHandler(),
                    new GrowNazarHandler(),
                    new ShiftGearHandler(),
                    new RaiseFibonacciLimitHandler()
                },
                new BattleTargetSelector());
            attackCalculator = new AttackCalculator();
            defenseCalculator = new DefenseCalculator();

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

            // Before the enemies choose, so their actions do not change the card order of a seed.
            DrawPile.Shuffle(Random);

            foreach (Character character in Characters)
            {
                character.Health.Died += HandleDied;
            }

            foreach (Enemy enemy in Enemies)
            {
                enemy.GetHealth(CharacterType.Soul).Died += HandleDied;
                enemy.GetHealth(CharacterType.Body).Died += HandleDied;
                enemy.GetHealth(CharacterType.Mind).Died += HandleDied;
                enemy.ChooseNextAction(this, Random);
            }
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

            if (Turns.State == TurnState.WaitingBetweenTurns)
            {
                // No turn is running, so there is no boundary to wait for.
                RunStep(() => command.Apply(this));
                return result;
            }

            // A turn is running: the command waits and is applied at the turn boundary.
            pendingCommands.Add(command);
            return result;
        }

        public void RequestPause()
        {
            // The pause button can be pressed at any time; outside an active battle it does nothing.
            if (Status != BattleStatus.Active)
            {
                return;
            }

            ChangeTurnState(Turns.RequestPause);
        }

        public void Resume()
        {
            if (Status != BattleStatus.Active)
            {
                return;
            }

            ChangeTurnState(Turns.Resume);
        }

        public void ResolveTurn()
        {
            // TurnClock calls this, not the player. A call at the wrong time is a bug in our code,
            // so it fails before anything changes.
            if (Status != BattleStatus.Active)
            {
                throw new InvalidOperationException($"ResolveTurn cannot be called while the battle is {Status}.");
            }

            if (Turns.State == TurnState.WaitingBetweenTurns || Turns.State == TurnState.Stopped)
            {
                throw new InvalidOperationException(
                    $"ResolveTurn cannot be called while the turn state is {Turns.State}.");
            }

            RunStep(RunTurnActions);
            if (Status == BattleStatus.Ended)
            {
                // The turns have stopped, so this turn is not completed.
                return;
            }

            AttackCardProgress.EndTurn(Slots, Hand);
            AdvanceFunctionalCards();

            // A listener of CardRemoved may have ended the battle.
            if (Status == BattleStatus.Active)
            {
                ChangeTurnState(Turns.CompleteTurn);
            }

            // A listener of TurnStateChanged may have ended the battle.
            if (Status == BattleStatus.Active)
            {
                Events.RaiseTurnResolved(Turns.TurnIndex);
            }
        }

        // A step is a group of changes that counts as one moment: the commands and actions of a turn,
        // or one command between turns. The outcome is checked once, at the end of the step.
        private void RunStep(Action step)
        {
            isResolvingStep = true;
            try
            {
                step();
            }
            finally
            {
                // Reset even if the step throws; otherwise later falls would be ignored.
                isResolvingStep = false;
            }

            CheckOutcome();
        }

        // Everything that happens in one turn, in this order. It runs as one step, so a fall in the
        // middle does not end the battle before the rest has acted.
        private void RunTurnActions()
        {
            nextTriggerOrder = 0;
            isAimReported = false;

            ApplyPendingCommands();
            RunFunctionalCards();
            AttackCardProgress.BeginAttacks(Slots);

            // Trial rule: attack cards act in every turn, also in a turn in which an enemy acts.
            // This call is the only place that decides it, so it can change after playtests.
            RunAttackCards();
            RunEnemies();
        }

        private void RunFunctionalCards()
        {
            // SlotArea keeps the slots of one type next to each other, from left to right.
            foreach (CardSlot slot in Slots.Slots)
            {
                if (slot.Occupant is FunctionalCard card && card.IsActive)
                {
                    RunFunctionalCard(card);
                }
            }
        }

        private void RunFunctionalCard(FunctionalCard card)
        {
            // The target stays empty here; EffectResolver picks it when each effect runs.
            var context = new EffectContext(this, card, card.Owner, null, null, card.ActivationId);
            bool hasRun = false;
            bool hasChanged = false;

            foreach (IEffectDefinition effect in card.Definition.Effects)
            {
                if (RunsEachTurn(effect))
                {
                    hasRun = true;
                    hasChanged |= effectResolver.Resolve(effect, context);
                }
            }

            ReportTrigger(card, hasRun, hasChanged);
        }

        // Passive effects are skipped here: they have no handler and do nothing on their own.
        private static bool RunsEachTurn(IEffectDefinition effect)
        {
            return effect.Trigger == EffectTrigger.EachTurn && !EffectResolver.IsPassive(effect.Kind);
        }

        private void RunAttackCards()
        {
            foreach (CardSlot slot in Slots.Slots)
            {
                // Defense cards are a BaseCard too, so the slot type decides who attacks.
                if (slot.Type == SlotType.Attack && slot.Occupant is BaseCard card)
                {
                    RunAttackCard(card);
                }
            }
        }

        private void RunAttackCard(BaseCard card)
        {
            // Only functional cards have activations, so the activation id is 0.
            var context = new EffectContext(this, card, card.Owner, null, null, 0)
            {
                NazarBonus = new NazarDamageBonus(
                    (modifier, changed) => ReportTrigger(modifier, true, changed))
            };

            int attackCount = attackCalculator.GetAttackCount(card, Slots);

            if (attackCount > 0)
            {
                ReportAim(card);
                ReportModifiers(card);
            }

            for (int i = 0; i < attackCount; i++)
            {
                bool hasRun = false;
                bool hasChanged = false;

                foreach (IEffectDefinition effect in card.Definition.Effects)
                {
                    if (RunsEachTurn(effect) && effect.Kind != EffectKind.AddNazar)
                    {
                        hasRun = true;
                        hasChanged |= effectResolver.Resolve(GetAttackEffect(effect, card), context);
                    }
                }

                // Inside the loop: a card that attacks twice is shown twice.
                ReportTrigger(card, hasRun, hasChanged);
            }
        }

        // Once in a turn, before the first attack whose type the Aim card changes.
        private void ReportAim(BaseCard attack)
        {
            FunctionalCard aim = AimRule.FindAimCardThatChanges(attack, Slots);
            if (aim == null || isAimReported)
            {
                return;
            }

            isAimReported = true;
            Events.RaiseCardTriggered(aim, TakeTriggerOrder());
        }

        // Before the first attack, so the player sees what makes this attack card stronger.
        private void ReportModifiers(BaseCard attack)
        {
            foreach (FunctionalCard modifier in attackCalculator.GetModifiers(attack, Slots))
            {
                Events.RaiseCardTriggered(modifier, TakeTriggerOrder());
            }
        }

        // Tells the views what the card did. A card without an effect to run is not shown.
        private void ReportTrigger(CardInstance card, bool hasRun, bool hasChanged)
        {
            if (!hasRun)
            {
                return;
            }

            if (hasChanged)
            {
                Events.RaiseCardTriggered(card, TakeTriggerOrder());
            }
            else
            {
                Events.RaiseCardTriggerFailed(card, TakeTriggerOrder());
            }
        }

        // Every number is given only once in a turn.
        private int TakeTriggerOrder()
        {
            int order = nextTriggerOrder;
            nextTriggerOrder++;
            return order;
        }

        // Functional cards add only to damage; every other effect of an attack card runs unchanged.
        private IEffectDefinition GetAttackEffect(IEffectDefinition effect, BaseCard card)
        {
            return effect.Kind == EffectKind.Damage
                ? attackCalculator.GetDamageEffect(effect, card, Slots)
                : effect;
        }

        private void RunEnemies()
        {
            foreach (Enemy enemy in Enemies)
            {
                // The cards acted first: an enemy that fell to them neither counts down nor acts.
                if (enemy.IsAlive && enemy.AdvanceCountdown())
                {
                    RunEnemyAction(enemy);
                }
            }
        }

        private void RunEnemyAction(Enemy enemy)
        {
            // An enemy effect has no source card and no owner.
            var context = new EffectContext(this, null, null, enemy, null, 0);

            // The countdown decides when an enemy acts, so the trigger of its effects is not read.
            foreach (IEffectDefinition effect in enemy.NextAction.Effects)
            {
                RunEnemyEffect(effect, enemy, context);
            }

            // Only after all effects: the target selector reads the target from NextAction.
            enemy.ChooseNextAction(this, Random);
        }

        // Only enemy damage is changed by guard cards and reduced by defense cards.
        private void RunEnemyEffect(IEffectDefinition effect, Enemy enemy, EffectContext context)
        {
            if (effect.Kind != EffectKind.Damage)
            {
                effectResolver.Resolve(effect, context);
                return;
            }

            GuardedHit hit = MindGuardRule.GetHit(effect, enemy.NextAction.TargetCharacter, Slots);
            Character target = GetCharacter(hit.Target);
            IEffectDefinition reduced = defenseCalculator.GetDamageEffect(hit.Damage, target, Slots, Enemies);

            // A character that already fell in this turn has nothing left to protect.
            if (target.Health.IsAlive)
            {
                ReportGuards(hit);
                ReportDefense(hit.Damage, reduced, target);
            }

            // The target is given here, because a guard card can change it.
            effectResolver.Resolve(reduced, new EffectContext(this, null, null, enemy, target.Health, 0));
        }

        private void ReportGuards(GuardedHit hit)
        {
            foreach (CardInstance card in hit.ChangedBy)
            {
                Events.RaiseCardTriggered(card, TakeTriggerOrder());
            }
        }

        // Small armor can be lost in rounding; then the cards tried but changed nothing.
        private void ReportDefense(IEffectDefinition hit, IEffectDefinition reduced, Character target)
        {
            bool hasReduced = reduced.Amount < hit.Amount;
            foreach (BaseCard card in defenseCalculator.GetProtectingCards(hit, target, Slots))
            {
                ReportTrigger(card, true, hasReduced);
            }
        }

        private Character GetCharacter(CharacterType type)
        {
            foreach (Character character in Characters)
            {
                if (character.Type == type)
                {
                    return character;
                }
            }

            throw new InvalidOperationException($"The battle has no character of type {type}.");
        }

        // Runs after the cards and enemies of the turn, so a card still works in its last turn.
        private void AdvanceFunctionalCards()
        {
            foreach (CardSlot slot in Slots.Slots)
            {
                if (slot.Occupant is FunctionalCard card && card.IsActive)
                {
                    card.AdvanceDuration();
                    if (card.IsExpired)
                    {
                        // An expired card leaves in the same way as a card removed by hand.
                        new RemoveCardCommand(slot).Apply(this);
                    }
                }
            }
        }

        // A fall outside a step ends the battle at once.
        private void HandleDied(Health health)
        {
            if (!isResolvingStep)
            {
                CheckOutcome();
            }
        }

        // Defeat is checked first: if both sides fall in the same step, the result is defeat.
        private void CheckOutcome()
        {
            if (Status != BattleStatus.Active)
            {
                return;
            }

            if (HasFallenCharacter())
            {
                End(BattleResult.Defeat);
            }
            else if (AllEnemiesHaveFallen())
            {
                End(BattleResult.Victory);
            }
        }

        // The only place that ends the battle. The state is complete before BattleEnded is raised.
        private void End(BattleResult result)
        {
            Result = result;
            Status = BattleStatus.Ended;

            // The characters live longer than the battle, so they must not keep it in memory.
            foreach (Character character in Characters)
            {
                character.Health.Died -= HandleDied;
            }

            ChangeTurnState(Turns.Stop);
            Events.RaiseBattleEnded(result);
        }

        private bool HasFallenCharacter()
        {
            foreach (Character character in Characters)
            {
                if (!character.Health.IsAlive)
                {
                    return true;
                }
            }

            return false;
        }

        private bool AllEnemiesHaveFallen()
        {
            foreach (Enemy enemy in Enemies)
            {
                if (enemy.IsAlive)
                {
                    return false;
                }
            }

            return true;
        }

        // TurnSystem raises no events, so the state is compared before and after the change.
        private void ChangeTurnState(Action change)
        {
            TurnState before = Turns.State;
            change();

            if (Turns.State != before)
            {
                Events.RaiseTurnStateChanged(Turns.State);
            }
        }

        private void ApplyPendingCommands()
        {
            // Work on a copy: a command requested while this turn is resolved (for example from an
            // event handler) waits for the next turn.
            IBattleCommand[] commands = pendingCommands.ToArray();
            pendingCommands.Clear();

            foreach (IBattleCommand command in commands)
            {
                // The battle may have changed since the request, so the command is checked again.
                CommandResult result = command.Validate(this);
                if (result.Accepted)
                {
                    command.Apply(this);
                }
                else
                {
                    Events.RaiseCommandRejected(result);
                }
            }
        }

        private CommandResult ReportRejection(CommandResult result)
        {
            Events.RaiseCommandRejected(result);
            return result;
        }

        private static IReadOnlyList<Enemy> CreateEnemies(IEncounterDefinition encounter)
        {
            var enemies = new List<Enemy>();
            foreach (IEnemyDefinition definition in encounter.Enemies)
            {
                enemies.Add(new Enemy(definition));
            }

            return enemies.AsReadOnly();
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