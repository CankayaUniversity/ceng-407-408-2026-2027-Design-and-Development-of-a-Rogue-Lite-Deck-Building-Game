namespace Corpanimente.Rules.Battle
{
    /// <summary>One player request. BattleSystem checks it with Validate and changes the battle with Apply.</summary>
    public interface IBattleCommand
    {
        // Answers whether the command can be applied now. Must not change the battle.
        CommandResult Validate(BattleSystem battle);

        // Changes the battle. BattleSystem calls it only after Validate accepted the command.
        void Apply(BattleSystem battle);
    }
}