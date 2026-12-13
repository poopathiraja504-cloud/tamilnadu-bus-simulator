using System;
using System.Collections.Generic;

namespace TamilNaduBusSimulator.WorldData
{
    public enum WorldContentStatus
    {
        MetadataOnly,
        NeedsVerification,
        Verified,
        Deprecated
    }

    public enum SettlementKind
    {
        City,
        Town,
        Village
    }

    public enum RoadClass
    {
        NationalHighway,
        StateHighway,
        MajorDistrictRoad,
        OtherDistrictRoad,
        UrbanRoad,
        CityRoad,
        VillageRoad,
        GhatRoad,
        Bypass
    }

    public enum RoadHazardKind
    {
        SpeedBreaker,
        RailwayCrossing
    }

    public enum ServicePoiKind
    {
        PetrolBunk,
        TeaShop,
        Hotel
    }

    [Serializable]
    public struct GeoPoint
    {
        public double latitude;
        public double longitude;

        public GeoPoint(double latitude, double longitude)
        {
            this.latitude = latitude;
            this.longitude = longitude;
        }

        public bool IsValid
        {
            get
            {
                return latitude >= -90d && latitude <= 90d &&
                       longitude >= -180d && longitude <= 180d;
            }
        }
    }

    [Serializable]
    public sealed class WorldDataProvenance
    {
        public string sourceName;
        public string sourceUrl;
        public string license;
        public string attribution;
        public string verifiedAtUtc;
    }

    [Serializable]
    public sealed class DistrictRecord
    {
        public string id;
        public string displayName;
        public string tamilName;
        public string addressablesKey;
        public string[] neighboringDistrictIds = new string[0];
        public WorldContentStatus contentStatus = WorldContentStatus.MetadataOnly;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class SettlementRecord
    {
        public string id;
        public string displayName;
        public string tamilName;
        public SettlementKind kind;
        public string districtId;
        public bool hasLocation;
        public GeoPoint location;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class BusStandRecord
    {
        public string id;
        public string displayName;
        public string districtId;
        public string settlementId;
        public bool hasLocation;
        public GeoPoint location;
        public int platformCount;
        public List<string> servedRouteIds = new List<string>();
        public string addressablesKey;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class BusStopRecord
    {
        public string id;
        public string displayName;
        public string districtId;
        public string settlementId;
        public string roadEdgeId;
        public bool hasLocation;
        public GeoPoint location;
        public bool privateOperator;
        public List<string> servedRouteIds = new List<string>();
        public string addressablesKey;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class TollGateRecord
    {
        public string id;
        public string displayName;
        public string districtId;
        public string roadEdgeId;
        public bool hasLocation;
        public GeoPoint location;
        public string addressablesKey;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class RoadHazardRecord
    {
        public string id;
        public RoadHazardKind kind;
        public string districtId;
        public string roadEdgeId;
        public bool hasLocation;
        public GeoPoint location;
        public float approachDistanceMeters;
        public string addressablesKey;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class ServicePoiRecord
    {
        public string id;
        public ServicePoiKind kind;
        public string displayName;
        public string districtId;
        public string settlementId;
        public string roadEdgeId;
        public bool hasLocation;
        public GeoPoint location;
        public string addressablesKey;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class RouteRecord
    {
        public string id;
        public string reverseRouteId;
        public string displayName;
        public string originSettlementId;
        public string destinationSettlementId;
        public List<string> districtIds = new List<string>();
        public List<string> majorBusStandIds = new List<string>();
        public List<string> orderedBusStopIds = new List<string>();
        public List<string> tollGateIds = new List<string>();
        public List<string> navigationEdgeIds = new List<string>();
        public float estimatedDistanceKm;
        public int estimatedTravelMinutes;
        public List<string> requiredPackageIds = new List<string>();
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class NavigationNodeRecord
    {
        public string id;
        public string districtId;
        public string settlementId;
        public string junctionId;
        public bool hasLocation;
        public GeoPoint location;
        public string[] connectedEdgeIds = new string[0];
    }

    [Serializable]
    public sealed class NavigationEdgeRecord
    {
        public string id;
        public string routeId;
        public string fromNodeId;
        public string toNodeId;
        public RoadClass roadClass;
        public float lengthMeters;
        public float planningSpeedKph;
        public bool hasGeometry;
        public List<GeoPoint> geometry = new List<GeoPoint>();
        public List<string> orderedBusStopIds = new List<string>();
        public List<string> tollGateIds = new List<string>();
        public string addressablesKey;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class JunctionRecord
    {
        public string id;
        public string displayName;
        public string districtId;
        public string navigationNodeId;
        public bool hasLocation;
        public GeoPoint location;
        public List<string> connectedRoadIds = new List<string>();
        public string addressablesKey;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class RoadClassRecord
    {
        public string id;
        public string displayName;
        public RoadClass roadClass;
        public float planningSpeedKph;
        public string addressablesKey;
        public WorldContentStatus contentStatus = WorldContentStatus.NeedsVerification;
        public WorldDataProvenance provenance = new WorldDataProvenance();
    }

    [Serializable]
    public sealed class WorldPackageRecord
    {
        public string id;
        public string addressablesKey;
        public string minimumGameVersion;
        public string contentHash;
        public long compressedSizeBytes;
        public List<string> districtIds = new List<string>();
        public List<string> dependencyPackageIds = new List<string>();
        public WorldContentStatus contentStatus = WorldContentStatus.MetadataOnly;
    }
}
