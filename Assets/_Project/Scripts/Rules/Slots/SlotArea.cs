using System;
using System.Collections.Generic;
using Corpanimente.Rules.Cards;

namespace Corpanimente.Rules.Slots
{
    /// <summary>The combat slots shared by the three characters.</summary>
    public sealed class SlotArea
    {
        private readonly List<CardSlot> slots = new List<CardSlot>();

        // Grouped by type: attack, defense, functional.
        public IReadOnlyList<CardSlot> Slots { get; }

        public SlotArea(int attackCapacity, int defenseCapacity, int functionalCapacity)
        {
            RequireNotNegative(attackCapacity, nameof(attackCapacity));
            RequireNotNegative(defenseCapacity, nameof(defenseCapacity));
            RequireNotNegative(functionalCapacity, nameof(functionalCapacity));

            AddSlots(SlotType.Attack, attackCapacity);
            AddSlots(SlotType.Defense, defenseCapacity);
            AddSlots(SlotType.Functional, functionalCapacity);

            Slots = slots.AsReadOnly();
        }

        public int GetCapacity(SlotType type)
        {
            int count = 0;
            foreach (CardSlot slot in slots)
            {
                if (slot.Type == type)
                {
                    count++;
                }
            }

            return count;
        }

        public int CountEmpty(SlotType type)
        {
            int count = 0;
            foreach (CardSlot slot in slots)
            {
                if (slot.Type == type && slot.IsEmpty)
                {
                    count++;
                }
            }

            return count;
        }

        // Bugs in the calling code throw; moves that the rules reject return false.
        internal bool TryPlace(CardInstance card, CardSlot slot)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            RequireOwnSlot(slot);

            if (IsPlaced(card))
            {
                throw new InvalidOperationException("The card is already in a slot.");
            }

            if (!Accepts(slot.Type, card.Category) || !slot.IsEmpty)
            {
                return false;
            }

            slot.Assign(card);
            return true;
        }

        // Returns null if the slot was already empty.
        internal CardInstance TryRemove(CardSlot slot)
        {
            RequireOwnSlot(slot);

            if (slot.IsEmpty)
            {
                return null;
            }

            CardInstance card = slot.Occupant;
            slot.Clear();
            return card;
        }

        // Occupied slots are never removed. Returns false if too few slots are empty.
        internal bool TryChangeCapacity(SlotType type, int delta)
        {
            if (!Enum.IsDefined(typeof(SlotType), type))
            {
                throw new ArgumentOutOfRangeException(nameof(type), "Unknown slot type.");
            }

            if (delta < 0 && CountEmpty(type) + delta < 0)
            {
                return false;
            }

            for (int i = 0; i < delta; i++)
            {
                InsertSlot(type);
            }

            for (int i = 0; i > delta; i--)
            {
                RemoveLastEmptySlot(type);
            }

            return true;
        }

        // Keeps the list grouped by type, even if the type has no slots yet.
        private void InsertSlot(SlotType type)
        {
            int lastIndex = slots.FindLastIndex(slot => slot.Type <= type);
            slots.Insert(lastIndex + 1, new CardSlot(type));
        }

        private void RemoveLastEmptySlot(SlotType type)
        {
            int index = slots.FindLastIndex(slot => slot.Type == type && slot.IsEmpty);
            slots.RemoveAt(index);
        }

        private void AddSlots(SlotType type, int count)
        {
            for (int i = 0; i < count; i++)
            {
                slots.Add(new CardSlot(type));
            }
        }

        private bool IsPlaced(CardInstance card)
        {
            foreach (CardSlot slot in slots)
            {
                if (slot.Occupant == card)
                {
                    return true;
                }
            }

            return false;
        }

        private void RequireOwnSlot(CardSlot slot)
        {
            if (slot == null)
            {
                throw new ArgumentNullException(nameof(slot));
            }

            if (!slots.Contains(slot))
            {
                throw new ArgumentException("The slot belongs to another slot area.", nameof(slot));
            }
        }

        private static void RequireNotNegative(int capacity, string parameterName)
        {
            if (capacity < 0)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Capacity cannot be negative.");
            }
        }

        // The enums are matched by name, not by number, so each can grow on its own.
        private static bool Accepts(SlotType type, CardCategory category)
        {
            switch (type)
            {
                case SlotType.Attack:
                    return category == CardCategory.Attack;
                case SlotType.Defense:
                    return category == CardCategory.Defense;
                case SlotType.Functional:
                    return category == CardCategory.Functional;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), "Unknown slot type.");
            }
        }
    }
}