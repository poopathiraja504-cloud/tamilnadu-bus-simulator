using System;
using System.Threading;
using System.Threading.Tasks;
using TamilNaduBusSimulator.Infrastructure;
using TamilNaduBusSimulator.Services;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TamilNaduBusSimulator.Auth
{
    public sealed partial class AuthManager : MonoBehaviour
    {
        [SerializeField] private CognitoConfiguration configuration = new CognitoConfiguration();

        private CognitoAuthenticationService authenticationService;
        private PlayerProfileStore profileStore;
        private CancellationTokenSource lifetime;
        private CancellationTokenSource activeOperation;
        private int authenticationOperationVersion;

        [AutoStaticsCleanup]
        public static AuthManager Instance { get; private set; }
        public AccountIdentity CurrentIdentity { get; private set; }
        public PlayerProfile CurrentProfile { get; private set; }
        public bool IsReady { get; private set; }
        public string StatusMessage { get; private set; } = "Restoring sign-in...";
        public event Action<AuthManager> StateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            lifetime = new CancellationTokenSource();
            authenticationService = new CognitoAuthenticationService(configuration, new SecureTokenStore());
            profileStore = new PlayerProfileStore();
        }

        private async void Start()
        {
            int restoreVersion = authenticationOperationVersion;
            try
            {
                CancellationToken restoreToken = BeginOperation(lifetime.Token);
                AccountIdentity identity = await authenticationService.RestoreSessionAsync(restoreToken);
                if (identity != null && restoreVersion == authenticationOperationVersion)
                    SetSignedInIdentity(identity);
                else if (identity == null && restoreVersion == authenticationOperationVersion)
                    SetStatus("Sign in or continue as guest.");
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                StatusMessage = "Could not restore sign-in: " + exception.Message;
                Debug.LogException(exception);
                NotifyStateChanged();
            }
            finally
            {
                IsReady = true;
                NotifyStateChanged();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (lifetime != null)
            {
                lifetime.Cancel();
                lifetime.Dispose();
                lifetime = null;
            }
            if (activeOperation != null)
            {
                activeOperation.Cancel();
                activeOperation.Dispose();
                activeOperation = null;
            }
        }

        public Task<AccountIdentity> SignInAsGuestAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            return RunAuthenticationAsync(
                token => authenticationService.SignInAsGuestAsync(token), cancellationToken);
        }

        public Task<AccountIdentity> SignInWithEmailAsync(
            string email, CancellationToken cancellationToken = default(CancellationToken))
        {
            return RunAuthenticationAsync(
                token => authenticationService.SignInWithEmailAsync(email, string.Empty, token), cancellationToken);
        }

        public Task<AccountIdentity> SignUpWithEmailAsync(
            string email, CancellationToken cancellationToken = default(CancellationToken))
        {
            return RunAuthenticationAsync(
                token => authenticationService.SignUpWithEmailAsync(email, string.Empty, token), cancellationToken);
        }

        public Task<AccountIdentity> SignInWithGoogleAsync(
            CancellationToken cancellationToken = default(CancellationToken))
        {
            return RunAuthenticationAsync(
                token => authenticationService.SignInWithGoogleAsync(token), cancellationToken);
        }

        public async Task SendPasswordResetAsync(
            string email, CancellationToken cancellationToken = default(CancellationToken))
        {
            using (CancellationTokenSource linkedLifetime = LinkLifetime(cancellationToken))
                await authenticationService.SendPasswordResetAsync(email, linkedLifetime.Token);
        }

        public async Task ConfirmPasswordResetAsync(
            string email,
            string confirmationCode,
            string newPassword,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            using (CancellationTokenSource linkedLifetime = LinkLifetime(cancellationToken))
            {
                await authenticationService.ConfirmPasswordResetAsync(
                    email, confirmationCode, newPassword, linkedLifetime.Token);
            }
        }

        public async Task<string> GetAccessTokenAsync(
            bool forceRefresh = false,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            if (CurrentIdentity == null ||
                CurrentIdentity.UserId.StartsWith("guest:", StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "A Cognito account is required to access cloud saves.");

            using (CancellationTokenSource linkedLifetime = LinkLifetime(cancellationToken))
            {
                return await authenticationService.GetAccessTokenAsync(
                    forceRefresh, linkedLifetime.Token);
            }
        }

        public async Task SignOutAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            authenticationOperationVersion++;
            CancellationToken signOutToken = BeginOperation(cancellationToken);
            try
            {
                await authenticationService.SignOutAsync(signOutToken);
            }
            finally
            {
                CurrentIdentity = null;
                CurrentProfile = null;
                SetStatus("Signed out.");
            }
        }

        private async Task<AccountIdentity> RunAuthenticationAsync(
            Func<CancellationToken, Task<AccountIdentity>> authenticate,
            CancellationToken cancellationToken)
        {
            int operationVersion = ++authenticationOperationVersion;
            CancellationToken operationToken = BeginOperation(cancellationToken);
            try
            {
                operationToken.ThrowIfCancellationRequested();
                SetStatus("Waiting for sign-in...");
                AccountIdentity identity = await authenticate(operationToken);
                if (operationVersion != authenticationOperationVersion)
                    throw new OperationCanceledException("A newer authentication action superseded this one.");
                SetSignedInIdentity(identity);
                return identity;
            }
            catch (Exception exception)
            {
                if (operationVersion == authenticationOperationVersion)
                    SetStatus("Sign-in failed: " + exception.Message);
                throw;
            }
        }

        private CancellationToken BeginOperation(CancellationToken cancellationToken)
        {
            if (activeOperation != null)
            {
                activeOperation.Cancel();
                activeOperation.Dispose();
            }
            activeOperation = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken, lifetime.Token);
            return activeOperation.Token;
        }

        private CancellationTokenSource LinkLifetime(CancellationToken cancellationToken)
        {
            return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, lifetime.Token);
        }

        private CancellationToken WithLifetime(CancellationToken cancellationToken)
        {
            return cancellationToken == default(CancellationToken) ? lifetime.Token : cancellationToken;
        }

        public void ApplyCloudProfile(PlayerProfile profile)
        {
            if (profile == null || CurrentIdentity == null ||
                !string.Equals(profile.PlayerId, CurrentIdentity.UserId, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "The cloud profile does not belong to the currently signed-in player.");

            profileStore.Save(profile);
            CurrentProfile = profile;
            SetStatus("Cloud profile synchronized.");
        }

        public void SaveProfile()
        {
            if (CurrentProfile == null)
                throw new InvalidOperationException("There is no signed-in player profile to save.");
            profileStore.Save(CurrentProfile);
        }

        private void SetSignedInIdentity(AccountIdentity identity)
        {
            if (identity == null || string.IsNullOrWhiteSpace(identity.UserId))
                throw new InvalidOperationException("Authentication returned no valid user identity.");

            CurrentIdentity = identity;
            CurrentProfile = profileStore.GetOrCreate(identity);
            SetStatus("Welcome, " + CurrentProfile.Name + ".");
        }

        private void SetStatus(string message)
        {
            StatusMessage = message;
            NotifyStateChanged();
        }

        private void NotifyStateChanged()
        {
            Action<AuthManager> handler = StateChanged;
            if (handler != null)
                handler(this);
        }
    }
}
