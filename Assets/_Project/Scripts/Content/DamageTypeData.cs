using System.Text.RegularExpressions;
using Corpanimente.Rules.Cards;
using UnityEngine;

namespace Corpanimente.Content
{
    [CreateAssetMenu(fileName = "NewDamageType", menuName = "Corpanimente/Damage Type")]
    public class DamageTypeData : ScriptableObject, IDamageType
    {
        public const string IdPattern = "^damage_[a-z0-9]+(_[a-z0-9]+)*$";

        [SerializeField] private string id;
        [SerializeField] private string displayName;

        public string Id => id;
        public string DisplayName => displayName;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogWarning($"{name}: damage type id is empty.", this);
            }
            else if (!Regex.IsMatch(id, IdPattern))
            {
                Debug.LogWarning($"{name}: damage type id '{id}' does not match {IdPattern}.", this);
            }
        }
    }
}