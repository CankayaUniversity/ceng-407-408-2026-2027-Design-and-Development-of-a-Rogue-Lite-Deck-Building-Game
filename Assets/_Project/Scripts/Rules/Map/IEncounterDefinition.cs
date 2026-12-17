using System.Collections.Generic;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Map
{
    /// <summary>The enemy types that take part in an encounter.</summary>
    public interface IEncounterDefinition
    {
        string Id { get; }
        IReadOnlyList<IEnemyDefinition> Enemies { get; }
        bool IsFinalBoss { get; }
    }
}