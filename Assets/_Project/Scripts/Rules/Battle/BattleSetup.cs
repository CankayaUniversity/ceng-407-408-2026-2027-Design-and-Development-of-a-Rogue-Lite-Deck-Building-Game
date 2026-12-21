using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Map;

namespace Corpanimente.Rules.Battle
{
    /// <summary>Everything a battle needs at the start. It never changes after it is created.</summary>
    public sealed class BattleSetup
    {
        // Soul, Body and Mind always enter a battle together.
        private const int CharacterCount = 3;

        public IReadOnlyList<Character> Characters { get; }
        public IEncounterDefinition Encounter { get; }
        public IRandom Random { get; }
        public int AttackSlots { get; }
        public int DefenseSlots { get; }
        public int FunctionalSlots { get; }
        public int AttackHandLimit { get; }
        public int DefenseHandLimit { get; }
        public int FunctionalHandLimit { get; }
        public IReadOnlyList<CardInstance> StartingHand { get; }
        public IReadOnlyList<FunctionalCard> StartingDrawPile { get; }

        public BattleSetup(
            IReadOnlyList<Character> characters,
            IEncounterDefinition encounter,
            IRandom random,
            int attackSlots,
            int defenseSlots,
            int functionalSlots,
            int attackHandLimit,
            int defenseHandLimit,
            int functionalHandLimit,
            IReadOnlyList<CardInstance> startingHand,
            IReadOnlyList<FunctionalCard> startingDrawPile)
        {
            if (encounter == null)
            {
                throw new ArgumentNullException(nameof(encounter));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            IReadOnlyList<Character> characterCopy = CopyWithoutNulls(characters, nameof(characters));
            IReadOnlyList<CardInstance> handCopy = CopyWithoutNulls(startingHand, nameof(startingHand));
            IReadOnlyList<FunctionalCard> drawPileCopy = CopyWithoutNulls(startingDrawPile, nameof(startingDrawPile));

            CheckOneOfEachType(characterCopy);
            CheckHasEnemies(encounter);
            CheckNoCardInBothLists(handCopy, drawPileCopy);

            Characters = characterCopy;
            Encounter = encounter;
            Random = random;
            AttackSlots = attackSlots;
            DefenseSlots = defenseSlots;
            FunctionalSlots = functionalSlots;
            AttackHandLimit = attackHandLimit;
            DefenseHandLimit = defenseHandLimit;
            FunctionalHandLimit = functionalHandLimit;
            StartingHand = handCopy;
            StartingDrawPile = drawPileCopy;
        }

        private static IReadOnlyList<T> CopyWithoutNulls<T>(IReadOnlyList<T> source, string parameterName)
            where T : class
        {
            if (source == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            var copy = new List<T>(source.Count);
            foreach (T item in source)
            {
                if (item == null)
                {
                    throw new ArgumentException("The list contains a null item.", parameterName);
                }

                copy.Add(item);
            }

            return copy.AsReadOnly();
        }

        private static void CheckOneOfEachType(IReadOnlyList<Character> characters)
        {
            var types = new HashSet<CharacterType>();
            foreach (Character character in characters)
            {
                types.Add(character.Type);
            }

            if (characters.Count != CharacterCount || types.Count != CharacterCount)
            {
                throw new ArgumentException(
                    "A battle needs exactly three characters, one of each type.", nameof(characters));
            }
        }

        private static void CheckHasEnemies(IEncounterDefinition encounter)
        {
            if (CopyWithoutNulls(encounter.Enemies, nameof(encounter)).Count == 0)
            {
                throw new ArgumentException("A battle needs at least one enemy.", nameof(encounter));
            }
        }

        private static void CheckNoCardInBothLists(
            IReadOnlyList<CardInstance> startingHand, IReadOnlyList<FunctionalCard> startingDrawPile)
        {
            var handCards = new HashSet<CardInstance>(startingHand);
            foreach (FunctionalCard card in startingDrawPile)
            {
                if (handCards.Contains(card))
                {
                    throw new ArgumentException(
                        "A card cannot start both in the hand and in the draw pile.", nameof(startingDrawPile));
                }
            }
        }
    }
}