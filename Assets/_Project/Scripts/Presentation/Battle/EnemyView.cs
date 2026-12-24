using System;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Characters;
using UnityEngine;

namespace Corpanimente.Presentation.Battle
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class EnemyView : MonoBehaviour
    {
        [SerializeField] private HealthView healthView;

        private SpriteRenderer enemyRenderer;
        private Sprite placeholderSprite;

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

            InitializeRenderer();

            enemyRenderer.sprite = sprite != null
                ? sprite
                : placeholderSprite;

            healthView.Bind(enemy.Health);

            gameObject.SetActive(enemy.Health.IsAlive);
        }
    }
}