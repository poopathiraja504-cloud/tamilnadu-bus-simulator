using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    [DisallowMultipleComponent]
    public sealed class TrafficRailwayCrossingController : MonoBehaviour
    {
        [SerializeField] private Collider stoppingZone;
        [SerializeField, Min(0f)] private float trainWarningDistanceMeters = 250f;
        [SerializeField] private bool trainApproaching;
        [SerializeField] private Transform[] barriers;

        public bool IsCrossingBlocked { get { return trainApproaching; } }

        public void SetTrainApproaching(bool approaching)
        {
            trainApproaching = approaching;
            foreach (Transform barrier in barriers)
            {
                if (barrier == null)
                    continue;
                barrier.localRotation = Quaternion.Euler(
                    approaching ? 75f : 0f, 0f, 0f);
            }
        }

        public bool AllowsVehicle(TrafficVehicleController vehicle)
        {
            if (vehicle == null)
                return false;
            if (!trainApproaching)
                return true;
            if (stoppingZone == null)
                return false;
            if ((stoppingZone.transform.position - vehicle.transform.position).magnitude >
                trainWarningDistanceMeters)
                return true;
            return !stoppingZone.bounds.Contains(vehicle.transform.position);
        }
    }
}
