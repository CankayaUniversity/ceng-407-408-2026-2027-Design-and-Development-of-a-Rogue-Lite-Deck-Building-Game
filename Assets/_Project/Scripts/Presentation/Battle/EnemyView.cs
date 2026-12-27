using System;
using System.Collections.Generic;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using TMPro;
using UnityEngine;

namespace Corpanimente.Presentation.Battle
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class EnemyView : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("healthView")]
        [SerializeField] private HealthView soulHealthView;
        [SerializeField] private HealthView bodyHealthView;
        [SerializeField] private HealthView mindHealthView;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private TMP_Text nazarText;

        private SpriteRenderer enemyRenderer;
        private Sprite placeholderSprite;
        private Enemy boundEnemy;
        private BattleEvents battleEvents;

        private void InitializeRenderer()
        {
            if (enemyRenderer == null)
            {
                enemyRenderer = GetComponent<SpriteRenderer>();
                placeholderSprite = enemyRenderer.sprite;
            }
        }

        public void Bind(Enemy enemy, Sprite sprite, BattleEvents events)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            Unbind();
            InitializeRenderer();

            boundEnemy = enemy;
            battleEvents = events;

            enemyRenderer.sprite = sprite != null
                ? sprite
                : placeholderSprite;

            soulHealthView.Bind(enemy.GetHealth(CharacterType.Soul));
            bodyHealthView.Bind(enemy.GetHealth(CharacterType.Body));
            mindHealthView.Bind(enemy.GetHealth(CharacterType.Mind));

            battleEvents.TurnResolved += HandleTurnResolved;
            boundEnemy.GetHealth(CharacterType.Soul).Died += HandleEnemyDied;
            boundEnemy.GetHealth(CharacterType.Body).Died += HandleEnemyDied;
            boundEnemy.GetHealth(CharacterType.Mind).Died += HandleEnemyDied;

            RefreshTexts();

            gameObject.SetActive(enemy.IsAlive);
        }

        private void HandleTurnResolved(int turnIndex)
        {
            RefreshTexts();
        }

        private void HandleEnemyDied(Health health)
        {
            if (boundEnemy == null || boundEnemy.IsAlive)
            {
                return;
            }

            Unbind();
            gameObject.SetActive(false);
        }

        private void RefreshTexts()
        {
            int charges = boundEnemy.Nazar.Count;
            nazarText.text = charges > 0 ? $"Nazar {charges}" : string.Empty;

            EnemyAction action = boundEnemy.NextAction;

            if (action == null)
            {
                countdownText.text = string.Empty;
                actionText.text = string.Empty;
                return;
            }

            int turns = boundEnemy.TurnsUntilAction;

            countdownText.text = turns == 1
                ? "1 turn"
                : $"{turns} turns";

            List<string> descriptions = new List<string>();

            foreach (IEffectDefinition effect in action.Effects)
            {
                switch (effect.Kind)
                {
                    case EffectKind.Damage:
                        descriptions.Add(
                            $"{effect.Amount} damage to {action.TargetCharacter}"
                        );
                        break;

                    case EffectKind.Heal:
                        descriptions.Add($"Heal {effect.Amount}");
                        break;
                }
            }

            actionText.text = string.Join("\n", descriptions);
        }

        private void Unbind()
        {
            if (battleEvents != null)
            {
                battleEvents.TurnResolved -= HandleTurnResolved;
                battleEvents = null;
            }

            if (boundEnemy != null)
            {
                boundEnemy.GetHealth(CharacterType.Soul).Died -= HandleEnemyDied;
                boundEnemy.GetHealth(CharacterType.Body).Died -= HandleEnemyDied;
                boundEnemy.GetHealth(CharacterType.Mind).Died -= HandleEnemyDied;
                boundEnemy = null;
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
