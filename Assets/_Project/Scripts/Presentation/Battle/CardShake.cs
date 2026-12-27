using System.Collections.Generic;
using UnityEngine;

namespace Corpanimente.Presentation.Battle
{
    /// <summary>Shakes a card when it triggers. It changes only rotation and scale, never the position.</summary>
    public sealed class CardShake : MonoBehaviour
    {
        [Header("Shake")]
        [SerializeField, Range(0f, 45f)] private float angle = 12f;
        [SerializeField, Range(0f, 0.5f)] private float growth = 0.14f;
        [SerializeField, Min(0.05f)] private float duration = 0.55f;
        [SerializeField, Min(0f)] private float swings = 2f;

        [Header("Failed shake")]
        [Tooltip("The part of the shake after which the card stops.")]
        [SerializeField, Range(0f, 1f)] private float failedStopPoint = 0.375f;
        [SerializeField, Min(0f)] private float failedHoldTime = 0.08f;
        [SerializeField, Min(0.01f)] private float failedReturnTime = 0.06f;

        [Header("Order")]
        [Tooltip("Seconds between the first two cards of a turn.")]
        [SerializeField, Min(0f)] private float firstGap = 0.25f;
        [Tooltip("How much shorter every next gap is. 0 keeps all gaps the same.")]
        [SerializeField, Range(0f, 0.9f)] private float speedUp = 0.16f;

        // Movements that play or wait, in the order of their start times.
        private readonly List<Movement> movements = new List<Movement>();

        public void PlayTriggered(int order)
        {
            Add(order, false);
        }

        public void PlayFailed(int order)
        {
            Add(order, true);
        }

        // Also drops the movements that still wait, and puts the card straight at once.
        public void Stop()
        {
            movements.Clear();
            SetPose(0f, 1f);
        }

        private void Update()
        {
            if (movements.Count == 0)
            {
                return;
            }

            // A card that acts again before its shake ends starts the new shake at once.
            while (movements.Count > 1 && movements[1].StartTime <= Time.time)
            {
                movements.RemoveAt(0);
            }

            Movement current = movements[0];
            float elapsed = Time.time - current.StartTime;
            if (elapsed < 0f)
            {
                return;
            }

            if (elapsed >= GetLength(current))
            {
                movements.RemoveAt(0);
                SetPose(0f, 1f);
                return;
            }

            if (current.IsFailed)
            {
                ShowFailed(elapsed);
            }
            else
            {
                ShowTriggered(elapsed);
            }
        }

        // A disabled object gets no Update, so it would stay in a crooked pose.
        private void OnDisable()
        {
            Stop();
        }

        private void Add(int order, bool isFailed)
        {
            float startTime = Time.time + GetDelay(order);

            // Numbers only grow in a turn, so a later start time is left from the turn before.
            movements.RemoveAll(movement => movement.StartTime > startTime);
            movements.Add(new Movement(startTime, isFailed));
        }

        // Every gap is shorter than the one before, so the cards follow each other faster and faster.
        private float GetDelay(int order)
        {
            float delay = 0f;
            float gap = firstGap;
            for (int i = 0; i < order; i++)
            {
                delay += gap;
                gap *= 1f - speedUp;
            }

            return delay;
        }

        private float GetLength(Movement movement)
        {
            return movement.IsFailed
                ? duration * failedStopPoint + failedHoldTime + failedReturnTime
                : duration;
        }

        private void ShowTriggered(float elapsed)
        {
            float progress = elapsed / duration;
            SetPose(GetAngle(progress), 1f + growth * GetFade(progress));
        }

        // Starts like a normal shake but does not grow, stops halfway and falls back.
        private void ShowFailed(float elapsed)
        {
            float stopTime = duration * failedStopPoint;
            if (elapsed < stopTime)
            {
                SetPose(GetAngle(elapsed / duration), 1f);
                return;
            }

            float returnElapsed = elapsed - stopTime - failedHoldTime;
            float remaining = 1f - Mathf.Clamp01(returnElapsed / failedReturnTime);
            SetPose(GetAngle(failedStopPoint) * remaining, 1f);
        }

        private float GetAngle(float progress)
        {
            return angle * GetFade(progress) * Mathf.Sin(progress * swings * 2f * Mathf.PI);
        }

        // 1 at the start and 0 at the end; it drops fast at first.
        private static float GetFade(float progress)
        {
            return (1f - progress) * (1f - progress);
        }

        private void SetPose(float zAngle, float scale)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, zAngle);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private readonly struct Movement
        {
            public float StartTime { get; }
            public bool IsFailed { get; }

            public Movement(float startTime, bool isFailed)
            {
                StartTime = startTime;
                IsFailed = isFailed;
            }
        }
    }
}