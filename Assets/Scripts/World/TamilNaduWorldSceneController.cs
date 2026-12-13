using TamilNaduBusSimulator.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.World
{
    public sealed class TamilNaduWorldSceneController : MonoBehaviour
    {
        [SerializeField] private Text statusText;

        private void Start()
        {
            if (statusText == null)
                return;

            if (GameSession.Instance == null || GameSession.Instance.ActiveRoute == null)
            {
                statusText.text =
                    "No active route. Select a route to load its Tamil Nadu world package.";
                return;
            }

            statusText.text = "Route selected: " +
                              GameSession.Instance.ActiveRoute.Origin + " to " +
                              GameSession.Instance.ActiveRoute.Destination +
                              "\nWorld content is loaded from licensed Addressables packages. " +
                              "No district environment asset is registered in this project yet.";
        }
    }
}
