using System;
using Corpanimente.Rules.Cards;
using UnityEngine;

namespace Corpanimente.Content
{
    [Serializable]
    public sealed class PropertyEntry
    {
        [SerializeField] private PropertyKey key;
        [SerializeField] private int value;

        public PropertyKey Key => key;
        public int Value => value;
    }
}