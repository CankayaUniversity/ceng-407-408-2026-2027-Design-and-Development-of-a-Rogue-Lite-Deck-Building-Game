using System.Linq;
using System.Text.RegularExpressions;
using Corpanimente.Content;
using NUnit.Framework;
using UnityEditor;

namespace Corpanimente.Tests.Data
{
    public class EncounterDataTests
    {
        private const string DataFolder = "Assets/_Project/Data";

        private static EncounterData[] LoadAllEncounters()
        {
            return AssetDatabase.FindAssets("t:EncounterData", new[] { DataFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<EncounterData>)
                .ToArray();
        }

        [Test]
        public void EncounterIds_InDataFolder_AreUnique()
        {
            var duplicateIds = LoadAllEncounters()
                .GroupBy(encounter => encounter.Id)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToArray();

            Assert.IsEmpty(duplicateIds, "Duplicate encounter ids: " + string.Join(", ", duplicateIds));
        }

        [Test]
        public void EncounterIds_InDataFolder_MatchPattern()
        {
            var invalidAssets = LoadAllEncounters()
                .Where(encounter => string.IsNullOrEmpty(encounter.Id)
                    || !Regex.IsMatch(encounter.Id, EncounterData.IdPattern))
                .Select(encounter => encounter.name)
                .ToArray();

            Assert.IsEmpty(invalidAssets, "Encounters with invalid ids: " + string.Join(", ", invalidAssets));
        }
    }
}