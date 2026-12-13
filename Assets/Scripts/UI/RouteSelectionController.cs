using TamilNaduBusSimulator.Core;
using UnityEngine;

namespace TamilNaduBusSimulator.UI
{
    public sealed class RouteSelectionController : MonoBehaviour
    {
        public bool SelectRoute(string routeId)
        {
            try
            {
                bool started = VisualSceneRouter.StartRoute(routeId);
                if (!started)
                    Debug.LogWarning(
                        GameSession.Instance == null
                            ? "GameSession is not available."
                            : GameSession.Instance.LastMessage,
                        this);
                return started;
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
                return false;
            }
        }
    }
}
