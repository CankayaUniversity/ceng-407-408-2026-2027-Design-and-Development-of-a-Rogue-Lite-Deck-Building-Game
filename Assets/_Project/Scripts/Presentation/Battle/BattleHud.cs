using System;
using Corpanimente.Rules.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Corpanimente.Presentation.Battle
{
    public sealed class BattleHud : MonoBehaviour
    {
        [SerializeField] private TurnClock turnClock;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button speedButton;
        [SerializeField] private Toggle stepModeToggle;
        [SerializeField] private TMP_Text turnStateText;

        private BattleSystem battle;
        private int displayedTurn;

        public void Bind(BattleSystem battle)
        {
            if (battle == null)
            {
                throw new ArgumentNullException(nameof(battle));
            }

            Unbind();
            this.battle = battle;

            pauseButton.onClick.AddListener(battle.RequestPause);
            resumeButton.onClick.AddListener(battle.Resume);
            speedButton.onClick.AddListener(ToggleSpeed);
            stepModeToggle.onValueChanged.AddListener(turnClock.SetStepMode);
            battle.Events.TurnStateChanged += HandleTurnStateChanged;

            stepModeToggle.SetIsOnWithoutNotify(turnClock.IsStepMode);
            HandleTurnStateChanged(battle.Turns.State);
        }

        private void LateUpdate()
        {
            // A normal turn can finish without leaving the Running state.
            if (battle != null && displayedTurn != battle.Turns.TurnIndex)
            {
                HandleTurnStateChanged(battle.Turns.State);
            }
        }

        private void ToggleSpeed()
        {
            turnClock.SetDoubleSpeed(!turnClock.IsDoubleSpeed);
            HandleTurnStateChanged(battle.Turns.State);
        }

        private void HandleTurnStateChanged(TurnState state)
        {
            displayedTurn = battle.Turns.TurnIndex;
            string stateText = state switch
            {
                TurnState.Running => "Running",
                TurnState.PauseRequested => "Pause requested",
                TurnState.WaitingBetweenTurns => "Waiting between turns",
                TurnState.Stopped => "Stopped",
                _ => state.ToString()
            };

            string speedText = turnClock.IsDoubleSpeed ? "2×" : "1×";
            turnStateText.text = $"Turns completed: {displayedTurn} | {stateText} | {speedText}";
            pauseButton.interactable = state == TurnState.Running;
            resumeButton.interactable = state == TurnState.WaitingBetweenTurns;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (battle == null)
            {
                return;
            }

            pauseButton.onClick.RemoveListener(battle.RequestPause);
            resumeButton.onClick.RemoveListener(battle.Resume);
            speedButton.onClick.RemoveListener(ToggleSpeed);
            stepModeToggle.onValueChanged.RemoveListener(turnClock.SetStepMode);
            battle.Events.TurnStateChanged -= HandleTurnStateChanged;
            battle = null;
        }
    }
}