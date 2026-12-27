using System;
using System.Collections.Generic;

namespace Corpanimente.Rules.Cards
{
    /// <summary>The numbers of one card; a value that never changes after it is created.</summary>
    public sealed class CardProperties
    {
        private readonly Dictionary<PropertyKey, int> values;

        public CardProperties(IEnumerable<(PropertyKey Key, int Value)> entries)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            values = new Dictionary<PropertyKey, int>();
            foreach ((PropertyKey key, int value) in entries)
            {
                if (values.ContainsKey(key))
                {
                    throw new ArgumentException($"Property {key} is given more than once.", nameof(entries));
                }

                values.Add(key, value);
            }
        }

        private CardProperties(Dictionary<PropertyKey, int> values)
        {
            this.values = values;
        }

        // For properties that only some cards have. Get throws when the key is missing.
        public bool Contains(PropertyKey key)
        {
            return values.ContainsKey(key);
        }

        public int Get(PropertyKey key)
        {
            if (!values.TryGetValue(key, out int value))
            {
                throw new ArgumentException($"This card has no {key} property.", nameof(key));
            }

            return value;
        }

        public CardProperties With(PropertyKey key, int value)
        {
            if (!values.ContainsKey(key))
            {
                throw new ArgumentException($"This card has no {key} property.", nameof(key));
            }

            var changed = new Dictionary<PropertyKey, int>(values);
            changed[key] = value;
            return new CardProperties(changed);
        }
    }
}