using UnityEngine;

namespace MaiGame
{
    public sealed class PlayerSpeedTracker : MonoBehaviour
    {
        [SerializeField] private float currentPlanarSpeed;
        [SerializeField] private float normalizedSpeed;
        [SerializeField] private float peakPlanarSpeed;

        public float CurrentPlanarSpeed => currentPlanarSpeed;
        public float NormalizedSpeed => normalizedSpeed;
        public float PeakPlanarSpeed => peakPlanarSpeed;

        public void Report(float planarSpeed, float referenceTopSpeed)
        {
            currentPlanarSpeed = planarSpeed;
            normalizedSpeed = referenceTopSpeed > 0.01f ? planarSpeed / referenceTopSpeed : 0f;
            peakPlanarSpeed = Mathf.Max(peakPlanarSpeed, planarSpeed);
        }
    }
}

