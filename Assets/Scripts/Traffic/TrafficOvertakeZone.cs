using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    [RequireComponent(typeof(Collider))]
    public sealed class TrafficOvertakeZone : MonoBehaviour
    {
        [SerializeField] private bool returnToMainLane;
        [SerializeField] private TrafficLanePath passingLane;

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            if (!trigger.isTrigger)
                Debug.LogError(
                    "Traffic overtake zones require a trigger collider.", this);
        }

        private void OnTriggerEnter(Collider other)
        {
            TrafficVehicleController vehicle =
                other.GetComponentInParent<TrafficVehicleController>();
            if (vehicle == null)
                return;

            if (returnToMainLane)
                vehicle.TryReturnToOriginalLane();
            else if (passingLane == null ||
                     !vehicle.TrySwitchToPassingLane(passingLane))
                Debug.Log(
                    "Traffic overtake skipped: passing lane is unavailable or not clear.", this);
        }
    }
}
