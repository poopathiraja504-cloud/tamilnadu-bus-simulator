using System;
using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    public enum ProductionAssetClass
    {
        TnstcBus,
        SetcBus,
        SleeperBus,
        SemiSleeperBus,
        OmniBus,
        MiniBus,
        Passenger,
        BusStand,
        Village,
        Town,
        City,
        PaddyField,
        CoconutFarm,
        BananaFarm,
        TeaEstate,
        Lake,
        River,
        Windmill,
        ServicePoint,
        TollGate,
        RailwayCrossing,
        TrafficVehicle,
        Audio
    }

    [Serializable]
    public sealed class ProductionAssetRequirement
    {
        public string id;
        public ProductionAssetClass assetClass;
        public string districtId;
        public string prefabAddress;
        public string sourceAssetPath;
        public string licenseReference;
        public string provider;
        public bool lodsCompleted;
        public bool mobileValidated;
        public bool addressablesRegistered;
    }

    [CreateAssetMenu(
        fileName = "ProductionAssetManifest",
        menuName = "Tamil Nadu Bus Simulator/Release/Production Asset Manifest")]
    public sealed class ProductionAssetManifest : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<ProductionAssetRequirement> requirements =
            new List<ProductionAssetRequirement>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<ProductionAssetRequirement> Requirements
        {
            get { return requirements; }
        }

        public void AddIfMissing(ProductionAssetRequirement requirement)
        {
            if (requirement == null ||
                string.IsNullOrWhiteSpace(requirement.id))
                throw new ArgumentException("Asset requirements require an ID.",
                    nameof(requirement));
            if (!requirements.Exists(item =>
                item != null && item.id == requirement.id))
                requirements.Add(requirement);
        }

        public int ValidatedCount()
        {
            int count = 0;
            foreach (ProductionAssetRequirement requirement in requirements)
            {
                if (requirement != null &&
                    !string.IsNullOrWhiteSpace(requirement.sourceAssetPath) &&
                    !string.IsNullOrWhiteSpace(requirement.licenseReference) &&
                    !string.IsNullOrWhiteSpace(requirement.provider) &&
                    requirement.lodsCompleted &&
                    requirement.mobileValidated &&
                    requirement.addressablesRegistered)
                    count++;
            }
            return count;
        }
    }
}
