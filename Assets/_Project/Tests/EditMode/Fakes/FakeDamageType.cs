using Corpanimente.Rules.Cards;

namespace Corpanimente.Tests.Fakes
{
    /// <summary>A damage type built in code for rule tests.</summary>
    public sealed class FakeDamageType : IDamageType
    {
        public string Id { get; }

        public FakeDamageType(string id)
        {
            Id = id;
        }
    }
}
