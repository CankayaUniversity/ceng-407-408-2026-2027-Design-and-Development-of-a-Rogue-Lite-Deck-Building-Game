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
        [SerializeField] private HealthView healthView;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text actionText;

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

            healthView.Bind(enemy.Health);

            battleEvents.TurnResolved += HandleTurnResolved;
            boundEnemy.Health.Died += HandleEnemyDied;

            RefreshTexts();

            gameObject.SetActive(enemy.Health.IsAlive);
        }

        private void HandleTurnResolved(int turnIndex)
        {
            RefreshTexts();
        }

        private void HandleEnemyDied(Health health)
        {
            Unbind();
            gameObject.SetActive(false);
        }

        private void RefreshTexts()
        {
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
                boundEnemy.Health.Died -= HandleEnemyDied;
                boundEnemy = null;
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}