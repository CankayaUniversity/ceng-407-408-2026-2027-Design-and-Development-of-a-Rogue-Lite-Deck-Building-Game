using System;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Corpanimente.Presentation.Battle
{
    /// <summary>Shows the draw pile. A click asks the battle to draw a card or to recycle the discard pile.</summary>
    public sealed class DrawPileView : MonoBehaviour, IPointerClickHandler
    {
        // From front to back: Soul, Body, Mind. The backs do not tell which card is on top.
        [SerializeField] private GameObject[] cardBacks;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private GameObject feedbackPanel;

        private BattleSystem battle;
        private int pendingDraws;
        private bool pendingReshuffle;

        private const float MessageDuration = 1f;
        private float messageUntil;
        private bool showingMessage;

        public void Bind(BattleSystem newBattle)
        {
            if (newBattle == null)
            {
                throw new ArgumentNullException(nameof(newBattle));
            }

            Unbind();

            battle = newBattle;
            ClearPending();
            battle.Events.CardDrawn += HandleCardDrawn;
            battle.Events.DiscardRecycled += HandleDiscardRecycled;
            battle.Events.TurnResolved += HandleTurnResolved;
            battle.Events.BattleEnded += HandleBattleEnded;

            // Draw the current state once; later updates come from the events.
            Refresh();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (battle == null || battle.Status != BattleStatus.Active ||
                eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (battle.DrawPile.Count == 0)
            {
                RequestReshuffle();
                return;
            }

            int free = battle.Hand.CountFree(CardCategory.Functional);

            if (pendingDraws >= free)
            {
                ShowMessage("Hand full");
                return;
            }

            if (pendingDraws >= battle.DrawPile.Count)
            {
                return;
            }

            bool immediate = battle.Turns.State == TurnState.WaitingBetweenTurns;
            var result = battle.Request(new DrawCardCommand());

            if (result.Accepted && immediate)
            {
                ClearPending();
            }

            if (result.Accepted && !immediate)
            {
                pendingDraws++;
                RefreshFeedback();
            }
        }

        private void RequestReshuffle()
        {
            if (pendingReshuffle)
            {
                return;
            }

            if (battle.DiscardPile.Count == 0)
            {
                ShowMessage("No cards");
                return;
            }

            bool immediate = battle.Turns.State == TurnState.WaitingBetweenTurns;
            var result = battle.Request(new RecycleDiscardCommand());

            if (result.Accepted && immediate)
            {
                ClearPending();
            }

            if (result.Accepted && !immediate)
            {
                pendingReshuffle = true;
                RefreshFeedback();
            }
        }

        private void SetFeedback(string message)
        {
            if (feedbackText == null)
            {
                return;
            }

            feedbackText.text = message;

            if (feedbackPanel != null)
            {
                feedbackPanel.SetActive(!string.IsNullOrEmpty(message));
            }
        }

        private void ShowMessage(string message)
        {
            SetFeedback(message);
            showingMessage = true;
            messageUntil = Time.unscaledTime + MessageDuration;
        }

        private void Update()
        {
            if (showingMessage && Time.unscaledTime >= messageUntil)
            {
                RefreshFeedback();
            }
        }

        private void RefreshFeedback()
        {
            showingMessage = false;

            if (pendingReshuffle)
            {
                SetFeedback("Reshuffle\nNext turn");
            }
            else if (NeedsReshuffle())
            {
                SetFeedback("Click to\nreshuffle");
            }
            else
            {
                SetFeedback(pendingDraws > 0
                    ? $"+{pendingDraws}\nNext turn"
                    : string.Empty);
            }
        }

        // The empty pile is not visible, so the player needs a hint to click it.
        private bool NeedsReshuffle()
        {
            return battle != null
                && battle.Status == BattleStatus.Active
                && battle.DrawPile.Count == 0
                && battle.DiscardPile.Count > 0;
        }

        private void ClearPending(bool keepMessage = false)
        {
            pendingDraws = 0;
            pendingReshuffle = false;

            if (!keepMessage || !showingMessage)
            {
                RefreshFeedback();
            }
        }

        private void HandleTurnResolved(int turnIndex)
        {
            ClearPending(keepMessage: true);
        }

        private void HandleBattleEnded(BattleResult result)
        {
            ClearPending();
        }

        private void HandleCardDrawn(CardInstance card)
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
            int count = battle.DrawPile.Count;
            for (int i = 0; i < cardBacks.Length; i++)
            {
                cardBacks[i].SetActive(i < count);
            }

            countText.text = count.ToString();
        }

        private void Unbind()
        {
            if (battle == null)
            {
                return;
            }

            battle.Events.CardDrawn -= HandleCardDrawn;
            battle.Events.DiscardRecycled -= HandleDiscardRecycled;
            battle.Events.TurnResolved -= HandleTurnResolved;
            battle.Events.BattleEnded -= HandleBattleEnded;
            ClearPending();
            battle = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}