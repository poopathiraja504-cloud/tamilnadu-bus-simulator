using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace TamilNaduBusSimulator.Domain
{
    public enum TamilNaduCity
    {
        Chennai,
        Coimbatore,
        Madurai,
        Trichy,
        Salem,
        Erode,
        Tirunelveli,
        Ramanathapuram,
        Thoothukudi,
        Dindigul,
        Tiruppur,
        Nilgiris,
        Kanyakumari,
        Vellore,
        Thanjavur
    }

    [Serializable]
    public sealed class BusRoute
    {
        public string Id;
        public TamilNaduCity Origin;
        public TamilNaduCity Destination;
        public float DistanceKm;

        public BusRoute(string id, TamilNaduCity origin, TamilNaduCity destination, float distanceKm)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A route ID is required.", nameof(id));
            if (distanceKm <= 0f)
                throw new ArgumentOutOfRangeException(nameof(distanceKm));

            Id = id;
            Origin = origin;
            Destination = destination;
            DistanceKm = distanceKm;
        }
    }

    public static class TamilNaduRouteCatalog
    {
        [NoAutoStaticsCleanup]
        private static readonly List<BusRoute> Routes = new List<BusRoute>
        {
            new BusRoute("chennai-coimbatore", TamilNaduCity.Chennai, TamilNaduCity.Coimbatore, 505f),
            new BusRoute("chennai-salem", TamilNaduCity.Chennai, TamilNaduCity.Salem, 345f),
            new BusRoute("chennai-vellore", TamilNaduCity.Chennai, TamilNaduCity.Vellore, 140f),
            new BusRoute("chennai-trichy", TamilNaduCity.Chennai, TamilNaduCity.Trichy, 330f),
            new BusRoute("coimbatore-ooty", TamilNaduCity.Coimbatore, TamilNaduCity.Nilgiris, 85f),
            new BusRoute("coimbatore-erode", TamilNaduCity.Coimbatore, TamilNaduCity.Erode, 100f),
            new BusRoute("coimbatore-tiruppur", TamilNaduCity.Coimbatore, TamilNaduCity.Tiruppur, 55f),
            new BusRoute("madurai-dindigul", TamilNaduCity.Madurai, TamilNaduCity.Dindigul, 65f),
            new BusRoute("madurai-ramanathapuram", TamilNaduCity.Madurai, TamilNaduCity.Ramanathapuram, 115f),
            new BusRoute("madurai-thoothukudi", TamilNaduCity.Madurai, TamilNaduCity.Thoothukudi, 150f),
            new BusRoute("madurai-kanyakumari", TamilNaduCity.Madurai, TamilNaduCity.Kanyakumari, 245f),
            new BusRoute("trichy-thanjavur", TamilNaduCity.Trichy, TamilNaduCity.Thanjavur, 60f),
            new BusRoute("salem-erode", TamilNaduCity.Salem, TamilNaduCity.Erode, 65f),
            new BusRoute("tirunelveli-kanyakumari", TamilNaduCity.Tirunelveli, TamilNaduCity.Kanyakumari, 90f),
            new BusRoute("chennai-madurai", TamilNaduCity.Chennai, TamilNaduCity.Madurai, 460f)
        };

        public static IReadOnlyList<BusRoute> All
        {
            get { return Routes.AsReadOnly(); }
        }

        public static BusRoute Find(string id)
        {
            return Routes.Find(route => string.Equals(route.Id, id, StringComparison.Ordinal));
        }
    }
}
