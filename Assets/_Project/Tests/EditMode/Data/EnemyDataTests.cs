using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Corpanimente.Content;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using NUnit.Framework;
using UnityEditor;

namespace Corpanimente.Tests.Data
{
    public class EnemyDataTests
    {
        private const string DataFolder = "Assets/_Project/Data";

        private static EnemyData[] LoadAllEnemies()
        {
            return AssetDatabase.FindAssets("t:EnemyData", new[] { DataFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<EnemyData>)
                .ToArray();
        }

        [Test]
        public void EnemyIds_InDataFolder_AreUnique()
        {
            var duplicateIds = LoadAllEnemies()
                .GroupBy(enemy => enemy.Id)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToArray();

            Assert.IsEmpty(duplicateIds, "Duplicate enemy ids: " + string.Join(", ", duplicateIds));
        }

        [Test]
        public void EnemyIds_InDataFolder_MatchPattern()
        {
            var invalidAssets = LoadAllEnemies()
                .Where(enemy => string.IsNullOrEmpty(enemy.Id)
                    || !Regex.IsMatch(enemy.Id, EnemyData.IdPattern))
                .Select(enemy => enemy.name)
                .ToArray();

            Assert.IsEmpty(invalidAssets, "Enemies with invalid ids: " + string.Join(", ", invalidAssets));
        }

        [TestCase(CharacterType.Soul)]
        [TestCase(CharacterType.Body)]
        [TestCase(CharacterType.Mind)]
        public void EnemyMaxHealth_InDataFolder_IsAtLeastOne(CharacterType type)
        {
            var invalidAssets = LoadAllEnemies()
                .Where(enemy => enemy.GetMaxHealth(type) < 1)
                .Select(enemy => enemy.name)
                .ToArray();

            Assert.IsEmpty(invalidAssets,
                $"Enemies with {type} max health below one: "
                + string.Join(", ", invalidAssets));
        }

        [Test]
        public void EnemyActionCountdowns_InDataFolder_AreAtLeastOne()
        {
            var invalidActions = LoadAllEnemies()
                .SelectMany(enemy => ReadActions(enemy)
                    .Where(action => action.FindPropertyRelative("countdownTurns").intValue < 1)
                    .Select(action => $"{enemy.name}: {action.propertyPath}"))
                .ToArray();

            Assert.IsEmpty(invalidActions, "Enemy actions with countdowns below one: " + string.Join(", ", invalidActions));
        }

        [Test]
        public void EnemyDamageEffects_InDataFolder_HaveDamageType()
        {
            var invalidEffects = LoadAllEnemies()
                .SelectMany(enemy => ReadActions(enemy)
                    .SelectMany(action => ReadArray(action.FindPropertyRelative("effects")))
                    .Where(effect => effect.FindPropertyRelative("kind").intValue == (int)EffectKind.Damage
                        && effect.FindPropertyRelative("damageType").objectReferenceValue == null)
                    .Select(effect => $"{enemy.name}: {effect.propertyPath}"))
                .ToArray();

            Assert.IsEmpty(invalidEffects, "Enemy damage effects without a damage type: " + string.Join(", ", invalidEffects));
        }

        [Test]
        public void EnemyEffects_InDataFolder_DoNotChangeAttackCards()
        {
            // These kinds have no handler, so an enemy that uses them would stop the battle with an error.
            var invalidEffects = LoadAllEnemies()
                .SelectMany(enemy => ReadActions(enemy)
                    .SelectMany(action => ReadArray(action.FindPropertyRelative("effects")))
                    .Where(effect => ChangesAttackCards(effect.FindPropertyRelative("kind").intValue))
                    .Select(effect => $"{enemy.name}: {effect.propertyPath}"))
                .ToArray();

            Assert.IsEmpty(invalidEffects, "Enemy effects with AddDamage or AddAttacks: " + string.Join(", ", invalidEffects));
        }

        [Test]
        public void EnemyEffects_InDataFolder_DoNotHeal()
        {
            // Remove or update this test when enemy healing is supported.
            var invalidEffects = LoadAllEnemies()
                .SelectMany(enemy => ReadActions(enemy)
                    .SelectMany(action => ReadArray(action.FindPropertyRelative("effects")))
                    .Where(effect => effect.FindPropertyRelative("kind").intValue == (int)EffectKind.Heal)
                    .Select(effect => $"{enemy.name}: {effect.propertyPath} uses Heal, which is not supported for enemies."))
                .ToArray();

            Assert.IsEmpty(invalidEffects, "Enemy actions with unsupported Heal effects: " + string.Join(", ", invalidEffects));
        }

        private static bool ChangesAttackCards(int kind)
        {
            return kind == (int)EffectKind.AddDamage || kind == (int)EffectKind.AddAttacks;
        }

        private static IEnumerable<SerializedProperty> ReadActions(EnemyData enemy)
        {
            // Read the raw rows before the constructor can reject an invalid countdown.
            using var serialized = new SerializedObject(enemy);
            foreach (var action in ReadArray(serialized.FindProperty("actions")))
            {
                yield return action;
            }
        }

        private static IEnumerable<SerializedProperty> ReadArray(SerializedProperty array)
        {
            for (int index = 0; index < array.arraySize; index++)
            {
                yield return array.GetArrayElementAtIndex(index);
            }
        }
    }
}