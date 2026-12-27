using System;
using Corpanimente.Content;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Corpanimente.Presentation.Battle
{
    /// <summary>One slot on the screen. Shows its card and asks the battle to place a dropped card.</summary>
    public sealed class SlotView : MonoBehaviour, IDropHandler
    {
        [SerializeField] private CardView cardPrefab;
        [SerializeField] private RectTransform dragLayer;

        private BattleSystem battle;
        private CardSlot slot;

        // The view of the card in the slot; null while the slot is empty.
        private CardView cardView;

        public void Bind(BattleSystem newBattle, CardSlot newSlot)
        {
            if (newBattle == null)
            {
                throw new ArgumentNullException(nameof(newBattle));
            }

            if (newSlot == null)
            {
                throw new ArgumentNullException(nameof(newSlot));
            }

            Unbind();
            RemoveCardView();

            battle = newBattle;
            slot = newSlot;
            battle.Events.CardPlaced += HandleCardPlaced;
            battle.Events.CardRemoved += HandleCardRemoved;
            battle.Events.CardTriggered += HandleCardTriggered;
            battle.Events.CardTriggerFailed += HandleCardTriggerFailed;
            battle.Events.TurnResolved += HandleTurnResolved;
            battle.Events.BattleEnded += HandleBattleEnded;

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
            CommandResult result = battle.Request(new PlaceCardCommand(card, card.Owner, slot));

            // Rejected: the card returns home by itself when the drag ends.
            // Accepted between turns: CardPlaced was already raised and the slot is drawn.
            if (result.Accepted && slot.Occupant != card)
            {
                droppedView.WaitOn(transform);
            }
        }

        private void HandleCardPlaced(CardInstance card, CardSlot changedSlot)
        {
            if (changedSlot == slot)
            {
                Refresh();
            }
        }

        // Also raised without a player action, when a functional card expires.
        private void HandleCardRemoved(CardInstance card)
        {
            if (IsShowing(card))
            {
                Refresh();
            }
        }

        // All triggers of a turn arrive at once; the card view uses the order to start later.
        private void HandleCardTriggered(CardInstance card, int order)
        {
            if (IsShowing(card))
            {
                cardView.PlayTriggered(order);
            }
        }

        private void HandleCardTriggerFailed(CardInstance card, int order)
        {
            if (IsShowing(card))
            {
                cardView.PlayTriggerFailed(order);
            }
        }

        // CommandRejected does not name the card, so a waiting card is put back here.
        private void HandleTurnResolved(int turnIndex)
        {
            Refresh();
        }

        // TurnResolved is not raised in the turn that ends the battle.
        private void HandleBattleEnded(BattleResult result)
        {
            Refresh();
        }

        private bool IsShowing(CardInstance card)
        {
            return cardView != null && cardView.Card == card;
        }

        // Makes the screen match the slot. A card that the player is dragging is left alone.
        private void Refresh()
        {
            if (cardView != null && cardView.Card != slot.Occupant)
            {
                RemoveCardView();
            }

            if (slot.IsEmpty)
            {
                return;
            }

            if (cardView == null)
            {
                cardView = Instantiate(cardPrefab, transform);
                cardView.Bind(slot.Occupant, slot.Occupant.Definition as CardData);
            }
            else if (!cardView.IsDragging)
            {
                cardView.ReturnHome();
            }

            cardView.RefreshValues();
            if (battle.Status == BattleStatus.Ended)
            {
                // This also cancels a drag that is going on.
                cardView.DisableDragging();
            }
            else
            {
                cardView.EnableDragging(dragLayer);
            }
        }

        private void RemoveCardView()
        {
            if (cardView != null)
            {
                Destroy(cardView.gameObject);
                cardView = null;
            }
        }

        private void Unbind()
        {
            if (battle == null)
            {
                return;
            }

            battle.Events.CardPlaced -= HandleCardPlaced;
            battle.Events.CardRemoved -= HandleCardRemoved;
            battle.Events.CardTriggered -= HandleCardTriggered;
            battle.Events.CardTriggerFailed -= HandleCardTriggerFailed;
            battle.Events.TurnResolved -= HandleTurnResolved;
            battle.Events.BattleEnded -= HandleBattleEnded;
            battle = null;
            slot = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
