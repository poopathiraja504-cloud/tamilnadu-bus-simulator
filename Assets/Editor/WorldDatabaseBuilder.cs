using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Passengers;
using TamilNaduBusSimulator.WorldData;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace TamilNaduBusSimulator.Editor
{
    public static class WorldDatabaseBuilder
    {
        private const string Root = "Assets/WorldData";
        private const string CatalogFolder = Root + "/Catalogs";
        private const string DistrictCatalogPath = CatalogFolder + "/DistrictCatalog.asset";
        private const string ManifestPath = CatalogFolder + "/WorldCatalogManifest.asset";
        private const int ExpectedDistrictCount = 38;

        [NoAutoStaticsCleanup]
        private static readonly string[,] DistrictSeeds =
        {
            { "ariyalur", "Ariyalur" },
            { "chengalpattu", "Chengalpattu" },
            { "chennai", "Chennai" },
            { "coimbatore", "Coimbatore" },
            { "cuddalore", "Cuddalore" },
            { "dharmapuri", "Dharmapuri" },
            { "dindigul", "Dindigul" },
            { "erode", "Erode" },
            { "kallakurichi", "Kallakurichi" },
            { "kancheepuram", "Kancheepuram" },
            { "kanniyakumari", "Kanniyakumari" },
            { "karur", "Karur" },
            { "krishnagiri", "Krishnagiri" },
            { "madurai", "Madurai" },
            { "mayiladuthurai", "Mayiladuthurai" },
            { "nagapattinam", "Nagapattinam" },
            { "namakkal", "Namakkal" },
            { "nilgiris", "The Nilgiris" },
            { "perambalur", "Perambalur" },
            { "pudukkottai", "Pudukkottai" },
            { "ramanathapuram", "Ramanathapuram" },
            { "ranipet", "Ranipet" },
            { "salem", "Salem" },
            { "sivaganga", "Sivaganga" },
            { "tenkasi", "Tenkasi" },
            { "thanjavur", "Thanjavur" },
            { "theni", "Theni" },
            { "thoothukudi", "Thoothukudi" },
            { "tiruchirappalli", "Tiruchirappalli" },
            { "tirunelveli", "Tirunelveli" },
            { "tirupathur", "Tirupathur" },
            { "tiruppur", "Tiruppur" },
            { "tiruvallur", "Tiruvallur" },
            { "tiruvannamalai", "Tiruvannamalai" },
            { "tiruvarur", "Tiruvarur" },
            { "vellore", "Vellore" },
            { "viluppuram", "Viluppuram" },
            { "virudhunagar", "Virudhunagar" }
        };

        [NoAutoStaticsCleanup]
        private static readonly SettlementRecord[] SettlementSeeds =
        {
            Settlement("ariyalur", "Ariyalur", "ariyalur", SettlementKind.Town),
            Settlement("chengalpattu", "Chengalpattu", "chengalpattu", SettlementKind.Town),
            Settlement("chennai", "Chennai", "chennai", SettlementKind.City),
            Settlement("coimbatore", "Coimbatore", "coimbatore", SettlementKind.City),
            Settlement("cuddalore", "Cuddalore", "cuddalore", SettlementKind.Town),
            Settlement("dharmapuri", "Dharmapuri", "dharmapuri", SettlementKind.Town),
            Settlement("dindigul", "Dindigul", "dindigul", SettlementKind.Town),
            Settlement("erode", "Erode", "erode", SettlementKind.City),
            Settlement("kallakurichi", "Kallakurichi", "kallakurichi", SettlementKind.Town),
            Settlement("kancheepuram", "Kancheepuram", "kancheepuram", SettlementKind.Town),
            Settlement("nagercoil", "Nagercoil", "kanniyakumari", SettlementKind.City),
            Settlement("karur", "Karur", "karur", SettlementKind.Town),
            Settlement("krishnagiri", "Krishnagiri", "krishnagiri", SettlementKind.Town),
            Settlement("madurai", "Madurai", "madurai", SettlementKind.City),
            Settlement("mayiladuthurai", "Mayiladuthurai", "mayiladuthurai", SettlementKind.Town),
            Settlement("nagapattinam", "Nagapattinam", "nagapattinam", SettlementKind.Town),
            Settlement("namakkal", "Namakkal", "namakkal", SettlementKind.Town),
            Settlement("ooty", "Ooty", "nilgiris", SettlementKind.City),
            Settlement("perambalur", "Perambalur", "perambalur", SettlementKind.Town),
            Settlement("pudukkottai", "Pudukkottai", "pudukkottai", SettlementKind.Town),
            Settlement("ramanathapuram", "Ramanathapuram", "ramanathapuram", SettlementKind.Town),
            Settlement("ranipet", "Ranipet", "ranipet", SettlementKind.Town),
            Settlement("salem", "Salem", "salem", SettlementKind.City),
            Settlement("kanyakumari", "Kanyakumari", "kanniyakumari", SettlementKind.Town),
            Settlement("sivaganga", "Sivaganga", "sivaganga", SettlementKind.Town),
            Settlement("tenkasi", "Tenkasi", "tenkasi", SettlementKind.Town),
            Settlement("thanjavur", "Thanjavur", "thanjavur", SettlementKind.Town),
            Settlement("theni", "Theni", "theni", SettlementKind.Town),
            Settlement("thoothukudi", "Thoothukudi", "thoothukudi", SettlementKind.City),
            Settlement("tiruchirappalli", "Tiruchirappalli", "tiruchirappalli", SettlementKind.City),
            Settlement("tirunelveli", "Tirunelveli", "tirunelveli", SettlementKind.City),
            Settlement("tirupathur", "Tirupathur", "tirupathur", SettlementKind.Town),
            Settlement("tiruppur", "Tiruppur", "tiruppur", SettlementKind.City),
            Settlement("tiruvallur", "Tiruvallur", "tiruvallur", SettlementKind.Town),
            Settlement("tiruvannamalai", "Tiruvannamalai", "tiruvannamalai", SettlementKind.Town),
            Settlement("tiruvarur", "Tiruvarur", "tiruvarur", SettlementKind.Town),
            Settlement("vellore", "Vellore", "vellore", SettlementKind.Town),
            Settlement("viluppuram", "Viluppuram", "viluppuram", SettlementKind.Town),
            Settlement("virudhunagar", "Virudhunagar", "virudhunagar", SettlementKind.Town),
            Settlement("tambaram", "Tambaram", "chengalpattu", SettlementKind.Town),
            Settlement("avadi", "Avadi", "tiruvallur", SettlementKind.Town),
            Settlement("pollachi", "Pollachi", "coimbatore", SettlementKind.Town),
            Settlement("mettupalayam", "Mettupalayam", "coimbatore", SettlementKind.Town),
            Settlement("palani", "Palani", "dindigul", SettlementKind.Town),
            Settlement("srirangam", "Srirangam", "tiruchirappalli", SettlementKind.Town),
            Settlement("perundurai", "Perundurai", "erode", SettlementKind.Town),
            Settlement("gobichettipalayam", "Gobichettipalayam", "erode", SettlementKind.Town),
            Settlement("avinashi", "Avinashi", "tiruppur", SettlementKind.Town),
            Settlement("dharapuram", "Dharapuram", "tiruppur", SettlementKind.Town),
            Settlement("rameswaram", "Rameswaram", "ramanathapuram", SettlementKind.Town),
            Settlement("paramakudi", "Paramakudi", "ramanathapuram", SettlementKind.Town),
            Settlement("kovilpatti", "Kovilpatti", "thoothukudi", SettlementKind.Town),
            Settlement("tiruchendur", "Tiruchendur", "thoothukudi", SettlementKind.Town),
            Settlement("coonoor", "Coonoor", "nilgiris", SettlementKind.Town),
            Settlement("gudalur", "Gudalur", "nilgiris", SettlementKind.Town),
            Settlement("thirumangalam", "Thirumangalam", "madurai", SettlementKind.Town),
            Settlement("melur", "Melur", "madurai", SettlementKind.Town),
            Settlement("ulundurpet", "Ulundurpet", "viluppuram", SettlementKind.Town),
            Settlement("attur", "Attur", "salem", SettlementKind.Town),
            Settlement("srivaikuntam", "Srivaikuntam", "thoothukudi", SettlementKind.Town)
        };

        [NoAutoStaticsCleanup]
        private static readonly BusStandRecord[] BusStandSeeds =
        {
            BusStand("chennai-cmbt", "Chennai Mofussil Bus Terminus (CMBT)",
                "chennai", "chennai", 13.0685197, 80.2039836,
                "https://www.openstreetmap.org/node/5321248890"),
            BusStand("coimbatore-gandhipuram", "Gandhipuram Central Bus Stand",
                "coimbatore", "coimbatore", 11.0140924, 76.9669404,
                "https://www.openstreetmap.org/way/506390719"),
            BusStand("coimbatore-singanallur", "Singanallur Bus Stand",
                "coimbatore", "coimbatore"),
            BusStand("madurai-mattuthavani", "M.G.R. Mattuthavani Bus Stand",
                "madurai", "madurai", 9.9440908, 78.1560430,
                "https://www.openstreetmap.org/node/12882891477"),
            BusStand("salem-new", "Salem New Bus Stand",
                "salem", "salem"),
            BusStand("tiruchirappalli-central", "Tiruchirappalli Central Bus Stand",
                "tiruchirappalli", "tiruchirappalli", 10.7986731, 78.6803703,
                "https://www.openstreetmap.org/way/205272990"),
            BusStand("tiruchirappalli-chatram", "Chatram Bus Stand",
                "tiruchirappalli", "tiruchirappalli"),
            BusStand("erode-central", "Erode Central Bus Stand",
                "erode", "erode"),
            BusStand("tiruppur-central", "Tiruppur Central Bus Stand",
                "tiruppur", "tiruppur"),
            BusStand("tirunelveli-new", "Tirunelveli New Bus Stand",
                "tirunelveli", "tirunelveli", 8.7027219, 77.7277144,
                "https://www.openstreetmap.org/way/179314047"),
            BusStand("ramanathapuram-central", "Ramanathapuram Bus Stand",
                "ramanathapuram", "ramanathapuram"),
            BusStand("thoothukudi-new", "Thoothukudi New Bus Stand",
                "thoothukudi", "thoothukudi", 8.8105721, 78.1373609,
                "https://www.openstreetmap.org/node/11906447553"),
            BusStand("nilgiris-ooty", "Ooty Central Bus Stand",
                "nilgiris", "ooty"),
            BusStand("nilgiris-coonoor", "Coonoor Bus Stand",
                "nilgiris", "coonoor")
        };

        [NoAutoStaticsCleanup]
        private static readonly BusStopRecord[] BusStopSeeds =
        {
            BusStop("stop-avinashi", "Avinashi Bus Stop", "tiruppur", "avinashi"),
            BusStop("stop-perundurai", "Perundurai Bus Stop", "erode", "perundurai"),
            BusStop("stop-srirangam", "Srirangam Bus Stop", "tiruchirappalli", "srirangam"),
            BusStop("stop-pollachi", "Pollachi Bus Stop", "coimbatore", "pollachi"),
            BusStop("stop-mettupalayam", "Mettupalayam Bus Stop", "coimbatore", "mettupalayam"),
            BusStop("stop-palani", "Palani Bus Stop", "dindigul", "palani"),
            BusStop("stop-rameswaram", "Rameswaram Bus Stop", "ramanathapuram", "rameswaram"),
            BusStop("stop-paramakudi", "Paramakudi Bus Stop", "ramanathapuram", "paramakudi"),
            BusStop("stop-kovilpatti", "Kovilpatti Bus Stop", "thoothukudi", "kovilpatti"),
            BusStop("stop-tiruchendur", "Tiruchendur Bus Stop", "thoothukudi", "tiruchendur"),
            BusStop("stop-coonoor", "Coonoor Bus Stop", "nilgiris", "coonoor"),
            BusStop("stop-gudalur", "Gudalur Bus Stop", "nilgiris", "gudalur"),
            BusStop("stop-thirumangalam", "Thirumangalam Bus Stop", "madurai", "thirumangalam"),
            BusStop("stop-melur", "Melur Bus Stop", "madurai", "melur"),
            BusStop("stop-villupuram", "Viluppuram Bus Stop", "viluppuram", "viluppuram"),
            BusStop("stop-ulundurpet", "Ulundurpet Bus Stop", "viluppuram", "ulundurpet"),
            BusStop("stop-attur", "Attur Bus Stop", "salem", "attur"),
            BusStop("stop-perambalur", "Perambalur Bus Stop", "perambalur", "perambalur"),
            BusStop("stop-dindigul", "Dindigul Bus Stop", "dindigul", "dindigul"),
            BusStop("stop-salem", "Salem Bus Stop", "salem", "salem"),
            BusStop("stop-erode", "Erode Bus Stop", "erode", "erode"),
            BusStop("stop-tiruppur", "Tiruppur Bus Stop", "tiruppur", "tiruppur"),
            BusStop("stop-srivaikuntam", "Srivaikuntam Bus Stop", "thoothukudi", "srivaikuntam")
        };

        [NoAutoStaticsCleanup]
        private static readonly TollGateRecord[] TollGateSeeds =
        {
            TollGate("paranur", "Paranur Toll Plaza", "chengalpattu"),
            TollGate("vikravandi", "Vikravandi Toll Plaza", "viluppuram"),
            TollGate("sengurichi", "Sengurichi Toll Plaza", "kallakurichi"),
            TollGate("veppur", "Veppur Toll Plaza", "perambalur"),
            TollGate("samayapuram", "Samayapuram Toll Plaza", "tiruchirappalli"),
            TollGate("vaiguntham", "Vaiguntham Toll Plaza", "salem"),
            TollGate("kaniyur", "Kaniyur Toll Plaza", "coimbatore"),
            TollGate("kappalur", "Kappalur Toll Plaza", "madurai")
        };

        [NoAutoStaticsCleanup]
        private static readonly RouteRecord[] RouteSeeds = CreateRouteSeeds();

        [NoAutoStaticsCleanup]
        private static readonly RoadClassRecord[] RoadClassSeeds =
        {
            RoadClassDefinition("national-highway", "National Highway",
                RoadClass.NationalHighway, 80f),
            RoadClassDefinition("state-highway", "State Highway",
                RoadClass.StateHighway, 60f),
            RoadClassDefinition("city-road", "City Road",
                RoadClass.CityRoad, 40f),
            RoadClassDefinition("village-road", "Village Road",
                RoadClass.VillageRoad, 30f),
            RoadClassDefinition("ghat-road", "Ghat Road",
                RoadClass.GhatRoad, 25f),
            RoadClassDefinition("bypass", "Bypass",
                RoadClass.Bypass, 70f)
        };

        [NoAutoStaticsCleanup]
        private static readonly string[,] JunctionSeeds =
        {
            { "chennai", "Chennai route-network node (schematic)" },
            { "coimbatore", "Coimbatore route-network node (schematic)" },
            { "madurai", "Madurai route-network node (schematic)" },
            { "tirunelveli", "Tirunelveli route-network node (schematic)" }
        };

        [NoAutoStaticsCleanup]
        private static readonly PassengerArchetypeRecord[] PassengerArchetypeSeeds =
        {
            PassengerArchetype("student", PassengerType.Student, "Student", 1),
            PassengerArchetype("office-worker", PassengerType.OfficeWorker, "Office Worker", 2),
            PassengerArchetype("villager", PassengerType.Villager, "Villager", 2),
            PassengerArchetype("tourist", PassengerType.Tourist, "Tourist", 3)
        };

        [NoAutoStaticsCleanup]
        private static readonly PassengerSpawnRecord[] PassengerSpawnSeeds =
        {
            PassengerSpawn("spawn-chennai-trichy-villupuram", "chennai-trichy",
                "stop-villupuram", "stop-perambalur", PassengerType.Student, 2, 1),
            PassengerSpawn("spawn-chennai-madurai-ulundurpet", "chennai-madurai",
                "stop-ulundurpet", "stop-dindigul", PassengerType.OfficeWorker, 2, 1),
            PassengerSpawn("spawn-coimbatore-erode-avinashi", "coimbatore-erode",
                "stop-avinashi", "stop-perundurai", PassengerType.Villager, 2, 1),
            PassengerSpawn("spawn-coimbatore-ooty-mettupalayam", "coimbatore-ooty",
                "stop-mettupalayam", "stop-coonoor", PassengerType.Tourist, 2, 2),
            PassengerSpawn("spawn-chennai-coimbatore-salem", "chennai-coimbatore",
                "stop-salem", "stop-erode", PassengerType.OfficeWorker, 1, 1)
        };

        [NoAutoStaticsCleanup]
        private static readonly ConductorAnnouncementRecord[] AnnouncementSeeds =
        {
            Announcement(
                "next-stop", ConductorAnnouncementKind.NextStop,
                "அடுத்த நிறுத்தம்: {stop}", "Next stop: {stop}"),
            Announcement(
                "passenger-drop", ConductorAnnouncementKind.PassengerDrop,
                "{stop} நிறுத்தத்தில் பயணிகள் இறங்குகிறார்கள்", "Passengers alight at {stop}"),
            Announcement(
                "destination", ConductorAnnouncementKind.DestinationAnnouncement,
                "செல்லும் இடம்: {stop}", "Destination: {stop}"),
            Announcement(
                "current-stop", ConductorAnnouncementKind.CurrentStop,
                "தற்போதைய நிறுத்தம்: {stop}", "Current stop: {stop}"),
            Announcement(
                "bus-stop-ahead", ConductorAnnouncementKind.BusStopAhead,
                "முன்னால் பேருந்து நிறுத்தம் உள்ளது", "Bus stop ahead"),
            Announcement(
                "boarding-open", ConductorAnnouncementKind.BoardingOpen,
                "பயணிகள் ஏறலாம்", "Passengers may board"),
            Announcement(
                "bus-departing", ConductorAnnouncementKind.BusDeparting,
                "பேருந்து புறப்படுகிறது", "Bus is departing")
        };

        [MenuItem("Tamil Nadu Bus Simulator/World Data/Build Catalog Foundation")]
        public static void BuildCatalogFoundation()
        {
            EnsureFolder("Assets", "WorldData");
            EnsureFolder(Root, "Catalogs");

            DistrictCatalog districts = EnsureAsset<DistrictCatalog>(DistrictCatalogPath);
            SettlementCatalog settlements = EnsureAsset<SettlementCatalog>(
                CatalogFolder + "/SettlementCatalog.asset");
            VillageCatalog villages = EnsureAsset<VillageCatalog>(
                CatalogFolder + "/VillageCatalog.asset");
            BusStandCatalog busStands = EnsureAsset<BusStandCatalog>(
                CatalogFolder + "/BusStandCatalog.asset");
            BusStopCatalog busStops = EnsureAsset<BusStopCatalog>(
                CatalogFolder + "/BusStopCatalog.asset");
            TollGateCatalog tollGates = EnsureAsset<TollGateCatalog>(
                CatalogFolder + "/TollGateCatalog.asset");
            RoadHazardCatalog roadHazards = EnsureAsset<RoadHazardCatalog>(
                CatalogFolder + "/RoadHazardCatalog.asset");
            ServicePoiCatalog servicePois = EnsureAsset<ServicePoiCatalog>(
                CatalogFolder + "/ServicePoiCatalog.asset");
            RouteCatalog routes = EnsureAsset<RouteCatalog>(
                CatalogFolder + "/RouteCatalog.asset");
            NavigationGraphCatalog graph = EnsureAsset<NavigationGraphCatalog>(
                CatalogFolder + "/NavigationGraphCatalog.asset");
            JunctionCatalog junctions = EnsureAsset<JunctionCatalog>(
                CatalogFolder + "/JunctionCatalog.asset");
            RoadClassCatalog roadClasses = EnsureAsset<RoadClassCatalog>(
                CatalogFolder + "/RoadClassCatalog.asset");
            PassengerCatalog passengers = EnsureAsset<PassengerCatalog>(
                CatalogFolder + "/PassengerCatalog.asset");
            PassengerSpawnCatalog passengerSpawns = EnsureAsset<PassengerSpawnCatalog>(
                CatalogFolder + "/PassengerSpawnCatalog.asset");
            ConductorAnnouncementCatalog conductorAnnouncements =
                EnsureAsset<ConductorAnnouncementCatalog>(
                    CatalogFolder + "/ConductorAnnouncementCatalog.asset");
            WorldCatalogManifest manifest = EnsureAsset<WorldCatalogManifest>(ManifestPath);

            for (int i = 0; i < DistrictSeeds.GetLength(0); i++)
            {
                string districtId = DistrictSeeds[i, 0];
                string addressablesKey = "world/districts/" + districtId;
                districts.AddIfMissing(new DistrictRecord
                {
                    id = districtId,
                    displayName = DistrictSeeds[i, 1],
                    addressablesKey = addressablesKey,
                    contentStatus = WorldContentStatus.MetadataOnly
                });
                manifest.AddPackageIfMissing(new WorldPackageRecord
                {
                    id = "tn-district-" + districtId,
                    addressablesKey = addressablesKey,
                    districtIds = new List<string> { districtId },
                    contentStatus = WorldContentStatus.MetadataOnly
                });
            }

            foreach (SettlementRecord settlement in SettlementSeeds)
                settlements.AddIfMissing(settlement);

            foreach (BusStandRecord busStand in BusStandSeeds)
                busStands.AddIfMissing(busStand);

            foreach (BusStopRecord busStop in BusStopSeeds)
                busStops.AddIfMissing(busStop);

            foreach (TollGateRecord tollGate in TollGateSeeds)
                tollGates.AddIfMissing(tollGate);

            foreach (RouteRecord route in RouteSeeds)
                routes.AddIfMissing(route);

            foreach (RoadClassRecord roadClass in RoadClassSeeds)
                roadClasses.AddIfMissing(roadClass);

            foreach (PassengerArchetypeRecord passenger in PassengerArchetypeSeeds)
                passengers.AddIfMissing(passenger);

            foreach (PassengerSpawnRecord spawn in PassengerSpawnSeeds)
                passengerSpawns.AddIfMissing(spawn);

            foreach (ConductorAnnouncementRecord announcement in AnnouncementSeeds)
                conductorAnnouncements.AddIfMissing(announcement);

            PopulateNavigationGraph(graph, junctions, routes, settlements);

            manifest.SetCatalogs(
                districts, settlements, villages, busStands, busStops, tollGates,
                roadHazards, servicePois, routes, graph, junctions, roadClasses,
                passengers, passengerSpawns, conductorAnnouncements);

            EditorUtility.SetDirty(districts);
            EditorUtility.SetDirty(manifest);
            EditorUtility.SetDirty(settlements);
            EditorUtility.SetDirty(villages);
            EditorUtility.SetDirty(busStands);
            EditorUtility.SetDirty(busStops);
            EditorUtility.SetDirty(tollGates);
            EditorUtility.SetDirty(roadHazards);
            EditorUtility.SetDirty(servicePois);
            EditorUtility.SetDirty(routes);
            EditorUtility.SetDirty(graph);
            EditorUtility.SetDirty(junctions);
            EditorUtility.SetDirty(roadClasses);
            EditorUtility.SetDirty(passengers);
            EditorUtility.SetDirty(passengerSpawns);
            EditorUtility.SetDirty(conductorAnnouncements);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (ValidateCatalogFoundationData())
                Debug.Log("Created the Tamil Nadu world-data catalog foundation at " + Root +
                          ". World, route, navigation, passenger, stop-interaction, ticket, and announcement starter data is populated; verify geographic content before gameplay use.");
        }

        [MenuItem("Tamil Nadu Bus Simulator/World Data/Validate Catalog Foundation")]
        public static void ValidateCatalogFoundation()
        {
            ValidateCatalogFoundationData();
        }

        private static bool ValidateCatalogFoundationData()
        {
            DistrictCatalog districts = AssetDatabase.LoadAssetAtPath<DistrictCatalog>(
                DistrictCatalogPath);
            WorldCatalogManifest manifest = AssetDatabase.LoadAssetAtPath<WorldCatalogManifest>(
                ManifestPath);

            var errors = new List<string>();
            if (districts == null)
                errors.Add("DistrictCatalog asset is missing.");
            else
            {
                if (districts.Districts.Count != ExpectedDistrictCount)
                    errors.Add("Expected exactly 38 district records; found " +
                               districts.Districts.Count + ".");

                IEnumerable<string> ids = districts.Districts
                    .Where(record => record != null)
                    .Select(record => record.id);
                if (ids.Any(string.IsNullOrWhiteSpace))
                    errors.Add("Every district must have a stable ID.");
                if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Count())
                    errors.Add("District IDs must be unique.");
            }

            if (manifest == null)
                errors.Add("WorldCatalogManifest asset is missing.");
            else if (manifest.Districts == null || manifest.Settlements == null ||
                     manifest.Villages == null || manifest.BusStands == null ||
                     manifest.BusStops == null || manifest.TollGates == null ||
                     manifest.RoadHazards == null || manifest.ServicePois == null ||
                     manifest.Routes == null || manifest.NavigationGraph == null ||
                     manifest.Junctions == null || manifest.RoadClasses == null ||
                     manifest.Passengers == null || manifest.PassengerSpawns == null ||
                     manifest.ConductorAnnouncements == null)
                errors.Add("WorldCatalogManifest must reference every catalog asset.");
            else
            {
                var districtIds = new HashSet<string>(
                    manifest.Districts.Districts
                        .Where(record => record != null)
                        .Select(record => record.id),
                    StringComparer.Ordinal);
                var settlementIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (SettlementRecord settlement in manifest.Settlements.Settlements)
                {
                    if (settlement == null || string.IsNullOrWhiteSpace(settlement.id))
                    {
                        errors.Add("Settlement records must have stable IDs.");
                        continue;
                    }

                    if (!settlementIds.Add(settlement.id))
                        errors.Add("Duplicate settlement ID: " + settlement.id);
                    if (!districtIds.Contains(settlement.districtId))
                        errors.Add("Settlement references unknown district: " + settlement.id);
                    if (settlement.hasLocation && !settlement.location.IsValid)
                        errors.Add("Settlement has invalid coordinates: " + settlement.id);
                }

                foreach (BusStandRecord busStand in manifest.BusStands.BusStands)
                {
                    if (busStand == null || string.IsNullOrWhiteSpace(busStand.id))
                    {
                        errors.Add("Bus stand records must have stable IDs.");
                        continue;
                    }
                    if (!districtIds.Contains(busStand.districtId))
                        errors.Add("Bus stand references unknown district: " + busStand.id);
                    if (!settlementIds.Contains(busStand.settlementId))
                        errors.Add("Bus stand references unknown settlement: " + busStand.id);
                    if (busStand.hasLocation && !busStand.location.IsValid)
                        errors.Add("Bus stand has invalid coordinates: " + busStand.id);
                }

                foreach (BusStopRecord busStop in manifest.BusStops.BusStops)
                {
                    if (busStop == null || string.IsNullOrWhiteSpace(busStop.id))
                    {
                        errors.Add("Bus stop records must have stable IDs.");
                        continue;
                    }
                    if (!districtIds.Contains(busStop.districtId))
                        errors.Add("Bus stop references unknown district: " + busStop.id);
                    if (!settlementIds.Contains(busStop.settlementId))
                        errors.Add("Bus stop references unknown settlement: " + busStop.id);
                    if (busStop.hasLocation && !busStop.location.IsValid)
                        errors.Add("Bus stop has invalid coordinates: " + busStop.id);
                }

                var tollGateIds = new HashSet<string>(
                    manifest.TollGates.TollGates
                        .Where(record => record != null)
                        .Select(record => record.id),
                    StringComparer.Ordinal);
                foreach (TollGateRecord tollGate in manifest.TollGates.TollGates)
                {
                    if (tollGate == null || string.IsNullOrWhiteSpace(tollGate.id))
                    {
                        errors.Add("Toll gate records must have stable IDs.");
                        continue;
                    }
                    if (!districtIds.Contains(tollGate.districtId))
                        errors.Add("Toll gate references unknown district: " + tollGate.id);
                    if (tollGate.hasLocation && !tollGate.location.IsValid)
                        errors.Add("Toll gate has invalid coordinates: " + tollGate.id);
                }

                var busStandIds = new HashSet<string>(
                    manifest.BusStands.BusStands
                        .Where(record => record != null)
                        .Select(record => record.id),
                    StringComparer.Ordinal);
                var busStopIds = new HashSet<string>(
                    manifest.BusStops.BusStops
                        .Where(record => record != null)
                        .Select(record => record.id),
                    StringComparer.Ordinal);
                var routeIds = new HashSet<string>(
                    manifest.Routes.Routes
                        .Where(record => record != null)
                        .Select(record => record.id),
                    StringComparer.Ordinal);
                foreach (RouteRecord route in manifest.Routes.Routes)
                {
                    if (route == null || string.IsNullOrWhiteSpace(route.id))
                    {
                        errors.Add("Route records must have stable IDs.");
                        continue;
                    }
                    if (!settlementIds.Contains(route.originSettlementId) ||
                        !settlementIds.Contains(route.destinationSettlementId))
                        errors.Add("Route references unknown settlement: " + route.id);
                    if (route.estimatedDistanceKm <= 0f || route.estimatedTravelMinutes <= 0)
                        errors.Add("Route must have positive distance and travel time: " + route.id);
                    if (!routeIds.Contains(route.reverseRouteId))
                        errors.Add("Route has no reverse-direction record: " + route.id);
                    else
                    {
                        RouteRecord reverse = manifest.Routes.Routes
                            .FirstOrDefault(candidate => candidate != null &&
                                candidate.id == route.reverseRouteId);
                        if (reverse == null || reverse.reverseRouteId != route.id)
                            errors.Add("Route reverse-direction link is not reciprocal: " + route.id);
                    }
                    foreach (string standId in route.majorBusStandIds)
                        if (!busStandIds.Contains(standId))
                            errors.Add("Route references unknown bus stand " + standId + ": " + route.id);
                    foreach (string stopId in route.orderedBusStopIds)
                        if (!busStopIds.Contains(stopId))
                            errors.Add("Route references unknown bus stop " + stopId + ": " + route.id);
                    foreach (string tollGateId in route.tollGateIds)
                        if (!tollGateIds.Contains(tollGateId))
                            errors.Add("Route references unknown toll gate " + tollGateId + ": " + route.id);
                    foreach (string districtId in route.districtIds)
                        if (!districtIds.Contains(districtId))
                            errors.Add("Route references unknown district " + districtId + ": " + route.id);
                    if (route.navigationEdgeIds.Count == 0)
                        errors.Add("Route has no navigation edge: " + route.id);
                    foreach (string edgeId in route.navigationEdgeIds)
                        if (!manifest.NavigationGraph.Edges.Any(edge =>
                                edge != null && edge.id == edgeId))
                            errors.Add("Route references unknown navigation edge " + edgeId + ": " + route.id);
                }

                var roadClassIds = new HashSet<string>(
                    manifest.RoadClasses.RoadClasses
                        .Where(record => record != null)
                        .Select(record => record.id),
                    StringComparer.Ordinal);
                foreach (RoadClassRecord roadClass in manifest.RoadClasses.RoadClasses)
                {
                    if (roadClass == null || string.IsNullOrWhiteSpace(roadClass.id))
                    {
                        errors.Add("Road class records must have stable IDs.");
                        continue;
                    }
                    if (roadClass.planningSpeedKph <= 0f)
                        errors.Add("Road class must have a positive planning speed: " + roadClass.id);
                }

                var navigationNodeIds = new HashSet<string>(
                    manifest.NavigationGraph.Nodes
                        .Where(node => node != null)
                        .Select(node => node.id),
                    StringComparer.Ordinal);
                var navigationEdgeIds = new HashSet<string>(
                    manifest.NavigationGraph.Edges
                        .Where(edge => edge != null)
                        .Select(edge => edge.id),
                    StringComparer.Ordinal);
                foreach (NavigationNodeRecord node in manifest.NavigationGraph.Nodes)
                {
                    if (node == null || string.IsNullOrWhiteSpace(node.id))
                    {
                        errors.Add("Navigation nodes must have stable IDs.");
                        continue;
                    }
                    if (!districtIds.Contains(node.districtId))
                        errors.Add("Navigation node references unknown district: " + node.id);
                    if (node.hasLocation && !node.location.IsValid)
                        errors.Add("Navigation node has invalid coordinates: " + node.id);
                    foreach (string edgeId in node.connectedEdgeIds)
                        if (!navigationEdgeIds.Contains(edgeId))
                            errors.Add("Navigation node references unknown edge " + edgeId + ": " + node.id);
                }

                foreach (NavigationEdgeRecord edge in manifest.NavigationGraph.Edges)
                {
                    if (edge == null || string.IsNullOrWhiteSpace(edge.id))
                    {
                        errors.Add("Navigation edges must have stable IDs.");
                        continue;
                    }
                    if (!navigationNodeIds.Contains(edge.fromNodeId) ||
                        !navigationNodeIds.Contains(edge.toNodeId))
                        errors.Add("Navigation edge references an unknown node: " + edge.id);
                    if (edge.lengthMeters <= 0f || edge.planningSpeedKph <= 0f)
                        errors.Add("Navigation edge must have positive length and planning speed: " + edge.id);
                    if (edge.hasGeometry &&
                        (edge.geometry.Count < 2 || edge.geometry.Exists(point => !point.IsValid)))
                        errors.Add("Navigation edge geometry is incomplete or invalid: " + edge.id);
                    foreach (string stopId in edge.orderedBusStopIds)
                        if (!busStopIds.Contains(stopId))
                            errors.Add("Navigation edge references unknown bus stop " + stopId + ": " + edge.id);
                    foreach (string tollGateId in edge.tollGateIds)
                        if (!tollGateIds.Contains(tollGateId))
                            errors.Add("Navigation edge references unknown toll gate " + tollGateId + ": " + edge.id);
                    if (string.IsNullOrWhiteSpace(edge.roadClass.ToString()) ||
                        !roadClassIds.Contains(RoadClassId(edge.roadClass)))
                        errors.Add("Navigation edge has no road-class definition: " + edge.id);
                }

                foreach (JunctionRecord junction in manifest.Junctions.Junctions)
                {
                    if (junction == null || string.IsNullOrWhiteSpace(junction.id))
                    {
                        errors.Add("Junction records must have stable IDs.");
                        continue;
                    }
                    if (!districtIds.Contains(junction.districtId))
                        errors.Add("Junction references unknown district: " + junction.id);
                    if (!navigationNodeIds.Contains(junction.navigationNodeId))
                        errors.Add("Junction references unknown navigation node: " + junction.id);
                    if (junction.hasLocation && !junction.location.IsValid)
                        errors.Add("Junction has invalid coordinates: " + junction.id);
                    foreach (string edgeId in junction.connectedRoadIds)
                        if (!navigationEdgeIds.Contains(edgeId))
                            errors.Add("Junction references unknown edge " + edgeId + ": " + junction.id);
                }

                var passengerTypes = new HashSet<PassengerType>();
                var passengerArchetypeIds = new HashSet<string>(StringComparer.Ordinal);
                var passengerLuggageLimits = new Dictionary<PassengerType, int>();
                foreach (PassengerArchetypeRecord passenger in manifest.Passengers.Archetypes)
                {
                    if (passenger == null || string.IsNullOrWhiteSpace(passenger.id))
                    {
                        errors.Add("Passenger archetypes must have stable IDs.");
                        continue;
                    }
                    if (!passengerArchetypeIds.Add(passenger.id))
                        errors.Add("Duplicate passenger archetype ID: " + passenger.id);
                    if (!passengerTypes.Add(passenger.type))
                        errors.Add("Duplicate passenger archetype type: " + passenger.type);
                    if (passenger.maximumLuggagePieces < 0)
                        errors.Add("Passenger archetype has an invalid luggage limit: " + passenger.id);
                    else
                        passengerLuggageLimits[passenger.type] = passenger.maximumLuggagePieces;
                }

                var passengerSpawnIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (PassengerSpawnRecord spawn in manifest.PassengerSpawns.SpawnRecords)
                {
                    if (spawn == null || string.IsNullOrWhiteSpace(spawn.id))
                    {
                        errors.Add("Passenger spawn records must have stable IDs.");
                        continue;
                    }
                    if (!passengerSpawnIds.Add(spawn.id))
                        errors.Add("Duplicate passenger spawn ID: " + spawn.id);
                    if (!passengerTypes.Contains(spawn.passengerType))
                        errors.Add("Passenger spawn references an unknown archetype: " + spawn.id);
                    if (!busStopIds.Contains(spawn.originStopId) ||
                        !busStopIds.Contains(spawn.destinationStopId))
                        errors.Add("Passenger spawn references an unknown bus stop: " + spawn.id);
                    if (!routeIds.Contains(spawn.routeId))
                        errors.Add("Passenger spawn references an unknown route: " + spawn.id);
                    if (spawn.quantity < 0 || spawn.luggagePieces < 0)
                        errors.Add("Passenger spawn values cannot be negative: " + spawn.id);
                    int luggageLimit;
                    if (passengerLuggageLimits.TryGetValue(spawn.passengerType, out luggageLimit) &&
                        spawn.luggagePieces > luggageLimit)
                        errors.Add("Passenger spawn exceeds its archetype luggage limit: " + spawn.id);

                    RouteRecord route = manifest.Routes.Routes.FirstOrDefault(candidate =>
                        candidate != null && candidate.id == spawn.routeId);
                    if (route != null)
                    {
                        int originIndex = route.orderedBusStopIds.IndexOf(spawn.originStopId);
                        int destinationIndex = route.orderedBusStopIds.IndexOf(spawn.destinationStopId);
                        if (originIndex < 0 || destinationIndex <= originIndex)
                            errors.Add("Passenger spawn stops are not in route order: " + spawn.id);
                    }
                }

                var announcementIds = new HashSet<string>(StringComparer.Ordinal);
                var announcementKinds = new HashSet<ConductorAnnouncementKind>();
                foreach (ConductorAnnouncementRecord announcement in
                         manifest.ConductorAnnouncements.Announcements)
                {
                    if (announcement == null || string.IsNullOrWhiteSpace(announcement.id) ||
                        string.IsNullOrWhiteSpace(announcement.tamilTemplate) ||
                        string.IsNullOrWhiteSpace(announcement.englishTemplate))
                    {
                        errors.Add("Conductor announcements require IDs and Tamil/English text.");
                        continue;
                    }
                    if (!announcementIds.Add(announcement.id))
                        errors.Add("Duplicate conductor announcement ID: " + announcement.id);
                    if (!announcementKinds.Add(announcement.kind))
                        errors.Add("Duplicate conductor announcement kind: " + announcement.kind);
                    if ((announcement.kind == ConductorAnnouncementKind.NextStop ||
                         announcement.kind == ConductorAnnouncementKind.PassengerDrop ||
                         announcement.kind == ConductorAnnouncementKind.DestinationAnnouncement ||
                         announcement.kind == ConductorAnnouncementKind.CurrentStop) &&
                        (!announcement.tamilTemplate.Contains("{stop}") ||
                         !announcement.englishTemplate.Contains("{stop}")))
                        errors.Add("Stop announcements must include the {stop} placeholder: " +
                                   announcement.id);
                }
            }

            if (errors.Count > 0)
            {
                Debug.LogError("World-data validation failed:\n- " + string.Join("\n- ", errors));
                return false;
            }

            Debug.Log("World-data validation passed: 38 districts, " +
                      manifest.Settlements.Settlements.Count + " settlements, " +
                      manifest.BusStands.BusStands.Count + " bus stands, and " +
                      manifest.BusStops.BusStops.Count + " bus stops; " +
                      manifest.TollGates.TollGates.Count + " toll gates and " +
                      manifest.Routes.Routes.Count + " directed routes, " +
                      manifest.NavigationGraph.Nodes.Count + " navigation nodes, " +
                      manifest.NavigationGraph.Edges.Count + " navigation edges, " +
                      manifest.Junctions.Junctions.Count + " junctions, and " +
                      manifest.RoadClasses.RoadClasses.Count + " road classes; " +
                      manifest.Passengers.Archetypes.Count + " passenger archetypes, " +
                      manifest.PassengerSpawns.SpawnRecords.Count + " passenger spawn profiles, and " +
                      manifest.ConductorAnnouncements.Announcements.Count + " announcements.");
            return true;
        }

        private static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string path = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, folderName);
        }

        private static SettlementRecord Settlement(
            string id, string name, string districtId, SettlementKind kind)
        {
            return new SettlementRecord
            {
                id = id,
                displayName = name,
                districtId = districtId,
                kind = kind,
                hasLocation = false,
                contentStatus = WorldContentStatus.NeedsVerification,
                provenance = new WorldDataProvenance
                {
                    sourceName = "Starter settlement index; verify against licensed authoritative data"
                }
            };
        }

        private static BusStandRecord BusStand(
            string id, string name, string districtId, string settlementId,
            double latitude = 0d, double longitude = 0d, string sourceUrl = null)
        {
            bool hasLocation = !string.IsNullOrWhiteSpace(sourceUrl);
            return new BusStandRecord
            {
                id = id,
                displayName = name,
                districtId = districtId,
                settlementId = settlementId,
                hasLocation = hasLocation,
                location = hasLocation ? new GeoPoint(latitude, longitude) : new GeoPoint(),
                addressablesKey = "world/bus-stands/" + id,
                contentStatus = WorldContentStatus.NeedsVerification,
                provenance = hasLocation
                    ? OpenStreetMapProvenance(sourceUrl)
                    : new WorldDataProvenance
                    {
                        sourceName = "Starter bus stand index; location pending verification"
                    }
            };
        }

        private static BusStopRecord BusStop(
            string id, string name, string districtId, string settlementId)
        {
            return new BusStopRecord
            {
                id = id,
                displayName = name,
                districtId = districtId,
                settlementId = settlementId,
                hasLocation = false,
                addressablesKey = "world/bus-stops/" + id,
                contentStatus = WorldContentStatus.NeedsVerification,
                provenance = new WorldDataProvenance
                {
                    sourceName = "Starter stop index; road attachment and location pending verification"
                }
            };
        }

        private static WorldDataProvenance OpenStreetMapProvenance(string sourceUrl)
        {
            return new WorldDataProvenance
            {
                sourceName = "OpenStreetMap",
                sourceUrl = sourceUrl,
                license = "Open Database License (ODbL) 1.0",
                attribution = "© OpenStreetMap contributors",
                verifiedAtUtc = "2026-12-12"
            };
        }

        private static RoadClassRecord RoadClassDefinition(
            string id, string displayName, RoadClass roadClass, float planningSpeedKph)
        {
            return new RoadClassRecord
            {
                id = id,
                displayName = displayName,
                roadClass = roadClass,
                planningSpeedKph = planningSpeedKph,
                addressablesKey = "world/road-classes/" + id,
                contentStatus = WorldContentStatus.NeedsVerification,
                provenance = new WorldDataProvenance
                {
                    sourceName = "Prototype planning speed; not a legal speed limit"
                }
            };
        }

        private static void PopulateNavigationGraph(
            NavigationGraphCatalog graph,
            JunctionCatalog junctionCatalog,
            RouteCatalog routeCatalog,
            SettlementCatalog settlementCatalog)
        {
            var nodes = new Dictionary<string, NavigationNodeRecord>(StringComparer.Ordinal);
            var connectedEdges = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var junctionIdBySettlement = new Dictionary<string, string>(StringComparer.Ordinal);

            for (int i = 0; i < JunctionSeeds.GetLength(0); i++)
            {
                string settlementId = JunctionSeeds[i, 0];
                string junctionId = "junction-" + settlementId + "-route-hub";
                junctionIdBySettlement.Add(settlementId, junctionId);
            }

            foreach (RouteRecord route in routeCatalog.Routes)
            {
                if (route == null)
                    continue;

                SettlementRecord origin = settlementCatalog.Settlements.FirstOrDefault(
                    settlement => settlement != null && settlement.id == route.originSettlementId);
                SettlementRecord destination = settlementCatalog.Settlements.FirstOrDefault(
                    settlement => settlement != null && settlement.id == route.destinationSettlementId);
                if (origin == null || destination == null)
                    continue;

                string fromNodeId = "node-settlement-" + origin.id;
                string toNodeId = "node-settlement-" + destination.id;
                EnsureNavigationNode(
                    nodes, connectedEdges, origin, fromNodeId, junctionIdBySettlement);
                EnsureNavigationNode(
                    nodes, connectedEdges, destination, toNodeId, junctionIdBySettlement);

                RoadClass roadClass = GetRouteRoadClass(route);
                RoadClassRecord classRecord = RoadClassSeeds.First(
                    record => record.roadClass == roadClass);
                string edgeId = "edge-" + route.id;
                var edge = new NavigationEdgeRecord
                {
                    id = edgeId,
                    routeId = route.id,
                    fromNodeId = fromNodeId,
                    toNodeId = toNodeId,
                    roadClass = roadClass,
                    lengthMeters = route.estimatedDistanceKm * 1000f,
                    planningSpeedKph = classRecord.planningSpeedKph,
                    hasGeometry = false,
                    orderedBusStopIds = new List<string>(route.orderedBusStopIds),
                    tollGateIds = new List<string>(route.tollGateIds),
                    addressablesKey = "world/navigation/edges/" + route.id,
                    contentStatus = WorldContentStatus.NeedsVerification,
                    provenance = new WorldDataProvenance
                    {
                        sourceName = "Schematic route-derived edge; licensed road geometry pending"
                    }
                };
                graph.AddOrReplaceEdge(edge);
                if (route.navigationEdgeIds == null)
                    route.navigationEdgeIds = new List<string>();
                AddUnique(route.navigationEdgeIds, edgeId);
                connectedEdges[fromNodeId].Add(edgeId);
            }

            foreach (KeyValuePair<string, NavigationNodeRecord> item in nodes)
            {
                item.Value.connectedEdgeIds = connectedEdges[item.Key].ToArray();
                graph.AddOrReplaceNode(item.Value);
            }

            for (int i = 0; i < JunctionSeeds.GetLength(0); i++)
            {
                string settlementId = JunctionSeeds[i, 0];
                string junctionId = junctionIdBySettlement[settlementId];
                SettlementRecord settlement = settlementCatalog.Settlements.FirstOrDefault(
                    record => record != null && record.id == settlementId);
                if (settlement == null)
                    continue;

                string nodeId = "node-settlement-" + settlementId;
                var junction = new JunctionRecord
                {
                    id = junctionId,
                    displayName = JunctionSeeds[i, 1],
                    districtId = settlement.districtId,
                    navigationNodeId = nodeId,
                    hasLocation = settlement.hasLocation,
                    location = settlement.location,
                    addressablesKey = "world/navigation/junctions/" + junctionId,
                    contentStatus = WorldContentStatus.NeedsVerification,
                    provenance = new WorldDataProvenance
                    {
                        sourceName = "Schematic route hub; physical junction geometry pending verification"
                    }
                };
                junction.connectedRoadIds = graph.Edges
                    .Where(edge => edge != null &&
                                   (edge.fromNodeId == nodeId || edge.toNodeId == nodeId))
                    .Select(edge => edge.id)
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                junctionCatalog.AddOrReplace(junction);
            }

            foreach (KeyValuePair<string, string> junction in junctionIdBySettlement)
            {
                string nodeId = "node-settlement-" + junction.Key;
                NavigationNodeRecord node;
                if (nodes.TryGetValue(nodeId, out node))
                    node.junctionId = junction.Value;
            }
        }

        private static void EnsureNavigationNode(
            IDictionary<string, NavigationNodeRecord> nodes,
            IDictionary<string, HashSet<string>> connectedEdges,
            SettlementRecord settlement,
            string nodeId,
            IDictionary<string, string> junctionIdBySettlement)
        {
            if (nodes.ContainsKey(nodeId))
                return;

            string junctionId;
            junctionIdBySettlement.TryGetValue(settlement.id, out junctionId);
            nodes.Add(nodeId, new NavigationNodeRecord
            {
                id = nodeId,
                districtId = settlement.districtId,
                settlementId = settlement.id,
                junctionId = junctionId,
                hasLocation = settlement.hasLocation,
                location = settlement.location,
                connectedEdgeIds = new string[0]
            });
            connectedEdges.Add(nodeId, new HashSet<string>(StringComparer.Ordinal));
        }

        private static RoadClass GetRouteRoadClass(RouteRecord route)
        {
            if (route.id.IndexOf("coimbatore-ooty", StringComparison.Ordinal) >= 0 ||
                route.id.IndexOf("ooty-coimbatore", StringComparison.Ordinal) >= 0)
                return RoadClass.GhatRoad;
            if (route.id.IndexOf("ramanathapuram-madurai", StringComparison.Ordinal) >= 0 ||
                route.id.IndexOf("madurai-ramanathapuram", StringComparison.Ordinal) >= 0)
                return RoadClass.StateHighway;
            return RoadClass.NationalHighway;
        }

        private static string RoadClassId(RoadClass roadClass)
        {
            switch (roadClass)
            {
                case RoadClass.NationalHighway:
                    return "national-highway";
                case RoadClass.StateHighway:
                    return "state-highway";
                case RoadClass.CityRoad:
                case RoadClass.UrbanRoad:
                    return "city-road";
                case RoadClass.VillageRoad:
                    return "village-road";
                case RoadClass.GhatRoad:
                    return "ghat-road";
                case RoadClass.Bypass:
                    return "bypass";
                default:
                    return null;
            }
        }

        private static void AddUnique(List<string> values, string value)
        {
            if (!values.Contains(value))
                values.Add(value);
        }

        private static PassengerArchetypeRecord PassengerArchetype(
            string id, PassengerType type, string displayName, int maximumLuggagePieces)
        {
            return new PassengerArchetypeRecord
            {
                id = id,
                type = type,
                displayName = displayName,
                maximumLuggagePieces = maximumLuggagePieces,
                addressablesKey = "world/passengers/" + id
            };
        }

        private static PassengerSpawnRecord PassengerSpawn(
            string id,
            string routeId,
            string originStopId,
            string destinationStopId,
            PassengerType passengerType,
            int quantity,
            int luggagePieces)
        {
            return new PassengerSpawnRecord
            {
                id = id,
                routeId = routeId,
                originStopId = originStopId,
                destinationStopId = destinationStopId,
                passengerType = passengerType,
                quantity = quantity,
                luggagePieces = luggagePieces
            };
        }

        private static ConductorAnnouncementRecord Announcement(
            string id,
            ConductorAnnouncementKind kind,
            string tamilTemplate,
            string englishTemplate)
        {
            return new ConductorAnnouncementRecord
            {
                id = id,
                kind = kind,
                tamilTemplate = tamilTemplate,
                englishTemplate = englishTemplate
            };
        }

        private static TollGateRecord TollGate(string id, string name, string districtId)
        {
            return new TollGateRecord
            {
                id = id,
                displayName = name,
                districtId = districtId,
                hasLocation = false,
                addressablesKey = "world/toll-gates/" + id,
                contentStatus = WorldContentStatus.NeedsVerification,
                provenance = new WorldDataProvenance
                {
                    sourceName = "Starter route toll reference; confirm against current official toll information"
                }
            };
        }

        private static RouteRecord[] CreateRouteSeeds()
        {
            var routes = new List<RouteRecord>();
            routes.AddRange(RoutePair(
                "chennai-coimbatore", "Chennai - Coimbatore",
                "chennai", "coimbatore", 505f, 600,
                "chennai-cmbt", "coimbatore-gandhipuram",
                new[] { "chennai", "viluppuram", "salem", "erode", "tiruppur", "coimbatore" },
                new[] { "stop-villupuram", "stop-salem", "stop-erode", "stop-perundurai", "stop-avinashi" },
                new[] { "paranur", "sengurichi", "vaiguntham", "kaniyur" }));
            routes.AddRange(RoutePair(
                "chennai-madurai", "Chennai - Madurai",
                "chennai", "madurai", 460f, 540,
                "chennai-cmbt", "madurai-mattuthavani",
                new[] { "chennai", "viluppuram", "kallakurichi", "perambalur", "tiruchirappalli", "dindigul", "madurai" },
                new[] { "stop-villupuram", "stop-ulundurpet", "stop-perambalur", "stop-dindigul" },
                new[] { "paranur", "vikravandi", "sengurichi", "veppur", "samayapuram", "kappalur" }));
            routes.AddRange(RoutePair(
                "chennai-salem", "Chennai - Salem",
                "chennai", "salem", 345f, 420,
                "chennai-cmbt", "salem-new",
                new[] { "chennai", "viluppuram", "kallakurichi", "salem" },
                new[] { "stop-villupuram", "stop-ulundurpet", "stop-attur" },
                new[] { "paranur", "sengurichi", "vaiguntham" }));
            routes.AddRange(RoutePair(
                "chennai-trichy", "Chennai - Tiruchirappalli",
                "chennai", "tiruchirappalli", 330f, 390,
                "chennai-cmbt", "tiruchirappalli-central",
                new[] { "chennai", "viluppuram", "kallakurichi", "perambalur", "tiruchirappalli" },
                new[] { "stop-villupuram", "stop-ulundurpet", "stop-perambalur" },
                new[] { "paranur", "vikravandi", "sengurichi", "veppur", "samayapuram" }));
            routes.AddRange(RoutePair(
                "coimbatore-erode", "Coimbatore - Erode",
                "coimbatore", "erode", 100f, 150,
                "coimbatore-gandhipuram", "erode-central",
                new[] { "coimbatore", "tiruppur", "erode" },
                new[] { "stop-avinashi", "stop-perundurai" },
                new[] { "kaniyur" }));
            routes.AddRange(RoutePair(
                "coimbatore-tiruppur", "Coimbatore - Tiruppur",
                "coimbatore", "tiruppur", 55f, 90,
                "coimbatore-gandhipuram", "tiruppur-central",
                new[] { "coimbatore", "tiruppur" },
                new[] { "stop-avinashi" },
                new string[0]));
            routes.AddRange(RoutePair(
                "coimbatore-ooty", "Coimbatore - Ooty",
                "coimbatore", "ooty", 85f, 210,
                "coimbatore-gandhipuram", "nilgiris-ooty",
                new[] { "coimbatore", "nilgiris" },
                new[] { "stop-mettupalayam", "stop-coonoor" },
                new string[0]));
            routes.AddRange(RoutePair(
                "madurai-tirunelveli", "Madurai - Tirunelveli",
                "madurai", "tirunelveli", 160f, 210,
                "madurai-mattuthavani", "tirunelveli-new",
                new[] { "madurai", "thoothukudi", "tirunelveli" },
                new[] { "stop-kovilpatti" },
                new[] { "kappalur" }));
            routes.AddRange(RoutePair(
                "ramanathapuram-madurai", "Ramanathapuram - Madurai",
                "ramanathapuram", "madurai", 115f, 165,
                "ramanathapuram-central", "madurai-mattuthavani",
                new[] { "ramanathapuram", "madurai" },
                new[] { "stop-paramakudi" },
                new string[0]));
            routes.AddRange(RoutePair(
                "thoothukudi-tirunelveli", "Thoothukudi - Tirunelveli",
                "thoothukudi", "tirunelveli", 55f, 90,
                "thoothukudi-new", "tirunelveli-new",
                new[] { "thoothukudi", "tirunelveli" },
                new[] { "stop-srivaikuntam" },
                new string[0]));
            return routes.ToArray();
        }

        private static RouteRecord[] RoutePair(
            string forwardId,
            string displayName,
            string originId,
            string destinationId,
            float distanceKm,
            int travelMinutes,
            string originBusStandId,
            string destinationBusStandId,
            string[] districtIds,
            string[] stopIds,
            string[] tollGateIds)
        {
            string reverseId = destinationId + "-" + originId;
            string reverseName = displayName.Substring(displayName.IndexOf(" - ", StringComparison.Ordinal) + 3) +
                                 " - " + displayName.Substring(0, displayName.IndexOf(" - ", StringComparison.Ordinal));
            return new[]
            {
                CreateRoute(
                    forwardId, reverseId, displayName, originId, destinationId, distanceKm,
                    travelMinutes, originBusStandId, destinationBusStandId,
                    districtIds, stopIds, tollGateIds),
                CreateRoute(
                    reverseId, forwardId, reverseName, destinationId, originId, distanceKm,
                    travelMinutes, destinationBusStandId, originBusStandId,
                    districtIds.Reverse().ToArray(), stopIds.Reverse().ToArray(),
                    tollGateIds.Reverse().ToArray())
            };
        }

        private static RouteRecord CreateRoute(
            string id,
            string reverseId,
            string name,
            string originId,
            string destinationId,
            float distanceKm,
            int travelMinutes,
            string originBusStandId,
            string destinationBusStandId,
            string[] districtIds,
            string[] stopIds,
            string[] tollGateIds)
        {
            var route = new RouteRecord
            {
                id = id,
                reverseRouteId = reverseId,
                displayName = name,
                originSettlementId = originId,
                destinationSettlementId = destinationId,
                districtIds = new List<string>(districtIds),
                majorBusStandIds = new List<string>
                {
                    originBusStandId,
                    destinationBusStandId
                },
                orderedBusStopIds = new List<string>(stopIds),
                tollGateIds = new List<string>(tollGateIds),
                estimatedDistanceKm = distanceKm,
                estimatedTravelMinutes = travelMinutes,
                requiredPackageIds = districtIds
                    .Distinct(StringComparer.Ordinal)
                    .Select(districtId => "tn-district-" + districtId)
                    .ToList(),
                contentStatus = WorldContentStatus.NeedsVerification,
                provenance = new WorldDataProvenance
                {
                    sourceName = "Prototype corridor estimate; verify against licensed routable road data"
                }
            };
            return route;
        }
    }
}
