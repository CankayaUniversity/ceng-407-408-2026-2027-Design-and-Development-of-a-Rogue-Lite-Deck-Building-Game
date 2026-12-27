using System.Collections.Generic;

namespace Corpanimente.Rules.Characters
{
    /// <summary>The shared data that describes an enemy type.</summary>
    public interface IEnemyDefinition
    {
        string Id { get; }
        int GetMaxHealth(CharacterType type);
        IReadOnlyList<EnemyAction> Actions { get; }
    }
}