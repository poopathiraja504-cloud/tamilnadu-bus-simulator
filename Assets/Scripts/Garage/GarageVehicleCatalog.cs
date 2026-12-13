using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Vehicle;
using UnityEngine;

namespace TamilNaduBusSimulator.Garage
{
    public enum GarageOfferReadiness
    {
        RequiresLicensedModelAndApprovedPrice,
        Available
    }

    [Serializable]
    public sealed class GarageVehicleOffer
    {
        public string busId;
        public string displayName;
        public BusFleetClass fleetClass;
        public string visualAssetId;
        [Min(-1)] public int purchasePriceRupees = -1;
        public GarageOfferReadiness readiness =
            GarageOfferReadiness.RequiresLicensedModelAndApprovedPrice;
    }

    [CreateAssetMenu(
        fileName = "GarageVehicleCatalog",
        menuName = "Tamil Nadu Bus Simulator/Garage/Vehicle Catalog")]
    public sealed class GarageVehicleCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<GarageVehicleOffer> offers =
            new List<GarageVehicleOffer>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<GarageVehicleOffer> Offers { get { return offers; } }

        public GarageVehicleOffer Find(string busId)
        {
            return offers.FirstOrDefault(offer =>
                offer != null && string.Equals(offer.busId, busId, StringComparison.Ordinal));
        }

        public void AddIfMissing(GarageVehicleOffer offer)
        {
            if (offer == null || string.IsNullOrWhiteSpace(offer.busId))
                throw new ArgumentException("Garage offers require a bus ID.", nameof(offer));
            if (Find(offer.busId) == null)
                offers.Add(offer);
        }

        public void Validate()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (GarageVehicleOffer offer in offers)
            {
                if (offer == null || string.IsNullOrWhiteSpace(offer.busId) ||
                    string.IsNullOrWhiteSpace(offer.visualAssetId) || !ids.Add(offer.busId))
                    throw new InvalidOperationException(
                        "Garage catalog contains a missing or duplicate vehicle offer.");
                if (offer.readiness == GarageOfferReadiness.Available &&
                    offer.purchasePriceRupees < 0)
                    throw new InvalidOperationException(
                        "Available garage offers require an approved non-negative price: " +
                        offer.busId);
            }
        }
    }
}
