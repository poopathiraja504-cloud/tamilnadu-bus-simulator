using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TamilNaduBusSimulator.Infrastructure;
using TamilNaduBusSimulator.Services;
using UnityEngine;
using UnityEngine.Networking;

namespace TamilNaduBusSimulator.CloudSave
{
    public sealed class AwsCloudSaveService : ICloudSaveService
    {
        private readonly CloudSaveConfiguration configuration;
        private readonly IAccessTokenProvider accessTokenProvider;

        public AwsCloudSaveService(
            CloudSaveConfiguration configuration,
            IAccessTokenProvider accessTokenProvider)
        {
            this.configuration = configuration ??
                                 throw new ArgumentNullException(nameof(configuration));
            this.accessTokenProvider = accessTokenProvider ??
                                       throw new ArgumentNullException(nameof(accessTokenProvider));
        }

        public async Task<InitializeProfileResponse> InitializeProfileAsync(
            CancellationToken cancellationToken)
        {
            InitializeProfileResponse response =
                await SendAsync<InitializeProfileRequest, InitializeProfileResponse>(
                    UnityWebRequest.kHttpVerbPOST,
                    "/v1/player/initialize",
                    InitializeProfileRequest.Create(),
                    cancellationToken);

            ValidateProfile(response == null ? null : response.profile);
            if (response.profileRevision < 1 || response.saveRevision < 1)
                throw new CloudSaveException("Profile initialization returned invalid revisions.");
            if (response.isNewProfile &&
                (response.profile.money != 5000 ||
                 response.profile.xp != 0 ||
                 response.profile.level != 1 ||
                 !response.profile.ownedBuses.Contains("starter-used")))
                throw new CloudSaveException(
                    "New cloud profiles must receive the one-time Rs 5000 reward and starter bus.");

            return response;
        }

        public async Task<LoadProfileResponse> LoadProfileAsync(CancellationToken cancellationToken)
        {
            LoadProfileResponse response =
                await SendAsync<object, LoadProfileResponse>(
                    UnityWebRequest.kHttpVerbGET,
                    "/v1/player/profile",
                    null,
                    cancellationToken);

            ValidateProfile(response == null ? null : response.profile);
            if (response.profileRevision < 1 || response.saveRevision < 1)
                throw new CloudSaveException("Profile load returned invalid revisions.");

            return response;
        }

        public async Task<SaveSettingsResponse> SaveSettingsAsync(
            SaveSettingsRequest request,
            CancellationToken cancellationToken)
        {
            ValidateSettingsRequest(request);
            SaveSettingsResponse response =
                await SendAsync<SaveSettingsRequest, SaveSettingsResponse>(
                    UnityWebRequest.kHttpVerbPUT,
                    "/v1/player/settings",
                    request,
                    cancellationToken);

            if (response == null ||
                response.saveRevision < request.expectedRevision ||
                (!response.duplicate && response.saveRevision <= request.expectedRevision))
                throw new CloudSaveException("Settings save returned an invalid revision.");

            return response;
        }

        public async Task<LoadSaveDataResponse> LoadSaveDataAsync(
            CancellationToken cancellationToken)
        {
            LoadSaveDataResponse response =
                await SendAsync<object, LoadSaveDataResponse>(
                    UnityWebRequest.kHttpVerbGET,
                    "/v1/player/save",
                    null,
                    cancellationToken);

            if (response == null || response.saveData == null || response.saveRevision < 1)
                throw new CloudSaveException("Cloud save load returned an incomplete response.");

            response.saveData.ToPlayerSaveData();
            return response;
        }

        public async Task SaveAsync(
            string userId, string json, CancellationToken cancellationToken)
        {
            EnsureLegacyCallerMatches(userId);
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("A settings-save request is required.", nameof(json));

            SaveSettingsRequest request;
            try
            {
                request = JsonUtility.FromJson<SaveSettingsRequest>(json);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException(
                    "ICloudSaveService.SaveAsync accepts only serialized SaveSettingsRequest data.",
                    nameof(json), exception);
            }

            if (request == null || request.settings == null)
                throw new ArgumentException(
                    "ICloudSaveService.SaveAsync accepts only serialized SaveSettingsRequest data.",
                    nameof(json));

            await SaveSettingsAsync(request, cancellationToken);
        }

        public async Task<string> LoadAsync(string userId, CancellationToken cancellationToken)
        {
            EnsureLegacyCallerMatches(userId);
            LoadSaveDataResponse response = await LoadSaveDataAsync(cancellationToken);
            PlayerSaveData saveData = response.saveData.ToPlayerSaveData();
            return JsonUtility.ToJson(saveData);
        }

