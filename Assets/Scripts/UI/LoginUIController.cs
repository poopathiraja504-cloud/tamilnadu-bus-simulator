using System;
using System.Threading.Tasks;
using TamilNaduBusSimulator.Auth;
using TamilNaduBusSimulator.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.UI
{
    public sealed class LoginUIController : MonoBehaviour
    {
        [SerializeField] private InputField emailInput;
        [SerializeField] private Text statusText;
        private AuthManager subscribedManager;

        private void OnEnable()
        {
            SubscribeToManager();
        }

        private void Start()
        {
            SubscribeToManager();
        }

        private void OnDisable()
        {
            if (subscribedManager != null)
                subscribedManager.StateChanged -= OnAuthStateChanged;
            subscribedManager = null;
        }

        public async void LoginWithEmail()
        {
            await RunAsync(manager => manager.SignInWithEmailAsync(ReadEmail()), "Opening secure sign-in...");
        }

        public async void LoginWithGoogle()
        {
            await RunAsync(manager => manager.SignInWithGoogleAsync(), "Opening Google sign-in...");
        }

        public async void ContinueAsGuest()
        {
            await RunAsync(manager => manager.SignInAsGuestAsync(), "Starting guest session...");
        }

        public async void Logout()
        {
            try
            {
                AuthManager manager = GetManager();
                await manager.SignOutAsync();
                SetStatus(manager.StatusMessage);
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message);
                Debug.LogException(exception);
            }
        }

        private async Task RunAsync(
            Func<AuthManager, Task<AccountIdentity>> action, string initialStatus)
        {
            try
            {
                AuthManager manager = GetManager();
                SetStatus(initialStatus);
                await action(manager);
                SetStatus(manager.StatusMessage);
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message);
                Debug.LogException(exception);
            }
        }

        private string ReadEmail()
        {
            return emailInput == null ? string.Empty : emailInput.text;
        }

        private static AuthManager GetManager()
        {
            if (AuthManager.Instance == null)
                throw new InvalidOperationException("AuthManager is missing from the active scene.");
            return AuthManager.Instance;
        }

        private void SubscribeToManager()
        {
            if (AuthManager.Instance == null || subscribedManager == AuthManager.Instance)
                return;
            if (subscribedManager != null)
                subscribedManager.StateChanged -= OnAuthStateChanged;
            subscribedManager = AuthManager.Instance;
            subscribedManager.StateChanged += OnAuthStateChanged;
            SetStatus(subscribedManager.StatusMessage);
        }

        private void OnAuthStateChanged(AuthManager manager)
        {
            SetStatus(manager.StatusMessage);
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }
    }
}
