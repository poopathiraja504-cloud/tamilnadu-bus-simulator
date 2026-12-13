using System.Collections.Generic;
using TamilNaduBusSimulator.Domain;
using TamilNaduBusSimulator.Traffic;
using TamilNaduBusSimulator.WorldData;
using UnityEditor;
using UnityEngine;

namespace TamilNaduBusSimulator.Editor
{
    public static class ReleaseAssetIntegrationBuilder
    {
        private const string ManifestPath =
            "Assets/WorldData/Release/ProductionAssetManifest.asset";
        private const string LaneCatalogPath =
            "Assets/WorldData/Release/TrafficLaneGraphCatalog.asset";

        [MenuItem("Tamil Nadu Bus Simulator/Release/Build Asset Integration Foundation")]
        public static void Build()
        {
            EnsureFolder("Assets/WorldData", "Release");
            ProductionAssetManifest manifest = EnsureManifest();
            TrafficLaneGraphCatalog lanes = EnsureLaneCatalog();

            foreach (ProductionAssetRequirement requirement in CreateRequirements())
                manifest.AddIfMissing(requirement);
            foreach (TrafficLaneGraphRecord record in CreateLaneRecords())
                lanes.AddIfMissing(record);

            EditorUtility.SetDirty(manifest);
            EditorUtility.SetDirty(lanes);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Asset integration foundation created with " +
                manifest.Requirements.Count +
                " production requirements and " +
                lanes.Records.Count +
                " priority lane graph requirements. No placeholder assets were generated.");
        }

        private static ProductionAssetManifest EnsureManifest()
        {
            ProductionAssetManifest manifest =
                AssetDatabase.LoadAssetAtPath<ProductionAssetManifest>(ManifestPath);
            if (manifest == null)
            {
                manifest = ScriptableObject.CreateInstance<ProductionAssetManifest>();
                AssetDatabase.CreateAsset(manifest, ManifestPath);
            }
            return manifest;
        }

        private static TrafficLaneGraphCatalog EnsureLaneCatalog()
        {
            TrafficLaneGraphCatalog catalog =
                AssetDatabase.LoadAssetAtPath<TrafficLaneGraphCatalog>(LaneCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TrafficLaneGraphCatalog>();
                AssetDatabase.CreateAsset(catalog, LaneCatalogPath);
            }
            return catalog;
        }

        private static IEnumerable<ProductionAssetRequirement> CreateRequirements()
        {
            yield return Requirement("asset-tnstc", ProductionAssetClass.TnstcBus, null);
            yield return Requirement("asset-setc", ProductionAssetClass.SetcBus, null);
            yield return Requirement("asset-sleeper", ProductionAssetClass.SleeperBus, null);
            yield return Requirement("asset-semi-sleeper", ProductionAssetClass.SemiSleeperBus, null);
            yield return Requirement("asset-omni", ProductionAssetClass.OmniBus, null);
            yield return Requirement("asset-mini", ProductionAssetClass.MiniBus, null);
            yield return Requirement("asset-passenger-core", ProductionAssetClass.Passenger, null);
            foreach (string district in new[]
                     { "Coimbatore", "Tiruppur", "Erode", "Salem" })
            {
                yield return Requirement("asset-" + district.ToLower() +
                                         "-environment", ProductionAssetClass.City, district);
                yield return Requirement("asset-" + district.ToLower() +
                                         "-bus-stands", ProductionAssetClass.BusStand, district);
                yield return Requirement("asset-" + district.ToLower() +
                                         "-agriculture", ProductionAssetClass.PaddyField, district);
            }
            yield return Requirement("asset-service-poi", ProductionAssetClass.ServicePoint, null);
            yield return Requirement("asset-toll-gates", ProductionAssetClass.TollGate, null);
            yield return Requirement("asset-railway-crossings", ProductionAssetClass.RailwayCrossing, null);
            yield return Requirement("asset-traffic-core", ProductionAssetClass.TrafficVehicle, null);
            yield return Requirement("asset-tamil-audio", ProductionAssetClass.Audio, null);
        }

        private static ProductionAssetRequirement Requirement(
            string id,
            ProductionAssetClass assetClass,
            string districtId)
        {
            return new ProductionAssetRequirement
            {
                id = id,
                assetClass = assetClass,
                districtId = districtId,
                lodsCompleted = false,
                mobileValidated = false,
                addressablesRegistered = false
            };
        }

        private static IEnumerable<TrafficLaneGraphRecord> CreateLaneRecords()
        {
            foreach (string district in new[]
                     { "Coimbatore", "Tiruppur", "Erode", "Salem" })
            {
                foreach (BusRoute route in TamilNaduRouteCatalog.All)
                {
                    if (string.Equals(route.Origin.ToString(), district,
                            System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(route.Destination.ToString(), district,
                            System.StringComparison.OrdinalIgnoreCase))
                    {
                        yield return new TrafficLaneGraphRecord
                        {
                            id = "lane-" + district.ToLower() + "-" + route.Id,
                            districtId = district,
                            routeId = route.Id,
                            requiredWaypointCount = 2,
                            validated = false
                        };
                    }
                }
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
