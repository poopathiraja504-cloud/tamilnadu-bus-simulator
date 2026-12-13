using System.Collections.Generic;
using TamilNaduBusSimulator.Passengers;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "WorldCatalogManifest",
        menuName = "Tamil Nadu Bus Simulator/World Data/Catalog Manifest")]
    public sealed class WorldCatalogManifest : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private string contentVersion = "1.0.0";
        [SerializeField] private DistrictCatalog districts;
        [SerializeField] private SettlementCatalog settlements;
        [SerializeField] private VillageCatalog villages;
        [SerializeField] private BusStandCatalog busStands;
        [SerializeField] private BusStopCatalog busStops;
        [SerializeField] private TollGateCatalog tollGates;
        [SerializeField] private RoadHazardCatalog roadHazards;
        [SerializeField] private ServicePoiCatalog servicePois;
        [SerializeField] private RouteCatalog routes;
        [SerializeField] private NavigationGraphCatalog navigationGraph;
        [SerializeField] private JunctionCatalog junctions;
        [SerializeField] private RoadClassCatalog roadClasses;
        [SerializeField] private PassengerCatalog passengers;
        [SerializeField] private PassengerSpawnCatalog passengerSpawns;
        [SerializeField] private ConductorAnnouncementCatalog conductorAnnouncements;
        [SerializeField] private List<WorldPackageRecord> packages =
            new List<WorldPackageRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public string ContentVersion { get { return contentVersion; } }
        public DistrictCatalog Districts { get { return districts; } }
        public SettlementCatalog Settlements { get { return settlements; } }
        public VillageCatalog Villages { get { return villages; } }
        public BusStandCatalog BusStands { get { return busStands; } }
        public BusStopCatalog BusStops { get { return busStops; } }
        public TollGateCatalog TollGates { get { return tollGates; } }
        public RoadHazardCatalog RoadHazards { get { return roadHazards; } }
        public ServicePoiCatalog ServicePois { get { return servicePois; } }
        public RouteCatalog Routes { get { return routes; } }
        public NavigationGraphCatalog NavigationGraph { get { return navigationGraph; } }
        public JunctionCatalog Junctions { get { return junctions; } }
        public RoadClassCatalog RoadClasses { get { return roadClasses; } }
        public PassengerCatalog Passengers { get { return passengers; } }
        public PassengerSpawnCatalog PassengerSpawns { get { return passengerSpawns; } }
        public ConductorAnnouncementCatalog ConductorAnnouncements
        {
            get { return conductorAnnouncements; }
        }
        public IReadOnlyList<WorldPackageRecord> Packages { get { return packages; } }

        public void SetCatalogs(
            DistrictCatalog districtCatalog,
            SettlementCatalog settlementCatalog,
            VillageCatalog villageCatalog,
            BusStandCatalog busStandCatalog,
            BusStopCatalog busStopCatalog,
            TollGateCatalog tollGateCatalog,
            RoadHazardCatalog roadHazardCatalog,
            ServicePoiCatalog servicePoiCatalog,
            RouteCatalog routeCatalog,
            NavigationGraphCatalog graphCatalog,
            JunctionCatalog junctionCatalog,
            RoadClassCatalog roadClassCatalog,
            PassengerCatalog passengerCatalog,
            PassengerSpawnCatalog passengerSpawnCatalog,
            ConductorAnnouncementCatalog announcementCatalog)
        {
            districts = districtCatalog;
            settlements = settlementCatalog;
            villages = villageCatalog;
            busStands = busStandCatalog;
            busStops = busStopCatalog;
            tollGates = tollGateCatalog;
            roadHazards = roadHazardCatalog;
            servicePois = servicePoiCatalog;
            routes = routeCatalog;
            navigationGraph = graphCatalog;
            junctions = junctionCatalog;
            roadClasses = roadClassCatalog;
            passengers = passengerCatalog;
            passengerSpawns = passengerSpawnCatalog;
            conductorAnnouncements = announcementCatalog;
        }

        public void AddPackageIfMissing(WorldPackageRecord package)
        {
            if (package == null || string.IsNullOrWhiteSpace(package.id))
                return;
            if (!packages.Exists(existing => existing != null && existing.id == package.id))
                packages.Add(package);
        }
    }
}
