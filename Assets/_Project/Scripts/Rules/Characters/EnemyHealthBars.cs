using System;

namespace Corpanimente.Rules.Characters
{
    /// <summary>The three independent health bars of one enemy.</summary>
    public sealed class EnemyHealthBars
    {
        private readonly Health soul;
        private readonly Health body;
        private readonly Health mind;

        public bool IsAlive => soul.IsAlive || body.IsAlive || mind.IsAlive;

        public EnemyHealthBars(int soulMaximum, int bodyMaximum, int mindMaximum)
        {
            soul = new Health(soulMaximum);
            body = new Health(bodyMaximum);
            mind = new Health(mindMaximum);
        }

        public Health GetHealth(CharacterType type)
        {
            switch (type)
            {
                case CharacterType.Soul:
                    return soul;

                case CharacterType.Body:
                    return body;

                case CharacterType.Mind:
                    return mind;

                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }
    }
}