        private async Task<TResponse> SendAsync<TRequest, TResponse>(
            string method,
            string path,
            TRequest body,
            CancellationToken cancellationToken)
        {
            string url = configuration.BuildUrl(path);
            string serializedBody = ReferenceEquals(body, null) ? null : JsonUtility.ToJson(body);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                string accessToken = await accessTokenProvider.GetAccessTokenAsync(
                    attempt > 0, cancellationToken);
                HttpResponse response = await SendHttpAsync(
                    method, url, serializedBody, accessToken, cancellationToken);

                if (response.StatusCode == 401 && attempt == 0)
                    continue;

                if (response.StatusCode < 200 || response.StatusCode >= 300)
                    throw CreateException(response);

                try
                {
                    TResponse parsed = JsonUtility.FromJson<TResponse>(response.Body);
                    if (parsed == null)
                        throw new CloudSaveException("Cloud API returned an empty response.");
                    return parsed;
                }
                catch (ArgumentException exception)
                {
                    throw new CloudSaveException(
                        "Cloud API returned an invalid response: " + exception.Message,
                        response.StatusCode, null, null);
                }
            }

            throw new CloudSaveException("Cloud API authorization failed after token refresh.", 401, "UNAUTHORIZED", null);
        }

        private async Task<HttpResponse> SendHttpAsync(
            string method,
            string url,
            string body,
            string accessToken,
            CancellationToken cancellationToken)
        {
            using (var request = new UnityWebRequest(url, method))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = configuration.RequestTimeoutSeconds;
                request.SetRequestHeader("Accept", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + accessToken);

                if (body != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                    request.SetRequestHeader("Content-Type", "application/json");
                }

                cancellationToken.ThrowIfCancellationRequested();
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                var completion = new TaskCompletionSource<bool>();
                if (operation.isDone)
                    completion.TrySetResult(true);
                else
                    operation.completed += _ => completion.TrySetResult(true);

                using (cancellationToken.Register(() =>
                       {
                           request.Abort();
                           completion.TrySetCanceled();
                       }))
                {
                    await completion.Task;
                }

                cancellationToken.ThrowIfCancellationRequested();
                return new HttpResponse
                {
                    StatusCode = request.responseCode,
                    Body = request.downloadHandler == null ? string.Empty : request.downloadHandler.text,
                    TransportError = request.result == UnityWebRequest.Result.Success
                        ? null
                        : request.error
                };
            }
        }

        private CloudSaveException CreateException(HttpResponse response)
        {
            CloudApiErrorDto error = null;
            if (!string.IsNullOrWhiteSpace(response.Body))
            {
                try
                {
                    error = JsonUtility.FromJson<CloudApiErrorDto>(response.Body);
                }
                catch (ArgumentException)
                {
                    error = null;
                }
            }

            string message = error != null && !string.IsNullOrWhiteSpace(error.message)
                ? error.message
                : response.TransportError ?? "Cloud API request failed.";
            return new CloudSaveException(
                message,
                response.StatusCode,
                error == null ? null : error.code,
                error == null ? null : error.requestId);
        }

        private void ValidateProfile(PlayerProfileDto profile)
        {
            if (profile == null)
                throw new CloudSaveException("Cloud API returned no player profile.");

            string authenticatedPlayerId = accessTokenProvider.PlayerId;
            if (string.IsNullOrWhiteSpace(authenticatedPlayerId) ||
                !string.Equals(profile.playerId, authenticatedPlayerId, StringComparison.Ordinal))
                throw new CloudSaveException(
                    "Cloud API returned a profile for a different authenticated account.");

            profile.ToPlayerProfile(authenticatedPlayerId);
        }

        private void ValidateSettingsRequest(SaveSettingsRequest request)
        {
            if (request == null || request.settings == null)
                throw new ArgumentNullException(nameof(request), "Settings are required.");
            if (request.expectedRevision < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(request.expectedRevision), "Load cloud state before saving settings.");
            if (string.IsNullOrWhiteSpace(request.clientMutationId))
                throw new ArgumentException(
                    "A client mutation ID is required for idempotent settings saves.", nameof(request));
            if (request.settings.musicVolume < 0f || request.settings.musicVolume > 1f ||
                request.settings.soundVolume < 0f || request.settings.soundVolume > 1f ||
                float.IsNaN(request.settings.musicVolume) ||
                float.IsNaN(request.settings.soundVolume) ||
                float.IsInfinity(request.settings.musicVolume) ||
                float.IsInfinity(request.settings.soundVolume))
                throw new ArgumentOutOfRangeException(
                    nameof(request), "Settings volume values must be between zero and one.");
        }

        private void EnsureLegacyCallerMatches(string userId)
        {
            string authenticatedPlayerId = accessTokenProvider.PlayerId;
            if (string.IsNullOrWhiteSpace(authenticatedPlayerId))
                throw new InvalidOperationException("A Cognito account is required for cloud saves.");
            if (string.IsNullOrWhiteSpace(userId) ||
                !string.Equals(userId, authenticatedPlayerId, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "The requested cloud save does not match the currently authenticated player.");
        }

        private sealed class HttpResponse
        {
            public long StatusCode;
            public string Body;
            public string TransportError;
        }
    }
}
