using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Corpanimente.Content;
using Corpanimente.Rules.Cards;
using NUnit.Framework;
using UnityEditor;

namespace Corpanimente.Tests.Data
{
    public class CardDataTests
    {
        private const string DataFolder = "Assets/_Project/Data";

        private static CardData[] LoadAllCards()
        {
            return AssetDatabase.FindAssets("t:CardData", new[] { DataFolder })
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .Select(path => AssetDatabase.LoadAssetAtPath<CardData>(path))
                .ToArray();
        }

        [Test]
        public void AllCards_InDataFolder_AtLeastOneFound()
        {
            Assert.IsNotEmpty(LoadAllCards(), $"No CardData asset found under {DataFolder}.");
        }

        [Test]
        public void AllCards_HaveUniqueIds()
        {
            var duplicates = LoadAllCards()
                .GroupBy(card => card.Id)
                .Where(group => group.Count() > 1)
                .Select(group => $"{group.Key}: {string.Join(", ", group.Select(card => card.name))}")
                .ToList();

            Assert.IsEmpty(duplicates, "Duplicate card ids:\n" + string.Join("\n", duplicates));
        }

        [Test]
        public void AllCards_HaveValidIds()
        {
            var invalid = LoadAllCards()
                .Where(card => string.IsNullOrEmpty(card.Id)
                            || !Regex.IsMatch(card.Id, CardData.IdPattern))
                .Select(card => card.name)
                .ToList();

            Assert.IsEmpty(invalid, "Cards with invalid ids:\n" + string.Join("\n", invalid));
        }

        [Test]
        public void AllCards_DamageAndArmorEffects_HaveDamageType()
        {
            var missing = LoadAllCards()
                .SelectMany(card => card.Effects.Select((effect, index) => (card, effect, index)))
                .Where(row => row.effect.Kind == EffectKind.Damage
                           || row.effect.Kind == EffectKind.Armor)
                .Where(row => row.effect.DamageType == null)
                .Select(row => $"{row.card.name}: effect {row.index} ({row.effect.Kind})")
                .ToList();

            Assert.IsEmpty(missing, "Damage or Armor effects without a damage type:\n" + string.Join("\n", missing));
        }

        [Test]
        public void AllCards_ModifierEffects_HavePositiveAmount()
        {
            var invalid = LoadAllCards()
                .SelectMany(card => card.Effects.Select((effect, index) => (card, effect, index)))
                .Where(row => row.effect.Kind == EffectKind.AddDamage || row.effect.Kind == EffectKind.AddAttacks)
                .Where(row => row.effect.Amount < 1)
                .Select(row => $"{row.card.name}: effect {row.index} ({row.effect.Kind} {row.effect.Amount})")
                .ToList();

            Assert.IsEmpty(invalid, "AddDamage or AddAttacks effects with an amount below 1:\n" + string.Join("\n", invalid));
        }

        [Test]
        public void AllCards_OnPlacedEffects_OnlyChangeAttackCards()
        {
            // The battle runs only EachTurn effects, so any other OnPlaced effect would silently do
            // nothing. The trigger of AddDamage and AddAttacks is not read.
            var invalid = LoadAllCards()
                .SelectMany(card => card.Effects.Select((effect, index) => (card, effect, index)))
                .Where(row => row.effect.Trigger == EffectTrigger.OnPlaced)
                .Where(row => row.effect.Kind != EffectKind.AddDamage && row.effect.Kind != EffectKind.AddAttacks)
                .Select(row => $"{row.card.name}: effect {row.index} ({row.effect.Kind})")
                .ToList();

            Assert.IsEmpty(invalid, "OnPlaced effects that never run:\n" + string.Join("\n", invalid));
        }

        [Test]
        public void AllCards_InitialProperties_HaveNoDuplicateKeys()
        {
            var invalid = new List<string>();

            foreach (CardData card in LoadAllCards())
            {
                try
                {
                    _ = card.InitialProperties;
                }
                catch (ArgumentException exception)
                {
                    invalid.Add($"{card.name}: {exception.Message}");
                }
            }

            Assert.IsEmpty(invalid, "Cards whose initial properties cannot be built:\n" + string.Join("\n", invalid));
        }

        [Test]
        public void AllAttackCards_HavePositiveAttacksPerTurn()
        {
            var invalid = new List<string>();

            foreach (CardData card in LoadAllCards()
                .Where(card => card.Category == CardCategory.Attack))
            {
                try
                {
                    int attacks = card.InitialProperties.Get(PropertyKey.AttacksPerTurn);

                    // The only exception: a card with AimCarrier may have 0 attacks.
                    bool isAimCarrier = card.Effects.Any(effect => effect.Kind == EffectKind.AimCarrier);
                    int minimum = isAimCarrier ? 0 : 1;

                    if (attacks < minimum)
                    {
                        invalid.Add($"{card.name}: AttacksPerTurn must be at least {minimum}, found {attacks}.");
                    }
                }
                catch (ArgumentException exception)
                {
                    invalid.Add($"{card.name}: {exception.Message}");
                }
            }

            Assert.IsEmpty(invalid, "Attack cards with invalid AttacksPerTurn:\n" + string.Join("\n", invalid));
        }

        [Test]
        public void AllFunctionalCards_HavePositiveDurationTurns()
        {
            var invalid = new List<string>();

            foreach (CardData card in LoadAllCards()
                .Where(card => card.Category == CardCategory.Functional))
            {
                try
                {
                    int duration = card.InitialProperties.Get(PropertyKey.DurationTurns);

                    if (duration < 1)
                    {
                        invalid.Add($"{card.name}: DurationTurns must be at least 1, found {duration}.");
                    }
                }
                catch (ArgumentException exception)
                {
                    invalid.Add($"{card.name}: {exception.Message}");
                }
            }

            Assert.IsEmpty(invalid, "Functional cards with invalid DurationTurns:\n" + string.Join("\n", invalid));
        }

        [Test]
        public void AllCards_OnlyFunctionalCardsHaveModifierEffects()
        {
            var invalid = LoadAllCards()
                .Where(card => card.Category != CardCategory.Functional)
                .SelectMany(card => card.Effects.Select((effect, index) => (card, effect, index)))
                .Where(row => row.effect.Kind == EffectKind.AddDamage
                           || row.effect.Kind == EffectKind.AddAttacks)
                .Select(row => $"{row.card.name}: effect {row.index} ({row.effect.Kind}) is only allowed on functional cards, found {row.card.Category}.")
                .ToList();

            Assert.IsEmpty(invalid, "Modifier effects on non-functional cards:\n" + string.Join("\n", invalid));
        }
    }
}