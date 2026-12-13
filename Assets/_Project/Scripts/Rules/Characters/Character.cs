using System;

namespace Corpanimente.Rules.Characters
{
    /// <summary>One of the three parts of the player: Soul, Body or Mind.</summary>
    public sealed class Character
    {
        public CharacterType Type { get; }
        public Health Health { get; }

        public Character(CharacterType type, int maximumHealth)
        {
            if (!Enum.IsDefined(typeof(CharacterType), type))
            {
                throw new ArgumentOutOfRangeException(nameof(type), "Unknown character type.");
            }

            Type = type;
            Health = new Health(maximumHealth);
        }
    }
}