using System;
using Corpanimente.Rules.Battle;

namespace Corpanimente.Tests.Fakes
{
    /// <summary>A command for rule tests: its answer can be set and it counts how often it was called.</summary>
    public sealed class FakeBattleCommand : IBattleCommand
    {
        // The answer of the next Validate call. A test can change it after the command was queued.
        public CommandResult NextResult { get; set; } = CommandResult.Accept();
        public int ValidateCount { get; private set; }
        public int ApplyCount { get; private set; }

        // Optional: runs inside Apply, so a test can see the battle at that moment or act on it.
        public Action<BattleSystem> OnApply { get; set; }

        public CommandResult Validate(BattleSystem battle)
        {
            ValidateCount++;
            return NextResult;
        }

        public void Apply(BattleSystem battle)
        {
            ApplyCount++;
            OnApply?.Invoke(battle);
        }
    }
}