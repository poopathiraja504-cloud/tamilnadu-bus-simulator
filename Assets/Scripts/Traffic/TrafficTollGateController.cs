using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    [DisallowMultipleComponent]
    public sealed class TrafficTollGateController : MonoBehaviour
    {
        [SerializeField] private Collider gateZone;
        [SerializeField, Min(0)] private int tollChargeRupees = 100;
        [SerializeField, Min(0f)] private float stopDistanceMeters = 2f;

        public int TollChargeRupees { get { return tollChargeRupees; } }

        public bool ShouldStop(TrafficVehicleController vehicle)
        {
            if (vehicle == null || gateZone == null)
                return false;
            float distance = gateZone.bounds.SqrDistance(vehicle.transform.position);
            bool atGate = distance <= stopDistanceMeters * stopDistanceMeters;
            if (atGate && !vehicle.IsStoppedForToll)
                vehicle.SetStoppedForToll(true);
            return atGate;
        }

        public void ProcessPayment(TrafficVehicleController vehicle)
        {
            if (vehicle != null)
                vehicle.SetStoppedForToll(false);
        }
    }
}
