using System;
using Corpanimente.Rules.Battle;
using TMPro;
using UnityEngine;

namespace Corpanimente.Presentation.Battle
{
    /// <summary>Shows "Victory" or "Defeat" when the bound battle ends.</summary>
    public sealed class BattleResultView : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;

        private BattleSystem battle;

        public void Bind(BattleSystem newBattle)
        {
            if (newBattle == null)
            {
                throw new ArgumentNullException(nameof(newBattle));
            }

            Unbind();

            battle = newBattle;
            battle.Events.BattleEnded += HandleBattleEnded;

            // Draw the current state once; later updates come from BattleEnded.
            if (battle.Status == BattleStatus.Ended)
            {
                HandleBattleEnded(battle.Result);
            }
            else
            {
                panelRoot.SetActive(false);
            }
        }

        private void HandleBattleEnded(BattleResult result)
        {
            titleText.text = result == BattleResult.Victory ? "Victory" : "Defeat";
            panelRoot.SetActive(true);
        }

        private void Unbind()
        {
            if (battle != null)
            {
                battle.Events.BattleEnded -= HandleBattleEnded;
                battle = null;
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}