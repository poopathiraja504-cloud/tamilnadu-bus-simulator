using TamilNaduBusSimulator.Auth;
using UnityEngine;

namespace TamilNaduBusSimulator.UI
{
    public sealed class LoginSceneFlowController : MonoBehaviour
    {
        private AuthManager subscribedManager;
        private bool transitionStarted;

        private void OnEnable()
        {
            Subscribe();
        }

        private void Start()
        {
            Subscribe();
            TryContinue();
        }

        private void OnDisable()
        {
            if (subscribedManager != null)
                subscribedManager.StateChanged -= OnAuthStateChanged;
            subscribedManager = null;
        }

        private void Subscribe()
        {
            if (AuthManager.Instance == null || subscribedManager == AuthManager.Instance)
                return;

            if (subscribedManager != null)
                subscribedManager.StateChanged -= OnAuthStateChanged;
            subscribedManager = AuthManager.Instance;
            subscribedManager.StateChanged += OnAuthStateChanged;
            TryContinue();
        }

        private void OnAuthStateChanged(AuthManager manager)
        {
            TryContinue();
        }

        private void TryContinue()
        {
            if (transitionStarted || subscribedManager == null ||
                !subscribedManager.IsReady || subscribedManager.CurrentIdentity == null)
                return;

            transitionStarted = true;
            VisualSceneRouter.LoadMainMenu();
        }
    }
}
