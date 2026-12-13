using System;
using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.Vehicle
{
    public enum BusFleetClass
    {
        Tnstc,
        Setc,
        PrivateOmni,
        Sleeper,
        SemiSleeper,
        MiniBus
    }

    [DisallowMultipleComponent]
    public sealed class BusPrefabContract : MonoBehaviour
    {
        [SerializeField] private string busId;
        [SerializeField] private BusFleetClass fleetClass;
        [SerializeField, Min(1)] private int passengerCapacity = 1;
        [SerializeField] private Transform exteriorRoot;
        [SerializeField] private Transform interiorRoot;
        [SerializeField] private Transform driverCockpit;
        [SerializeField] private Transform steeringWheel;
        [SerializeField] private Transform frontDoor;
        [SerializeField] private Transform rearDoor;
        [SerializeField] private Transform luggageCompartment;
        [SerializeField] private Transform ledBoardMount;
        [SerializeField] private List<Transform> seatAnchors = new List<Transform>();

        public string BusId { get { return busId; } }
        public BusFleetClass FleetClass { get { return fleetClass; } }
        public int PassengerCapacity { get { return passengerCapacity; } }
        public Transform ExteriorRoot { get { return exteriorRoot; } }
        public Transform InteriorRoot { get { return interiorRoot; } }
        public Transform DriverCockpit { get { return driverCockpit; } }
        public Transform SteeringWheel { get { return steeringWheel; } }
        public Transform FrontDoor { get { return frontDoor; } }
        public Transform RearDoor { get { return rearDoor; } }
        public Transform LuggageCompartment { get { return luggageCompartment; } }
        public Transform LedBoardMount { get { return ledBoardMount; } }
        public IReadOnlyList<Transform> SeatAnchors { get { return seatAnchors; } }

        public void ValidateForRuntime()
        {
            if (string.IsNullOrWhiteSpace(busId))
                throw new InvalidOperationException("Bus prefab has no stable bus ID.");
            if (passengerCapacity < 1)
                throw new InvalidOperationException(
                    "Bus prefab passenger capacity must be positive: " + busId);
            Require(exteriorRoot, "exteriorRoot");
            Require(interiorRoot, "interiorRoot");
            Require(driverCockpit, "driverCockpit");
            Require(steeringWheel, "steeringWheel");
            Require(frontDoor, "frontDoor");
            Require(ledBoardMount, "ledBoardMount");

            if (seatAnchors == null || seatAnchors.Count < passengerCapacity)
                throw new InvalidOperationException(
                    "Bus prefab must define at least one seat anchor per passenger seat: " +
                    busId);
            foreach (Transform seat in seatAnchors)
                Require(seat, "seatAnchor");
        }

        private void Require(Transform part, string partName)
        {
            if (part == null)
                throw new InvalidOperationException(
                    "Bus prefab '" + busId + "' is missing required part " + partName + ".");
        }
    }
}
