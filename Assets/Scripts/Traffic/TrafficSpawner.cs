using System;
using System.Collections;
using System.Linq;
using TamilNaduBusSimulator.World;
using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    [DisallowMultipleComponent]
    public sealed class TrafficSpawner : MonoBehaviour
    {
        [SerializeField] private TrafficCatalog trafficCatalog;
        [SerializeField] private AddressablePrefabLoader prefabLoader;
        [SerializeField] private TrafficLanePath[] spawnLanes;
        [SerializeField] private TrafficSignalController[] signals;
        [SerializeField, Min(0.5f)] private float spawnIntervalSeconds = 6f;

        private Coroutine spawnRoutine;

        public void Configure(
            TrafficCatalog catalog,
            AddressablePrefabLoader loader,
            TrafficLanePath[] lanes,
            TrafficSignalController[] trafficSignals)
        {
            if (isActiveAndEnabled)
                throw new InvalidOperationException(
                    "Configure traffic spawners before enabling them.");
            trafficCatalog = catalog;
            prefabLoader = loader;
            spawnLanes = lanes;
            signals = trafficSignals;
        }

        private void OnEnable()
        {
            if (ValidateConfiguration())
                spawnRoutine = StartCoroutine(SpawnLoop());
        }

        private void OnDisable()
        {
            if (spawnRoutine != null)
            {
                StopCoroutine(spawnRoutine);
                spawnRoutine = null;
            }
        }

        private void OnDestroy()
        {
            if (prefabLoader == null)
                return;
            TrafficVehicleController[] vehicles =
                GetComponentsInChildren<TrafficVehicleController>(true);
            foreach (TrafficVehicleController vehicle in vehicles)
                prefabLoader.Release(vehicle.gameObject);
        }

        private bool ValidateConfiguration()
        {
            if (trafficCatalog == null || prefabLoader == null ||
                spawnLanes == null || spawnLanes.Length == 0 ||
                spawnLanes.Any(lane => lane == null || !lane.IsValid) ||
                trafficCatalog.Vehicles.Count == 0 ||
                float.IsNaN(spawnIntervalSeconds) ||
                float.IsInfinity(spawnIntervalSeconds) ||
                spawnIntervalSeconds <= 0f)
            {
                Debug.LogError(
                    "TrafficSpawner requires a valid catalog, Addressables loader, lanes, " +
                    "and a positive spawn interval.", this);
                return false;
            }

            try
            {
                trafficCatalog.Validate();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return false;
            }
        }

        private IEnumerator SpawnLoop()
        {
            while (true)
            {
                SpawnNextVehicle();
                yield return new WaitForSeconds(spawnIntervalSeconds);
            }
        }

        private async void SpawnNextVehicle()
        {
            TrafficVehicleDefinition definition = ChooseVehicle();
            TrafficLanePath lane = spawnLanes[UnityEngine.Random.Range(0, spawnLanes.Length)];
            TrafficSignalController signal = signals == null || signals.Length == 0
                ? null
                : signals[UnityEngine.Random.Range(0, signals.Length)];

            try
            {
                GameObject instance = await prefabLoader.InstantiateAsync(
                    definition.visualAssetId, transform);
                if (this == null || !isActiveAndEnabled)
                {
                    prefabLoader.Release(instance);
                    return;
                }

                TrafficVehicleController controller =
                    instance.GetComponent<TrafficVehicleController>();
                if (controller == null)
                {
                    prefabLoader.Release(instance);
                    Debug.LogError(
                        "Traffic prefab '" + definition.visualAssetId +
                        "' is missing TrafficVehicleController.", this);
                    return;
                }

                float speedKph = UnityEngine.Random.Range(
                    definition.minimumSpeedKph, definition.maximumSpeedKph);
                controller.Configure(lane, speedKph, signal);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "Could not spawn traffic vehicle '" + definition.id + "': " +
                    exception.Message, this);
            }
        }

        private TrafficVehicleDefinition ChooseVehicle()
        {
            float totalWeight = trafficCatalog.Vehicles.Sum(vehicle => vehicle.spawnWeight);
            if (totalWeight <= 0f)
                throw new InvalidOperationException(
                    "Traffic catalog has no positive spawn weights.");

            float selection = UnityEngine.Random.value * totalWeight;
            foreach (TrafficVehicleDefinition vehicle in trafficCatalog.Vehicles)
            {
                selection -= vehicle.spawnWeight;
                if (selection <= 0f)
                    return vehicle;
            }

            return trafficCatalog.Vehicles[trafficCatalog.Vehicles.Count - 1];
        }
    }
}
