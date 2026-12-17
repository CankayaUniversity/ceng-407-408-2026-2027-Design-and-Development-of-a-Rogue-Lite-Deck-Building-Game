using System.Collections.Generic;
using System.Text.RegularExpressions;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Map;
using UnityEngine;

namespace Corpanimente.Content
{
    [CreateAssetMenu(fileName = "NewEncounter", menuName = "Corpanimente/Encounter Data")]
    public sealed class EncounterData : ScriptableObject, IEncounterDefinition
    {
        public const string IdPattern = "^encounter_[a-z0-9]+(_[a-z0-9]+)*$";

        [SerializeField] private string id;
        [SerializeField] private List<EnemyData> enemies = new List<EnemyData>();
        [SerializeField] private bool isFinalBoss;

        public string Id => id;
        public IReadOnlyList<IEnemyDefinition> Enemies => enemies;
        public bool IsFinalBoss => isFinalBoss;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogWarning($"{name}: encounter id is empty.", this);
            }
            else if (!Regex.IsMatch(id, IdPattern))
            {
                Debug.LogWarning($"{name}: encounter id '{id}' does not match {IdPattern}.", this);
            }
        }
    }
}