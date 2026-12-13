using System;
using System.Collections.Generic;
using TamilNaduBusSimulator.Passengers;
using TamilNaduBusSimulator.WorldData;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace TamilNaduBusSimulator.Services
{
    [DisallowMultipleComponent]
    public sealed class PassengerVisualRuntime : MonoBehaviour
    {
        [SerializeField] private PassengerCatalog passengerCatalog;
        [SerializeField] private Transform waitingRoot;
        [SerializeField] private Transform seatedRoot;
        [SerializeField] private Transform[] passengerSeatAnchors;

        private readonly Dictionary<string, GameObject> visuals =
            new Dictionary<string, GameObject>(StringComparer.Ordinal);

        public bool SpawnWaitingPassenger(PassengerRecord passenger)
        {
            if (passenger == null)
                throw new ArgumentNullException(nameof(passenger));
            PassengerArchetypeRecord archetype =
                passengerCatalog == null ? null : passengerCatalog.Find(passenger.type);
            if (archetype == null ||
                string.IsNullOrWhiteSpace(archetype.addressablesKey))
            {
                Debug.LogWarning(
                    "Passenger visual is not licensed or configured: " + passenger.id, this);
                return false;
            }
            if (visuals.ContainsKey(passenger.id))
                return true;

            AsyncOperationHandle<GameObject> handle =
                Addressables.InstantiateAsync(archetype.addressablesKey,
                    waitingRoot != null ? waitingRoot.position : transform.position,
                    waitingRoot != null ? waitingRoot.rotation : transform.rotation,
                    waitingRoot);
            handle.Completed += operation => RegisterVisual(
                passenger.id, operation.Result);
            return true;
        }

        public bool SeatPassenger(PassengerRecord passenger)
        {
            if (passenger == null)
                throw new ArgumentNullException(nameof(passenger));
            GameObject visual;
            if (!visuals.TryGetValue(passenger.id, out visual) || visual == null)
                return false;

            int seatIndex = FindAvailableSeatIndex(passenger.id);
            if (seatIndex < 0)
                return false;

            visual.transform.SetParent(passengerSeatAnchors[seatIndex], false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            return true;
        }

        public bool DropPassenger(PassengerRecord passenger)
        {
            if (passenger == null)
                throw new ArgumentNullException(nameof(passenger));
            GameObject visual;
            if (!visuals.TryGetValue(passenger.id, out visual) || visual == null)
                return false;

            visuals.Remove(passenger.id);
            Addressables.ReleaseInstance(visual);
            return true;
        }

        private void RegisterVisual(string passengerId, GameObject visual)
        {
            if (visual == null)
            {
                Debug.LogWarning(
                    "Passenger Addressable instance failed for " + passengerId + ".", this);
                return;
            }
            visuals[passengerId] = visual;
        }

        private int FindAvailableSeatIndex(string boardedPassengerId)
        {
            if (passengerSeatAnchors == null)
                return -1;

            for (int i = 0; i < passengerSeatAnchors.Length; i++)
            {
                Transform anchor = passengerSeatAnchors[i];
                if (anchor == null)
                    continue;
                bool occupied = false;
                foreach (Transform child in anchor)
                {
                    if (child != null)
                    {
                        occupied = true;
                        break;
                    }
                }
                if (!occupied)
                    return i;
            }
            return -1;
        }

        private void OnDestroy()
        {
            foreach (GameObject visual in visuals.Values)
            {
                if (visual != null)
                    Addressables.ReleaseInstance(visual);
            }
            visuals.Clear();
        }
    }
}
