using System.Collections.Generic;
using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.UI
{
    public sealed class RouteSelectionView : MonoBehaviour
    {
        [SerializeField] private RectTransform routeListRoot;
        [SerializeField] private Text statusText;
        [SerializeField] private Button routeButtonTemplate;

        private readonly List<GameObject> generatedButtons = new List<GameObject>();

        private void Start()
        {
            Rebuild();
        }

        public void Rebuild()
        {
            ClearButtons();
            if (routeListRoot == null || routeButtonTemplate == null || statusText == null)
            {
                Debug.LogError(
                    "RouteSelectionView needs a route list, button template, and status label.",
                    this);
                return;
            }
            if (GameSession.Instance == null || GameSession.Instance.SaveData == null)
            {
                statusText.text = "Route selection requires an initialized GameSession.";
                return;
            }

            IReadOnlyList<BusRoute> routes = TamilNaduRouteCatalog.All;
            HashSet<string> unlocked =
                new HashSet<string>(GameSession.Instance.SaveData.UnlockedRouteIds);
            int unlockedCount = 0;
            foreach (BusRoute route in routes)
            {
                if (route == null)
                    continue;

                bool isUnlocked = unlocked.Contains(route.Id);
                if (isUnlocked)
                    unlockedCount++;
                Button button = Instantiate(routeButtonTemplate, routeListRoot);
                button.gameObject.SetActive(true);
                button.interactable = isUnlocked;
                Text label = button.GetComponentInChildren<Text>();
                if (label == null)
                {
                    Debug.LogError(
                        "Route button template must include a Unity UI Text label.", button);
                    Destroy(button.gameObject);
                    continue;
                }

                label.text = route.Origin + " to " + route.Destination + "  |  " +
                             route.DistanceKm.ToString("0") + " km" +
                             (isUnlocked ? string.Empty : "  |  Locked");
                string routeId = route.Id;
                button.onClick.AddListener(() => SelectRoute(routeId));
                generatedButtons.Add(button.gameObject);
            }

            statusText.text = "Tamil Nadu routes unlocked: " + unlockedCount +
                              " / " + routes.Count;
        }

        private void SelectRoute(string routeId)
        {
            if (!VisualSceneRouter.StartRoute(routeId))
            {
                statusText.text = GameSession.Instance == null
                    ? "GameSession is unavailable."
                    : GameSession.Instance.LastMessage;
            }
        }

        private void ClearButtons()
        {
            foreach (GameObject button in generatedButtons)
            {
                if (button != null)
                {
                    Button component = button.GetComponent<Button>();
                    if (component != null)
                        component.onClick.RemoveAllListeners();
                    Destroy(button);
                }
            }
            generatedButtons.Clear();
        }
    }
}
