using System;
using TamilNaduBusSimulator.World;
using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    [DisallowMultipleComponent]
    public sealed class TrafficWorldRuntime : MonoBehaviour
    {
        [SerializeField] private TrafficCatalog trafficCatalog;
        [SerializeField] private AddressablePrefabLoader prefabLoader;
        [SerializeField] private Transform runtimeRoot;

        private GameObject activeSpawnerObject;

        public bool IsTrafficRunning { get { return activeSpawnerObject != null; } }

        public void StartTraffic(
            TrafficLanePath[] lanes,
            TrafficSignalController[] signals)
        {
            if (activeSpawnerObject != null)
                throw new InvalidOperationException("Traffic is already running in this world.");
            if (trafficCatalog == null || prefabLoader == null)
                throw new InvalidOperationException(
                    "World traffic needs a catalog and Addressables prefab loader.");
            if (lanes == null || lanes.Length == 0)
                throw new ArgumentException("At least one authored lane path is required.", nameof(lanes));

            activeSpawnerObject = new GameObject("Traffic Spawner Runtime");
            activeSpawnerObject.SetActive(false);
            activeSpawnerObject.transform.SetParent(
                runtimeRoot == null ? transform : runtimeRoot, false);
            TrafficSpawner spawner = activeSpawnerObject.AddComponent<TrafficSpawner>();
            spawner.Configure(trafficCatalog, prefabLoader, lanes, signals);
            activeSpawnerObject.SetActive(true);
        }

        public void StopTraffic()
        {
            if (activeSpawnerObject == null)
                return;

            Destroy(activeSpawnerObject);
            activeSpawnerObject = null;
        }

        private void OnDestroy()
        {
            StopTraffic();
        }
    }
}
