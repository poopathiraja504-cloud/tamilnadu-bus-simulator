using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "RouteCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Route Catalog")]
    public sealed class RouteCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<RouteRecord> routes = new List<RouteRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<RouteRecord> Routes { get { return routes; } }

        public void AddIfMissing(RouteRecord record)
        {
            if (record != null &&
                !routes.Exists(existing => existing != null && existing.id == record.id))
                routes.Add(record);
        }
    }
}
