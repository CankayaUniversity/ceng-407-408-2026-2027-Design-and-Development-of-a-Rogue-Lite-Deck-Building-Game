using System;
using System.Collections.Generic;
using Corpanimente.Content;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Slots;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Corpanimente.Presentation.Battle
{
    /// <summary>Shows the cards of the hand and asks the battle to remove a slot card dropped here.</summary>
    public sealed class HandView : MonoBehaviour, IDropHandler
    {
        [SerializeField] private CardView cardPrefab;
        [SerializeField] private RectTransform dragLayer;

        // One view for every card in the hand, also while that card is dragged or waits elsewhere.
        private readonly List<CardView> cardViews = new List<CardView>();

        private BattleSystem battle;

        public void Bind(BattleSystem newBattle)
        {
            if (newBattle == null)
            {
                throw new ArgumentNullException(nameof(newBattle));
            }

            Unbind();
            RemoveAllCardViews();

            battle = newBattle;
            battle.Events.CardPlaced += HandleCardPlaced;
            battle.Events.CardRemoved += HandleCardRemoved;
            battle.Events.CardDrawn += HandleCardDrawn;
            battle.Events.CardDiscarded += HandleCardDiscarded;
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
            CardSlot slot = FindSlotOf(card);
            if (slot == null)
            {
                // A hand card dropped on the hand: it returns home when the drag ends.
                return;
            }

            CommandResult result = battle.Request(new RemoveCardCommand(slot));

            // Rejected: the card returns to its slot by itself when the drag ends.
            // Accepted between turns: CardRemoved was already raised and the slot is empty.
            if (result.Accepted && slot.Occupant == card)
            {
                droppedView.WaitOn(transform);
            }
        }

        private void HandleCardPlaced(CardInstance card, CardSlot slot)
        {
            Refresh();
        }

        private void HandleCardRemoved(CardInstance card)
        {
            Refresh();
        }

        private void HandleCardDrawn(CardInstance card)
        {
            Refresh();
        }

        private void HandleCardDiscarded(CardInstance card)
        {
            Refresh();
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

        // Makes the screen match the hand. A card that the player is dragging is left alone.
        private void Refresh()
        {
            RemoveViewsOfMissingCards();

            foreach (CardInstance card in battle.Hand.Cards)
            {
                CardView cardView = FindView(card);
                if (cardView == null)
                {
                    cardView = CreateView(card);
                }

                if (!cardView.IsDragging)
                {
                    cardView.ReturnHome();

                    // Done for every card in turn, so the screen keeps the order of the hand.
                    cardView.transform.SetAsLastSibling();
                }

                cardView.RefreshValues();
                UpdateDragging(cardView);
            }
        }

        private void RemoveViewsOfMissingCards()
        {
            for (int i = cardViews.Count - 1; i >= 0; i--)
            {
                if (!battle.Hand.Contains(cardViews[i].Card))
                {
                    Destroy(cardViews[i].gameObject);
                    cardViews.RemoveAt(i);
                }
            }
        }

        private CardView CreateView(CardInstance card)
        {
            CardView cardView = Instantiate(cardPrefab, transform);
            cardView.Bind(card, card.Definition as CardData);
            cardViews.Add(cardView);
            return cardView;
        }

        private void UpdateDragging(CardView cardView)
        {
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

        private CardView FindView(CardInstance card)
        {
            foreach (CardView cardView in cardViews)
            {
                if (cardView.Card == card)
                {
                    return cardView;
                }
            }

            return null;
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

        private void RemoveAllCardViews()
        {
            foreach (CardView cardView in cardViews)
            {
                Destroy(cardView.gameObject);
            }

            cardViews.Clear();
        }

        private void Unbind()
        {
            if (battle == null)
            {
                return;
            }

            battle.Events.CardPlaced -= HandleCardPlaced;
            battle.Events.CardRemoved -= HandleCardRemoved;
            battle.Events.CardDrawn -= HandleCardDrawn;
            battle.Events.CardDiscarded -= HandleCardDiscarded;
            battle.Events.TurnResolved -= HandleTurnResolved;
            battle.Events.BattleEnded -= HandleBattleEnded;
            battle = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
