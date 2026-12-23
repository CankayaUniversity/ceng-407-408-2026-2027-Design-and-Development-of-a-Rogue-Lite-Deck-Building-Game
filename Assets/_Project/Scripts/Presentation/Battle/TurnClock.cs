using System;
using Corpanimente.Rules.Battle;
using UnityEngine;

namespace Corpanimente.Presentation.Battle
{
    public sealed class TurnClock : MonoBehaviour
    {
        [SerializeField] private float turnDuration;

        private BattleSystem battle;
        private float elapsed;
        private int stepPauseTurn = -1;

        public bool IsDoubleSpeed { get; private set; }
        public bool IsStepMode { get; private set; }

        public void Bind(BattleSystem battle)
        {
            this.battle = battle ?? throw new ArgumentNullException(nameof(battle));
            elapsed = 0f;
            stepPauseTurn = -1;
        }

        public void SetDoubleSpeed(bool isDoubleSpeed)
        {
            IsDoubleSpeed = isDoubleSpeed;
        }

        public void SetStepMode(bool isStepMode)
        {
            IsStepMode = isStepMode;
        }

        private void Update()
        {
            if (battle == null || battle.Status != BattleStatus.Active || turnDuration <= 0f)
            {
                return;
            }

            TurnState state = battle.Turns.State;
            if (state != TurnState.Running && state != TurnState.PauseRequested)
            {
                return;
            }

            RequestStepPause();

            elapsed += Time.unscaledDeltaTime * (IsDoubleSpeed ? 2f : 1f);
            if (elapsed < turnDuration)
            {
                return;
            }

            elapsed -= turnDuration;
            battle.ResolveTurn();

            if (battle.Turns.State == TurnState.WaitingBetweenTurns)
            {
                elapsed = 0f;
            }
        }

        private void RequestStepPause()
        {
            if (IsStepMode && battle.Turns.State == TurnState.Running
                && stepPauseTurn != battle.Turns.TurnIndex)
            {
                stepPauseTurn = battle.Turns.TurnIndex;
                battle.RequestPause();
            }
        }
    }
}