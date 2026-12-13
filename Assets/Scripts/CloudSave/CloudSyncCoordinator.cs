using System;
using System.Threading;
using System.Threading.Tasks;
using TamilNaduBusSimulator.Auth;
using TamilNaduBusSimulator.Infrastructure;
using UnityEngine;

namespace TamilNaduBusSimulator.CloudSave
{
    public sealed class CloudSyncCoordinator : MonoBehaviour
    {
        [SerializeField] private CloudSaveConfiguration configuration;

        private AuthManager authManager;
        private AwsCloudSaveService cloudSaveService;
        private CancellationTokenSource lifetime;
        private CancellationTokenSource activeSync;
        private string activePlayerId;

        public CloudSyncStatus Status { get; private set; } = CloudSyncStatus.WaitingForAuthentication;
        public string LastError { get; private set; }
        public PlayerProfile CloudProfile { get; private set; }
        public PlayerSaveData CloudSaveData { get; private set; }
        public PlayerSettingsDto CloudSettings { get; private set; }
        public SaveRevisionState Revisions { get; private set; } = new SaveRevisionState();
        public event Action<CloudSyncCoordinator> StateChanged;

        private async void Start()
        {
            lifetime = new CancellationTokenSource();
            try
            {
                while (AuthManager.Instance == null)
                {
                    lifetime.Token.ThrowIfCancellationRequested();
                    await Task.Yield();
                }

                authManager = AuthManager.Instance;
                cloudSaveService = new AwsCloudSaveService(
                    configuration,
                    new CognitoAccessTokenProvider(authManager));
                authManager.StateChanged += OnAuthenticationStateChanged;

                while (!authManager.IsReady)
                {
                    lifetime.Token.ThrowIfCancellationRequested();
                    await Task.Yield();
                }

                OnAuthenticationStateChanged(authManager);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                SetStatus(CloudSyncStatus.Error, exception.Message);
                Debug.LogException(exception);
            }
        }

        private void OnDestroy()
        {
            if (authManager != null)
                authManager.StateChanged -= OnAuthenticationStateChanged;
            CancelActiveSync();
            if (lifetime != null)
            {
                lifetime.Cancel();
                lifetime.Dispose();
                lifetime = null;
            }
        }

        public async Task<SaveSettingsResponse> SaveSettingsAsync(
            PlayerSettingsDto settings,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            if (lifetime == null || cloudSaveService == null || authManager == null ||
                authManager.CurrentIdentity == null || Status != CloudSyncStatus.Ready)
                throw new InvalidOperationException("Cloud sync is not authenticated and ready.");
            if (!Revisions.IsInitialized)
                throw new InvalidOperationException("Load cloud state before saving settings.");

            using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(
                       cancellationToken, lifetime.Token))
            {
                SetStatus(CloudSyncStatus.SavingSettings, null);
                var request = new SaveSettingsRequest
                {
                    expectedRevision = Revisions.SaveRevision,
                    clientMutationId = Guid.NewGuid().ToString("N"),
                    settings = settings
                };

                try
                {
                    SaveSettingsResponse response = await cloudSaveService.SaveSettingsAsync(
                        request, linked.Token);
                    Revisions.SetSaveRevision(response.saveRevision);
                    CloudSettings = settings;
                    SetStatus(CloudSyncStatus.Ready, null);
                    return response;
                }
                catch (CloudSaveException exception) when (exception.IsRevisionConflict)
                {
                    SetStatus(CloudSyncStatus.Conflict,
                        "Cloud save changed on another device. Latest state is being loaded.");
                    try
                    {
                        await LoadCurrentCloudStateAsync(linked.Token);
                        SetStatus(CloudSyncStatus.Conflict,
                            "Cloud save changed on another device. Review the latest state before saving again.");
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception reloadException)
                    {
                        Debug.LogException(reloadException);
                        SetStatus(CloudSyncStatus.Conflict,
                            "Cloud save changed on another device; refreshing latest state failed.");
                    }

                    throw;
                }
                catch (Exception exception)
                {
                    SetStatus(IsOfflineFailure(exception)
                        ? CloudSyncStatus.Offline
                        : CloudSyncStatus.Error, exception.Message);
                    throw;
                }
            }
        }

        public async Task ReloadAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            if (lifetime == null || authManager == null || authManager.CurrentIdentity == null)
                throw new InvalidOperationException("A signed-in account is required to reload cloud state.");

