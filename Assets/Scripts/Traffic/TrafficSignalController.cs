using System;
using System.Collections;
using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    public enum TrafficSignalPhase
    {
        Red,
        Green,
        Yellow
    }

    [DisallowMultipleComponent]
    public sealed class TrafficSignalController : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float redDurationSeconds = 12f;
        [SerializeField, Min(1f)] private float greenDurationSeconds = 18f;
        [SerializeField, Min(1f)] private float yellowDurationSeconds = 3f;

        private Coroutine cycle;

        public TrafficSignalPhase Phase { get; private set; }
        public bool AllowsTraffic { get { return Phase == TrafficSignalPhase.Green; } }
        public event Action<TrafficSignalPhase> PhaseChanged;

        private void OnEnable()
        {
            if (!ValidateConfiguration())
            {
                enabled = false;
                return;
            }

            SetPhase(TrafficSignalPhase.Red);
            cycle = StartCoroutine(RunCycle());
        }

        private void OnDisable()
        {
            if (cycle != null)
            {
                StopCoroutine(cycle);
                cycle = null;
            }
        }

        private bool ValidateConfiguration()
        {
            if (redDurationSeconds <= 0f || greenDurationSeconds <= 0f ||
                yellowDurationSeconds <= 0f ||
                float.IsNaN(redDurationSeconds) || float.IsNaN(greenDurationSeconds) ||
                float.IsNaN(yellowDurationSeconds) || float.IsInfinity(redDurationSeconds) ||
                float.IsInfinity(greenDurationSeconds) || float.IsInfinity(yellowDurationSeconds))
            {
                Debug.LogError(
                    "Traffic signal durations must be positive finite values.", this);
                return false;
            }

            return true;
        }

        private IEnumerator RunCycle()
        {
            while (true)
            {
                yield return new WaitForSeconds(redDurationSeconds);
                SetPhase(TrafficSignalPhase.Green);
                yield return new WaitForSeconds(greenDurationSeconds);
                SetPhase(TrafficSignalPhase.Yellow);
                yield return new WaitForSeconds(yellowDurationSeconds);
                SetPhase(TrafficSignalPhase.Red);
            }
        }

        private void SetPhase(TrafficSignalPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }
}
