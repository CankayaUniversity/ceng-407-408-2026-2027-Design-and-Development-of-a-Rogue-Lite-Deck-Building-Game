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

        private BattleSystem battle;

        public void Bind(BattleSystem newBattle)
        {
            if (newBattle == null)
            {
                throw new ArgumentNullException(nameof(newBattle));
            }

            Unbind();

            battle = newBattle;
            battle.Events.CardDrawn += HandleCardDrawn;
            battle.Events.DiscardRecycled += HandleDiscardRecycled;

            // Draw the current state once; later updates come from the events.
            Refresh();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (battle == null || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            // The battle decides if the request is allowed; the events update the screen.
            if (battle.DrawPile.Count > 0)
            {
                battle.Request(new DrawCardCommand());
            }
            else
            {
                battle.Request(new RecycleDiscardCommand());
            }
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
            battle = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}