using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    public enum VisualAssetKind
    {
        Bus,
        TrafficVehicle,
        DistrictEnvironment,
        BusStand,
        BusStop,
        Village,
        City,
        Agriculture,
        CoconutFarm,
        BananaFarm,
        PaddyField,
        TeaEstate,
        Lake,
        River,
        Windmill,
        PetrolBunk,
        TeaShop,
        Hotel,
        TollGate,
        SpeedBreaker,
        RouteEnvironment
    }

    public enum VisualAssetReadiness
    {
        AwaitingLicensedSource,
        ReadyForIntegration,
        Deprecated
    }

    [Serializable]
    public sealed class VisualAssetRecord
    {
        public string id;
        public string displayName;
        public VisualAssetKind kind;
        public string address;
        public string addressablesGroup;
        public string sourceAssetPath;
        public string sourceProvider;
        public string license;
        public string attribution;
        public VisualAssetReadiness readiness = VisualAssetReadiness.AwaitingLicensedSource;
    }

    [CreateAssetMenu(
        fileName = "TamilNaduVisualAssetCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Visual Asset Catalog")]
    public sealed class VisualAssetCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<VisualAssetRecord> assets =
            new List<VisualAssetRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<VisualAssetRecord> Assets { get { return assets; } }

        public VisualAssetRecord FindById(string id)
        {
            return assets.FirstOrDefault(record =>
                record != null && string.Equals(record.id, id, StringComparison.Ordinal));
        }

        public VisualAssetRecord FindByAddress(string address)
        {
            return assets.FirstOrDefault(record =>
                record != null &&
                string.Equals(record.address, address, StringComparison.Ordinal));
        }

        public void AddIfMissing(VisualAssetRecord record)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.id))
                throw new ArgumentException("A visual asset record needs a stable ID.", nameof(record));

            if (FindById(record.id) == null)
                assets.Add(record);
        }
    }
}
