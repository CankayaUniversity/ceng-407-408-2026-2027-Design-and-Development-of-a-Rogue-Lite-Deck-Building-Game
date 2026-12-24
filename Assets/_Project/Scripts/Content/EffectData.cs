using System;
using Corpanimente.Rules.Cards;
using UnityEngine;

namespace Corpanimente.Content
{
    [Serializable]
    public sealed class EffectData : IEffectDefinition
    {
        [SerializeField] private EffectKind kind;
        [SerializeField] private EffectTrigger trigger;
        [SerializeField] private int amount;
        [SerializeField] private DamageTypeData damageType;
        [SerializeField] private bool actsInEnemyTurn;
        [SerializeField] private ModifierScope scope;

        public EffectKind Kind => kind;
        public EffectTrigger Trigger => trigger;
        public int Amount => amount;

        // A reference to a deleted asset is not null in C#, only in Unity's == check.
        // Returning a real null keeps "DamageType == null" correct in the rules layer.
        public IDamageType DamageType => damageType != null ? damageType : null;

        public bool ActsInEnemyTurn => actsInEnemyTurn;
        public ModifierScope Scope => scope;
    }
}