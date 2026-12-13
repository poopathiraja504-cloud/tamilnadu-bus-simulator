using System;
using TamilNaduBusSimulator.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class SceneActionButton : MonoBehaviour
    {
        public enum Action
        {
            MainMenu,
            Profile,
            Garage,
            RouteSelection,
            World,
            SignOut,
            Login,
            EmailSignUp,
            GoogleLogin,
            GuestLogin
        }

        [SerializeField] private Action action;
        [SerializeField] private InputField emailInput;

        public void Configure(Action value, InputField emailField = null)
        {
            action = value;
            emailInput = emailField;
        }

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Invoke);
        }

        private void OnDestroy()
        {
            Button button = GetComponent<Button>();
            if (button != null)
                button.onClick.RemoveListener(Invoke);
        }

        private async void Invoke()
        {
            try
            {
                switch (action)
                {
                    case Action.MainMenu:
                        VisualSceneRouter.LoadMainMenu();
                        break;
                    case Action.Profile:
                        VisualSceneRouter.LoadProfile();
                        break;
                    case Action.Garage:
                        VisualSceneRouter.LoadGarage();
                        break;
                    case Action.RouteSelection:
                        VisualSceneRouter.LoadRouteSelection();
                        break;
                    case Action.World:
                        VisualSceneRouter.LoadWorld();
                        break;
                    case Action.SignOut:
                        if (AuthManager.Instance == null)
                            throw new InvalidOperationException("AuthManager is not available.");
                        await AuthManager.Instance.SignOutAsync();
                        VisualSceneRouter.LoadLogin();
                        break;
                    case Action.Login:
                        await GetAuthManager().SignInWithEmailAsync(
                            emailInput == null ? string.Empty : emailInput.text);
                        break;
                    case Action.EmailSignUp:
                        await GetAuthManager().SignUpWithEmailAsync(
                            emailInput == null ? string.Empty : emailInput.text);
                        break;
                    case Action.GoogleLogin:
                        await GetAuthManager().SignInWithGoogleAsync();
                        break;
                    case Action.GuestLogin:
                        await GetAuthManager().SignInAsGuestAsync();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private static AuthManager GetAuthManager()
        {
            if (AuthManager.Instance == null)
                throw new InvalidOperationException("AuthManager is not available.");
            return AuthManager.Instance;
        }
    }
}
