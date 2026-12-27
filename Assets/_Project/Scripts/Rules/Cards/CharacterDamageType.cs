using System;
using Corpanimente.Rules.Characters;

namespace Corpanimente.Rules.Cards
{
    /// <summary>The damage type of one character, for rules that change the type of a hit.</summary>
    public sealed class CharacterDamageType : IDamageType
    {
        public string Id { get; }

        public CharacterDamageType(CharacterType type)
        {
            Id = GetId(type);
        }

        // Must match the ids of the damage type assets.
        private static string GetId(CharacterType type)
        {
            switch (type)
            {
                case CharacterType.Soul:
                    return "damage_soul";
                case CharacterType.Body:
                    return "damage_body";
                case CharacterType.Mind:
                    return "damage_mind";
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown character type.");
            }
        }
    }
}