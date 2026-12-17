using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Corpanimente.Rules.Characters;
using UnityEngine;

namespace Corpanimente.Content
{
    [CreateAssetMenu(fileName = "NewEnemy", menuName = "Corpanimente/Enemy Data")]
    public sealed class EnemyData : ScriptableObject, IEnemyDefinition
    {
        public const string IdPattern = "^enemy_[a-z0-9]+(_[a-z0-9]+)*$";

        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private int maxHealth = 1;
        [SerializeField] private Sprite sprite;
        [SerializeField] private List<EnemyActionData> actions = new List<EnemyActionData>();

        public string Id => id;
        public string DisplayName => displayName;
        public int MaxHealth => maxHealth;
        public Sprite Sprite => sprite;

        public IReadOnlyList<EnemyAction> Actions =>
            actions.Select(action => action.ToEnemyAction()).ToArray();

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogWarning($"{name}: enemy id is empty.", this);
            }
            else if (!Regex.IsMatch(id, IdPattern))
            {
                Debug.LogWarning($"{name}: enemy id '{id}' does not match {IdPattern}.", this);
            }
        }
    }
}