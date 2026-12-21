using System.Collections.Generic;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Map;

namespace Corpanimente.Tests.Fakes
{
    /// <summary>An encounter definition built in code.</summary>
    public sealed class FakeEncounterDefinition : IEncounterDefinition
    {
        public string Id { get; }
        public IReadOnlyList<IEnemyDefinition> Enemies { get; }
        public bool IsFinalBoss => false;

        public FakeEncounterDefinition(string id, params IEnemyDefinition[] enemies)
        {
            Id = id;
            Enemies = enemies;
        }
    }
}