using System.Collections.Generic;
using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Garage;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.UI
{
    public sealed class GarageSceneView : MonoBehaviour
    {
        [SerializeField] private Text statusText;
        [SerializeField] private RectTransform offerListRoot;
        [SerializeField] private Button offerButtonTemplate;

        private readonly List<GameObject> generatedButtons = new List<GameObject>();

        private void Start()
        {
            GarageController controller = GetComponent<GarageController>();
            if (statusText == null || offerListRoot == null ||
                offerButtonTemplate == null || controller == null)
            {
                Debug.LogError(
                    "GarageSceneView needs a status label, offer list, template, and GarageController.",
                    this);
                return;
            }

            RebuildOffers(controller);
        }

        private void RebuildOffers(GarageController controller)
        {
            foreach (GameObject button in generatedButtons)
            {
                if (button != null)
                    Destroy(button);
            }
            generatedButtons.Clear();

            if (controller.VehicleCatalog == null)
            {
                statusText.text = "Assign a GarageVehicleCatalog before listing vehicles.";
                return;
            }

            foreach (GarageVehicleOffer offer in controller.VehicleCatalog.Offers)
            {
                bool owned = GameSession.Instance != null &&
                             GameSession.Instance.SaveData != null &&
                             GameSession.Instance.SaveData.OwnedBusIds.Contains(offer.busId);
                Button button = Instantiate(offerButtonTemplate, offerListRoot);
                button.gameObject.SetActive(true);
                Text label = button.GetComponentInChildren<Text>();
                if (label == null)
                {
                    Debug.LogError("Garage offer button needs a Text label.", button);
                    Destroy(button.gameObject);
                    continue;
                }

                label.text = offer.displayName + "  |  " +
                             (owned
                                 ? "Owned — select"
                                 : offer.purchasePriceRupees >= 0
                                     ? "Rs " + offer.purchasePriceRupees
                                     : "Awaiting licensed model and approved price");
                button.interactable = owned ||
                                      offer.readiness == GarageOfferReadiness.Available;
                string busId = offer.busId;
                button.onClick.AddListener(() => SelectOrPurchase(controller, busId, owned));
                generatedButtons.Add(button.gameObject);
            }

            GarageSceneController statusController = GetComponent<GarageSceneController>();
            statusText.text = statusController == null
                ? "Garage is ready."
                : statusController.GetGarageStatus();
            statusText.text += "\nSelected bus: " +
                               (GameSession.Instance == null ||
                                GameSession.Instance.SaveData == null
                                   ? "Unavailable"
                                   : GameSession.Instance.SaveData.SelectedBusId);
        }

        private void SelectOrPurchase(
            GarageController controller, string busId, bool alreadyOwned)
        {
            string message;
            bool succeeded = alreadyOwned
                ? controller.TrySelectOwnedBus(busId, out message)
                : controller.TryPurchase(busId, out message);
            statusText.text = message;
            if (succeeded)
                RebuildOffers(controller);
        }

        private void OnDestroy()
        {
            foreach (GameObject button in generatedButtons)
            {
                if (button != null)
                {
                    Button component = button.GetComponent<Button>();
                    if (component != null)
                        component.onClick.RemoveAllListeners();
                }
            }
        }
    }
}