            using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(
                       cancellationToken, lifetime.Token))
            {
                try
                {
                    await LoadCurrentCloudStateAsync(linked.Token);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    SetStatus(IsOfflineFailure(exception)
                        ? CloudSyncStatus.Offline
                        : CloudSyncStatus.Error, exception.Message);
                    throw;
                }
            }
        }

        private void OnAuthenticationStateChanged(AuthManager manager)
        {
            if (!manager.IsReady)
                return;

            if (manager.CurrentIdentity == null)
            {
                activePlayerId = null;
                CancelActiveSync();
                ClearCloudState();
                SetStatus(CloudSyncStatus.SignedOut, null);
                return;
            }

            string playerId = manager.CurrentIdentity.UserId;
            if (string.IsNullOrWhiteSpace(playerId) ||
                playerId.StartsWith("guest:", StringComparison.Ordinal))
            {
                activePlayerId = playerId;
                CancelActiveSync();
                ClearCloudState();
                SetStatus(CloudSyncStatus.GuestLocalOnly,
                    "Guest progress remains local until the guest account is linked to Cognito.");
                return;
            }

            if (string.Equals(activePlayerId, playerId, StringComparison.Ordinal))
                return;

            activePlayerId = playerId;
            CancelActiveSync();
            ClearCloudState();
            activeSync = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            _ = SynchronizeAfterLoginAsync(playerId, activeSync.Token);
        }

        private async Task SynchronizeAfterLoginAsync(
            string playerId, CancellationToken cancellationToken)
        {
            try
            {
                SetStatus(CloudSyncStatus.InitializingProfile, null);
                await cloudSaveService.InitializeProfileAsync(cancellationToken);
                EnsureCurrentPlayer(playerId);

                await LoadCurrentCloudStateAsync(cancellationToken);
                EnsureCurrentPlayer(playerId);
                SetStatus(CloudSyncStatus.Ready, null);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                SetStatus(IsOfflineFailure(exception)
                    ? CloudSyncStatus.Offline
                    : CloudSyncStatus.Error, exception.Message);
                Debug.LogException(exception);
            }
        }

        private async Task LoadCurrentCloudStateAsync(CancellationToken cancellationToken)
        {
            if (cloudSaveService == null || authManager == null ||
                authManager.CurrentIdentity == null)
                throw new InvalidOperationException("A signed-in account is required to load cloud state.");

            string requestedPlayerId = authManager.CurrentIdentity.UserId;
            SetStatus(CloudSyncStatus.Loading, null);

            LoadProfileResponse profileResponse =
                await cloudSaveService.LoadProfileAsync(cancellationToken);
            LoadSaveDataResponse saveResponse =
                await cloudSaveService.LoadSaveDataAsync(cancellationToken);

            EnsureCurrentPlayer(requestedPlayerId);
            PlayerProfile profile = profileResponse.profile.ToPlayerProfile(requestedPlayerId);
            PlayerSaveData saveData = saveResponse.saveData.ToPlayerSaveData();

            CloudProfile = profile;
            CloudSaveData = saveData;
            CloudSettings = profileResponse.profile.settings;
            Revisions.Set(profileResponse.profileRevision, saveResponse.saveRevision);
            authManager.ApplyCloudProfile(profile);
            SetStatus(CloudSyncStatus.Ready, null);
        }

        private void EnsureCurrentPlayer(string expectedPlayerId)
        {
            if (authManager == null || authManager.CurrentIdentity == null ||
                !string.Equals(
                    authManager.CurrentIdentity.UserId, expectedPlayerId, StringComparison.Ordinal))
                throw new OperationCanceledException(
                    "Cloud response was discarded because the active account changed.");
        }

        private void CancelActiveSync()
        {
            if (activeSync == null)
                return;

            activeSync.Cancel();
            activeSync.Dispose();
            activeSync = null;
        }

        private void ClearCloudState()
        {
            CloudProfile = null;
            CloudSaveData = null;
            CloudSettings = null;
            Revisions.Reset();
        }

        private void SetStatus(CloudSyncStatus status, string error)
        {
            Status = status;
            LastError = error;
            Action<CloudSyncCoordinator> handler = StateChanged;
            if (handler != null)
                handler(this);
        }

        private static bool IsOfflineFailure(Exception exception)
        {
            CloudSaveException cloudException = exception as CloudSaveException;
            return cloudException != null && cloudException.StatusCode == 0;
        }
    }
}
