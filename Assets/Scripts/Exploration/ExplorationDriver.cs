using UnityEngine;

namespace Uncharted.Exploration
{
    /// <summary>
    /// Samples a moving target along its path. Teleports must call NotifyTeleport so the path is not filled in.
    /// </summary>
    public sealed class ExplorationDriver : MonoBehaviour
    {
        [SerializeField] private ExplorationSystem explorationSystem;
        [SerializeField] private Transform target;
        [SerializeField, Min(0f)] private float sampleDistanceInCells = 0.5f;
        [SerializeField] private bool revealOnEnable = true;

        private Vector3 previousPosition;
        private bool hasPreviousPosition;

        private void OnEnable()
        {
            if (target == null)
                target = transform;
            if (explorationSystem == null)
                explorationSystem = FindAnyObjectByType<ExplorationSystem>();

            if (target != null)
            {
                previousPosition = target.position;
                hasPreviousPosition = true;
                if (revealOnEnable && explorationSystem != null)
                    explorationSystem.RevealAt(previousPosition);
            }
        }

        private void Update()
        {
            if (explorationSystem == null || target == null)
                return;
            if (!hasPreviousPosition)
            {
                previousPosition = target.position;
                hasPreviousPosition = true;
                explorationSystem.RevealAt(previousPosition);
                return;
            }

            Vector3 currentPosition = target.position;
            Vector2 previousXZ = new Vector2(previousPosition.x, previousPosition.z);
            Vector2 currentXZ = new Vector2(currentPosition.x, currentPosition.z);
            float distance = Vector2.Distance(previousXZ, currentXZ);
            float sampleDistance = Mathf.Max(explorationSystem.MapConfig.CellSize * sampleDistanceInCells, 0.01f);

            if (distance < sampleDistance)
                return;

            int sampleCount = Mathf.CeilToInt(distance / sampleDistance);
            for (int i = 1; i <= sampleCount; i++)
                explorationSystem.RevealAt(Vector3.Lerp(previousPosition, currentPosition, i / (float)sampleCount));
            previousPosition = currentPosition;
        }

        public void NotifyTeleport()
        {
            if (target == null)
                target = transform;
            previousPosition = target.position;
            hasPreviousPosition = true;
            explorationSystem?.RevealAt(previousPosition);
        }

        public void NotifyTeleport(Vector3 destination)
        {
            previousPosition = destination;
            hasPreviousPosition = true;
            explorationSystem?.RevealAt(destination);
        }
    }
}
