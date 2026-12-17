using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using UnityEngine;

namespace Corpanimente.Content
{
    [Serializable]
    public sealed class EnemyActionData
    {
        [SerializeField] private List<EffectData> effects = new List<EffectData>();
        [SerializeField] private int countdownTurns = 1;

        public IReadOnlyList<IEffectDefinition> Effects => effects;
        public int CountdownTurns => countdownTurns;

        internal EnemyAction ToEnemyAction()
        {
            return new EnemyAction(Effects, CountdownTurns);
        }
    }
}