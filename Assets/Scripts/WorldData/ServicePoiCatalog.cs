using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "ServicePoiCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Service POI Catalog")]
    public sealed class ServicePoiCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<ServicePoiRecord> pointsOfInterest =
            new List<ServicePoiRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<ServicePoiRecord> PointsOfInterest { get { return pointsOfInterest; } }
    }
}
