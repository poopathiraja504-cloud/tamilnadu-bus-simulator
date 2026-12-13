using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    public enum TrafficVehicleKind
    {
        Car,
        Bike,
        AutoRickshaw,
        Truck,
        Tractor,
        TnstcBus,
        SetcBus
    }

    [Serializable]
    public sealed class TrafficVehicleDefinition
    {
        public string id;
        public string displayName;
        public TrafficVehicleKind kind;
        public string visualAssetId;
        [Min(0.1f)] public float minimumSpeedKph = 20f;
        [Min(0.1f)] public float maximumSpeedKph = 45f;
        [Min(0f)] public float spawnWeight = 1f;
    }

    [CreateAssetMenu(
        fileName = "TamilNaduTrafficCatalog",
        menuName = "Tamil Nadu Bus Simulator/Traffic/Traffic Catalog")]
    public sealed class TrafficCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<TrafficVehicleDefinition> vehicles =
            new List<TrafficVehicleDefinition>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<TrafficVehicleDefinition> Vehicles { get { return vehicles; } }

        public TrafficVehicleDefinition Find(string id)
        {
            return vehicles.FirstOrDefault(vehicle =>
                vehicle != null && string.Equals(vehicle.id, id, StringComparison.Ordinal));
        }

        public void AddIfMissing(TrafficVehicleDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.id))
                throw new ArgumentException(
                    "Traffic definitions require a stable ID.", nameof(definition));
            if (Find(definition.id) == null)
                vehicles.Add(definition);
        }

        public void Validate()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            float totalSpawnWeight = 0f;
            foreach (TrafficVehicleDefinition vehicle in vehicles)
            {
                if (vehicle == null ||
                    string.IsNullOrWhiteSpace(vehicle.id) ||
                    string.IsNullOrWhiteSpace(vehicle.visualAssetId) ||
                    !ids.Add(vehicle.id))
                    throw new InvalidOperationException(
                        "Traffic catalog has a missing or duplicate vehicle ID/reference.");
                if (float.IsNaN(vehicle.minimumSpeedKph) ||
                    float.IsInfinity(vehicle.minimumSpeedKph) ||
                    float.IsNaN(vehicle.maximumSpeedKph) ||
                    float.IsInfinity(vehicle.maximumSpeedKph) ||
                    vehicle.minimumSpeedKph <= 0f ||
                    vehicle.maximumSpeedKph < vehicle.minimumSpeedKph ||
                    float.IsNaN(vehicle.spawnWeight) ||
                    float.IsInfinity(vehicle.spawnWeight) ||
                    vehicle.spawnWeight < 0f)
                    throw new InvalidOperationException(
                        "Traffic speed range or spawn weight is invalid for " + vehicle.id + ".");
                totalSpawnWeight += vehicle.spawnWeight;
            }
            if (totalSpawnWeight <= 0f || float.IsInfinity(totalSpawnWeight))
                throw new InvalidOperationException(
                    "Traffic catalog must contain a positive finite total spawn weight.");
        }
    }
}
