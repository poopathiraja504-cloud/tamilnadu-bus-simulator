using System;
using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Vehicle;
using TamilNaduBusSimulator.WorldData;
using UnityEngine;

namespace TamilNaduBusSimulator.Garage
{
    [DisallowMultipleComponent]
    public sealed class GarageController : MonoBehaviour
    {
        [SerializeField] private GarageVehicleCatalog vehicleCatalog;
        [SerializeField] private VisualAssetCatalog visualAssetCatalog;

        public GarageVehicleCatalog VehicleCatalog { get { return vehicleCatalog; } }

        public event Action<string> VehiclePurchased;
        public event Action<string> VehicleSelected;
        public event Action<string> VehicleSold;
        public event Action<string, string> BusAppearanceChanged;

        public bool TryPurchase(string busId, out string message)
        {
            GarageVehicleOffer offer = FindUsableOffer(busId, out message);
            if (offer == null)
                return false;
            if (GameSession.Instance == null)
            {
                message = "Garage purchase unavailable: GameSession is missing.";
                return false;
            }

            bool purchased = GameSession.Instance.PurchaseBus(
                offer.busId, offer.purchasePriceRupees);
            message = GameSession.Instance.LastMessage;
            if (purchased)
                VehiclePurchased?.Invoke(offer.busId);
            return purchased;
        }

        public bool TrySelectOwnedBus(string busId, out string message)
        {
            if (GameSession.Instance == null || GameSession.Instance.SaveData == null)
            {
                message = "Garage selection unavailable: GameSession is missing.";
                return false;
            }
            if (!GameSession.Instance.SaveData.OwnedBusIds.Contains(busId))
            {
                message = "The selected bus is not owned by this profile.";
                return false;
            }
            if (vehicleCatalog == null || vehicleCatalog.Find(busId) == null)
            {
                message = "The owned bus is not described in the GarageVehicleCatalog.";
                return false;
            }

            GameSession.Instance.SaveData.SelectedBusId = busId;
            GameSession.Instance.SaveProgress();
            message = GameSession.Instance.LastMessage;
            VehicleSelected?.Invoke(busId);
            return true;
        }

        public bool TrySell(string busId, out string message)
        {
            if (GameSession.Instance == null || GameSession.Instance.SaveData == null)
            {
                message = "Garage sale unavailable: GameSession is missing.";
                return false;
            }
            if (vehicleCatalog == null || vehicleCatalog.Find(busId) == null)
            {
                message = "The bus is not present in the GarageVehicleCatalog.";
                return false;
            }
            if (!GameSession.Instance.SaveData.OwnedBusIds.Contains(busId))
            {
                message = "The bus is not owned by this profile.";
                return false;
            }
            if (GameSession.Instance.SaveData.OwnedBusIds.Count <= 1)
            {
                message = "At least one bus must remain owned.";
                return false;
            }

            GarageVehicleOffer offer = vehicleCatalog.Find(busId);
            int saleValueRupees =
                offer.purchasePriceRupees > 0
                    ? offer.purchasePriceRupees / 2
                    : 0;
            GameSession.Instance.SaveData.OwnedBusIds.Remove(busId);
            if (GameSession.Instance.SaveData.SelectedBusId == busId)
                GameSession.Instance.SaveData.SelectedBusId =
                    GameSession.Instance.SaveData.OwnedBusIds[0];
            GameSession.Instance.SaveData.MoneyRupees =
                checked(GameSession.Instance.SaveData.MoneyRupees + saleValueRupees);
            GameSession.Instance.SaveProgress();
            message = "Bus sold for Rs " + saleValueRupees + ".";
            VehicleSold?.Invoke(busId);
            return true;
        }

        public bool TryApplyLivery(string busId, string liveryId, int costRupees, out string message)
        {
            return TryApplyAppearance(
                busId, liveryId, costRupees,
                "TNSTC/SETC livery",
                out message);
        }

        public bool TryApplyPaint(string busId, string paintId, int costRupees, out string message)
        {
            return TryApplyAppearance(
                busId, paintId, costRupees,
                "paint",
                out message);
        }

        public bool TryApplyLedBoard(string busId, string boardId, int costRupees, out string message)
        {
            return TryApplyAppearance(
                busId, boardId, costRupees,
                "LED board",
                out message);
        }

        public bool TryApplyRouteBoard(string busId, string routeBoardId, int costRupees, out string message)
        {
            return TryApplyAppearance(
                busId, routeBoardId, costRupees,
                "route board",
                out message);
        }

        private bool TryApplyAppearance(
            string busId,
            string customizationId,
            int costRupees,
            string appearanceKind,
            out string message)
        {
            if (GameSession.Instance == null || GameSession.Instance.SaveData == null)
            {
                message = "Garage customization unavailable: GameSession is missing.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(busId) ||
                string.IsNullOrWhiteSpace(customizationId))
            {
                message = "Bus and customization IDs are required.";
                return false;
            }
            if (!GameSession.Instance.SaveData.OwnedBusIds.Contains(busId))
            {
                message = "Customize only an owned bus.";
                return false;
            }
            if (costRupees < 0)
            {
                message = "Customization cost is invalid.";
                return false;
            }
            if (GameSession.Instance.SaveData.MoneyRupees < costRupees)
            {
                message = "Not enough money for " + appearanceKind + ".";
                return false;
            }

            GameSession.Instance.SaveData.MoneyRupees -= costRupees;
            string appliedKey = busId + ":" + customizationId;
            System.Collections.Generic.List<string> appliedIds =
                appearanceKind == "paint"
                    ? GameSession.Instance.SaveData.AppliedPaintBusIds
                    : appearanceKind == "LED board"
                        ? GameSession.Instance.SaveData.AppliedLedBoardBusIds
                        : appearanceKind == "route board"
                            ? GameSession.Instance.SaveData.AppliedRouteBoardBusIds
                            : GameSession.Instance.SaveData.AppliedLiveryIds;
            if (!appliedIds.Contains(appliedKey))
                appliedIds.Add(appliedKey);
            GameSession.Instance.SaveProgress();
            message = "Applied " + appearanceKind + ": " + customizationId + ".";
            BusAppearanceChanged?.Invoke(busId, customizationId);
            return true;
        }

        private GarageVehicleOffer FindUsableOffer(string busId, out string message)
        {
            message = null;
            if (vehicleCatalog == null)
            {
                message = "Assign a GarageVehicleCatalog before purchasing buses.";
                return null;
            }

            GarageVehicleOffer offer = vehicleCatalog.Find(busId);
            if (offer == null)
            {
                message = "Bus offer is not present in the GarageVehicleCatalog.";
                return null;
            }
            if (offer.readiness != GarageOfferReadiness.Available ||
                offer.purchasePriceRupees < 0)
            {
                message = "Bus offer requires a licensed model and approved price.";
                return null;
            }
            if (visualAssetCatalog == null)
            {
                message = "Assign the visual asset catalog before selling vehicles.";
                return null;
            }

            VisualAssetRecord visual = visualAssetCatalog.FindById(offer.visualAssetId);
            if (visual == null ||
                visual.readiness != VisualAssetReadiness.ReadyForIntegration)
            {
                message = "Bus purchase is blocked until its licensed visual asset is ready.";
                return null;
            }

            return offer;
        }
    }
}
