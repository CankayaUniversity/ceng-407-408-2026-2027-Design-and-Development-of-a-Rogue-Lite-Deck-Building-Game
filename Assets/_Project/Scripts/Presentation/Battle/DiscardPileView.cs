using System;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Corpanimente.Presentation.Battle
{
    /// <summary>Shows the discard pile and asks the battle to discard a card dropped here.</summary>
    public sealed class DiscardPileView : MonoBehaviour, IDropHandler
    {
        // From front to back: Soul, Body, Mind. The backs do not tell which card is on top.
        [SerializeField] private GameObject[] cardBacks;
        [SerializeField] private TMP_Text countText;

        private BattleSystem battle;

        public void Bind(BattleSystem newBattle)
        {
            if (newBattle == null)
            {
                throw new ArgumentNullException(nameof(newBattle));
            }

            Unbind();

            battle = newBattle;
            battle.Events.CardDiscarded += HandleCardDiscarded;
            battle.Events.CardRemoved += HandleCardRemoved;
            battle.Events.DiscardRecycled += HandleDiscardRecycled;

            // Draw the current state once; later updates come from the events.
            Refresh();
        }

        public void OnDrop(PointerEventData eventData)
        {
            // A card that may not be dragged can still arrive here, so IsDragging is checked too.
            if (battle == null
                || eventData.pointerDrag == null
                || !eventData.pointerDrag.TryGetComponent(out CardView droppedView)
                || !droppedView.IsDragging)
            {
                return;
            }

            CardInstance card = droppedView.Card;
            CommandResult result = battle.Request(CreateCommand(card));

            // Rejected: the card returns home by itself when the drag ends.
            // Accepted between turns: the card already left the hand or its slot.
            if (result.Accepted && IsInHandOrSlot(card))
            {
                droppedView.WaitOn(transform);
            }
        }

        // RemoveCardCommand would send an attack or defense card back to the hand. Here such a card
        // must stay where it is, so it gets a DiscardCardCommand, which the battle rejects.
        private IBattleCommand CreateCommand(CardInstance card)
        {
            CardSlot slot = FindSlotOf(card);
            if (slot != null && card is FunctionalCard)
            {
                return new RemoveCardCommand(slot);
            }

            return new DiscardCardCommand(card);
        }

        private void HandleCardDiscarded(CardInstance card)
        {
            Refresh();
        }

        // Also raised without a player action, when a functional card expires.
        private void HandleCardRemoved(CardInstance card)
        {
            Refresh();
        }

        private void HandleDiscardRecycled()
        {
            Refresh();
        }

        // One card shows one back, two cards show two, three or more show all three.
        private void Refresh()
        {
            int count = battle.DiscardPile.Count;
            for (int i = 0; i < cardBacks.Length; i++)
            {
                cardBacks[i].SetActive(i < count);
            }

            countText.text = count.ToString();
        }

        private bool IsInHandOrSlot(CardInstance card)
        {
            return battle.Hand.Contains(card) || FindSlotOf(card) != null;
        }

        // The command needs the slot, but a card does not know its slot.
        private CardSlot FindSlotOf(CardInstance card)
        {
            foreach (CardSlot slot in battle.Slots.Slots)
            {
                if (slot.Occupant == card)
                {
                    return slot;
                }
            }

            return null;
        }

        private void Unbind()
        {
            if (battle == null)
            {
                return;
            }

            battle.Events.CardDiscarded -= HandleCardDiscarded;
            battle.Events.CardRemoved -= HandleCardRemoved;
            battle.Events.DiscardRecycled -= HandleDiscardRecycled;
            battle = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}