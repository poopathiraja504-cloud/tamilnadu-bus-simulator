using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TamilNaduBusSimulator.Infrastructure;
using TamilNaduBusSimulator.Services;
using UnityEngine;
using UnityEngine.Networking;

namespace TamilNaduBusSimulator.Auth
{
    public sealed class CognitoService
    {
        private readonly CognitoConfiguration configuration;
        private readonly SecureTokenStore secureStore;
        private readonly Dictionary<string, RSAParameters> signingKeys =
            new Dictionary<string, RSAParameters>(StringComparer.Ordinal);
        private readonly SemaphoreSlim tokenRefreshLock = new SemaphoreSlim(1, 1);
        private bool checkedInitialCallback;
        private const string RefreshTokenKey = "cognito.refresh_token";
        private const string GuestIdKey = "cognito.guest_id";
        private const string PendingAuthorizationKey = "cognito.pending_authorization";
        private const long PendingAuthorizationLifetimeSeconds = 600;
        private static readonly TimeSpan CallbackTimeout = TimeSpan.FromMinutes(10);

        public CognitoTokenSet CurrentTokens { get; private set; }

        public async Task<string> GetAccessTokenAsync(
            bool forceRefresh, CancellationToken cancellationToken)
        {
            string tokenBeforeWait = CurrentTokens == null ? null : CurrentTokens.access_token;
            if (!forceRefresh && HasUsableAccessToken())
                return CurrentTokens.access_token;

            await tokenRefreshLock.WaitAsync(cancellationToken);
            try
            {
                if (HasUsableAccessToken() &&
                    (!forceRefresh || !string.Equals(
                        tokenBeforeWait, CurrentTokens.access_token, StringComparison.Ordinal)))
                    return CurrentTokens.access_token;

                AccountIdentity identity = await RefreshSessionAsync(cancellationToken);
                if (identity == null || !HasUsableAccessToken())
                    throw new CognitoAuthenticationException(
                        "A Cognito access token is not available. Sign in again.");

                return CurrentTokens.access_token;
            }
            finally
            {
                tokenRefreshLock.Release();
            }
        }

        public CognitoService(CognitoConfiguration configuration, SecureTokenStore secureStore)
        {
            this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            this.secureStore = secureStore ?? throw new ArgumentNullException(nameof(secureStore));
            configuration.Validate();
        }

        public async Task<AccountIdentity> AuthorizeAsync(
            string identityProvider,
            string emailHint,
            CancellationToken cancellationToken)
        {
            string verifier = CreateRandomToken(32);
            string challenge;
            using (SHA256 sha256 = SHA256.Create())
                challenge = Base64Url(sha256.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
            string state = CreateRandomToken(32);
            string nonce = CreateRandomToken(32);
            var pendingAuthorization = new PendingAuthorization
            {
                Verifier = verifier,
                State = state,
                Nonce = nonce,
                CreatedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            secureStore.Set(PendingAuthorizationKey, JsonUtility.ToJson(pendingAuthorization));

            var query = new List<string>
            {
                Pair("client_id", configuration.ClientId),
                Pair("response_type", "code"),
                Pair("redirect_uri", configuration.RedirectUri),
                Pair("scope", "openid email profile"),
                Pair("code_challenge_method", "S256"),
                Pair("code_challenge", challenge),
                Pair("state", state),
                Pair("nonce", nonce)
            };
            if (!string.IsNullOrWhiteSpace(identityProvider))
                query.Add(Pair("identity_provider", identityProvider));
            if (!string.IsNullOrWhiteSpace(emailHint))
                query.Add(Pair("login_hint", emailHint.Trim()));

            try
            {
                Uri callback = await WaitForAuthorizationCallbackAsync(
                    configuration.NormalizedDomain + "/oauth2/authorize?" + string.Join("&", query),
                    cancellationToken);
                return await CompleteAuthorizationCallbackAsync(
                    callback, pendingAuthorization, cancellationToken);
            }
            catch
            {
                secureStore.Remove(PendingAuthorizationKey);
                throw;
            }
        }

        public async Task<AccountIdentity> TryResumePendingAuthorizationAsync(
            string callbackUrl, CancellationToken cancellationToken)
        {
            if (!IsCallbackUri(callbackUrl))
                return null;

            string serialized = secureStore.Get(PendingAuthorizationKey);
            if (string.IsNullOrWhiteSpace(serialized))
                return null;

            PendingAuthorization pending = JsonUtility.FromJson<PendingAuthorization>(serialized);
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (pending == null || string.IsNullOrWhiteSpace(pending.Verifier) ||
                string.IsNullOrWhiteSpace(pending.State) || string.IsNullOrWhiteSpace(pending.Nonce) ||
                pending.CreatedAtUnixSeconds <= 0 ||
                pending.CreatedAtUnixSeconds > now + 60 ||
                now - pending.CreatedAtUnixSeconds > PendingAuthorizationLifetimeSeconds)
            {
                secureStore.Remove(PendingAuthorizationKey);
                return null;
            }

            return await CompleteAuthorizationCallbackAsync(
                new Uri(callbackUrl), pending, cancellationToken);
        }

        public async Task<AccountIdentity> RefreshSessionAsync(CancellationToken cancellationToken)
        {
            string refreshToken = secureStore.Get(RefreshTokenKey);
            if (string.IsNullOrWhiteSpace(refreshToken))
                return null;

            var fields = new Dictionary<string, string>
            {
                { "grant_type", "refresh_token" },
                { "client_id", configuration.ClientId },
                { "refresh_token", refreshToken }
            };
            try
            {
                CognitoTokenSet tokens = await PostTokenRequestAsync(fields, cancellationToken);
                if (string.IsNullOrWhiteSpace(tokens.refresh_token))
                    tokens.refresh_token = refreshToken;
                AccountIdentity identity = await CreateIdentityAsync(tokens, null, cancellationToken);
                PersistTokenSet(tokens);
                return identity;
            }
            catch (CognitoAuthenticationException exception) when (exception.IsInvalidGrant)
            {
                secureStore.Remove(RefreshTokenKey);
                CurrentTokens = null;
                return null;
            }
        }

        public AccountIdentity RestoreGuest()
        {
            string guestId = secureStore.Get(GuestIdKey);
            return string.IsNullOrWhiteSpace(guestId)
                ? null
                : new AccountIdentity(guestId, "Guest Driver");
        }

        public AccountIdentity CreateGuest()
        {
            secureStore.Remove(RefreshTokenKey);
            secureStore.Remove(PendingAuthorizationKey);
            CurrentTokens = null;
            string guestId = "guest:" + Guid.NewGuid().ToString("N");
            secureStore.Set(GuestIdKey, guestId);
            return new AccountIdentity(guestId, "Guest Driver");
        }

        public async Task SendPasswordResetAsync(string email, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Enter the email address for this account.", nameof(email));

            var payload = new ForgotPasswordRequest
            {
                ClientId = configuration.ClientId,
                Username = email.Trim()
            };
            await SendIdentityProviderRequestAsync(
                "ForgotPassword", JsonUtility.ToJson(payload), cancellationToken);
        }

        public async Task ConfirmPasswordResetAsync(
            string email,
            string confirmationCode,
            string newPassword,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Enter the email address for this account.", nameof(email));
            if (string.IsNullOrWhiteSpace(confirmationCode))
                throw new ArgumentException("Enter the password reset code from your email.", nameof(confirmationCode));
            if (string.IsNullOrEmpty(newPassword))
                throw new ArgumentException("Enter a new password.", nameof(newPassword));

            var payload = new ConfirmForgotPasswordRequest
            {
                ClientId = configuration.ClientId,
                Username = email.Trim(),
                ConfirmationCode = confirmationCode.Trim(),
                Password = newPassword
            };
            await SendIdentityProviderRequestAsync(
                "ConfirmForgotPassword", JsonUtility.ToJson(payload), cancellationToken);
        }

        public async Task SignOutAsync(CancellationToken cancellationToken)
        {
            string refreshToken = secureStore.Get(RefreshTokenKey);
            CognitoAuthenticationException revokeFailure = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    var fields = new Dictionary<string, string>
                    {
                        { "token", refreshToken },
                        { "client_id", configuration.ClientId }
                    };
                    await SendFormRequestAsync(
                        configuration.NormalizedDomain + "/oauth2/revoke", fields, cancellationToken);
                }
            }
            catch (CognitoAuthenticationException exception)
            {
                revokeFailure = exception;
            }
            finally
            {
                secureStore.Remove(RefreshTokenKey);
                secureStore.Remove(GuestIdKey);
                secureStore.Remove(PendingAuthorizationKey);
                CurrentTokens = null;
            }

            string logoutUrl = configuration.NormalizedDomain + "/logout?" +
                               Pair("client_id", configuration.ClientId) + "&" +
                               Pair("logout_uri", configuration.LogoutUri);
            Application.OpenURL(logoutUrl);
            if (revokeFailure != null)
                throw revokeFailure;
        }

        private async Task<CognitoTokenSet> ExchangeCodeAsync(
            string authorizationCode, string verifier, CancellationToken cancellationToken)
        {
            var fields = new Dictionary<string, string>
            {
                { "grant_type", "authorization_code" },
                { "client_id", configuration.ClientId },
                { "code", authorizationCode },
                { "redirect_uri", configuration.RedirectUri },
                { "code_verifier", verifier }
            };
            return await PostTokenRequestAsync(fields, cancellationToken);
        }

        private async Task<AccountIdentity> CompleteAuthorizationCallbackAsync(
            Uri callback, PendingAuthorization pending, CancellationToken cancellationToken)
        {
            try
            {
                Dictionary<string, string> callbackValues = ParseQuery(callback.Query);
                if (!callbackValues.TryGetValue("state", out string returnedState) ||
                    !FixedTimeEquals(pending.State, returnedState))
                    throw new CognitoAuthenticationException("The Cognito callback state did not match.");

                if (callbackValues.TryGetValue("error", out string error))
                {
                    callbackValues.TryGetValue("error_description", out string description);
                    throw new CognitoAuthenticationException(
                        "Cognito authorization failed: " + error +
                        (string.IsNullOrWhiteSpace(description) ? string.Empty : " (" + description + ")"));
                }
                if (!callbackValues.TryGetValue("code", out string authorizationCode) ||
                    string.IsNullOrWhiteSpace(authorizationCode))
                    throw new CognitoAuthenticationException("Cognito returned no authorization code.");

                CognitoTokenSet tokens = await ExchangeCodeAsync(
                    authorizationCode, pending.Verifier, cancellationToken);
                AccountIdentity identity = await CreateIdentityAsync(
                    tokens, pending.Nonce, cancellationToken);
                PersistTokenSet(tokens);
                return identity;
            }
            finally
            {
                secureStore.Remove(PendingAuthorizationKey);
            }
        }

        private async Task<CognitoTokenSet> PostTokenRequestAsync(
            IDictionary<string, string> fields, CancellationToken cancellationToken)
        {
            using (var request = new UnityWebRequest(
                       configuration.NormalizedDomain + "/oauth2/token", UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(EncodeForm(fields)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
                request.SetRequestHeader("Accept", "application/json");
                await SendAsync(request, cancellationToken);

                CognitoTokenSet tokens = JsonUtility.FromJson<CognitoTokenSet>(request.downloadHandler.text);
                if (tokens == null || string.IsNullOrWhiteSpace(tokens.id_token) ||
                    string.IsNullOrWhiteSpace(tokens.access_token) || tokens.expires_in <= 0)
                    throw new CognitoAuthenticationException("Cognito returned an incomplete OAuth token response.");
                tokens.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(tokens.expires_in);
                CurrentTokens = tokens;
                return tokens;
            }
        }

        private async Task SendIdentityProviderRequestAsync(
            string action, string payload, CancellationToken cancellationToken)
        {
            using (var request = new UnityWebRequest(
                       configuration.IdentityProviderEndpoint, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/x-amz-json-1.1");
                request.SetRequestHeader("X-Amz-Target", "AWSCognitoIdentityProviderService." + action);
                request.SetRequestHeader("Accept", "application/json");
                await SendAsync(request, cancellationToken);
            }
        }

        private async Task SendFormRequestAsync(
            string url, IDictionary<string, string> fields, CancellationToken cancellationToken)
        {
            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(EncodeForm(fields)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
                request.SetRequestHeader("Accept", "application/json");
                await SendAsync(request, cancellationToken);
            }
        }

        private static async Task SendAsync(UnityWebRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            var completion = new TaskCompletionSource<bool>();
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
            if (request.result != UnityWebRequest.Result.Success)
                throw CognitoAuthenticationException.FromResponse(
                    request.responseCode,
                    request.downloadHandler == null ? string.Empty : request.downloadHandler.text,
                    request.error);
        }

        private async Task<Uri> WaitForAuthorizationCallbackAsync(
            string authorizationUrl, CancellationToken cancellationToken)
        {
            var callbackCompletion = new TaskCompletionSource<string>();
            Action<string> handler = url => callbackCompletion.TrySetResult(url);
            Application.deepLinkActivated += handler;
            try
            {
                if (!checkedInitialCallback)
                {
                    checkedInitialCallback = true;
                    if (!string.IsNullOrWhiteSpace(Application.absoluteURL) &&
                        IsCallbackUri(Application.absoluteURL))
                        handler(Application.absoluteURL);
                }

                if (!callbackCompletion.Task.IsCompleted)
                    Application.OpenURL(authorizationUrl);

                Task timeout = Task.Delay(CallbackTimeout, cancellationToken);
                Task completed = await Task.WhenAny(callbackCompletion.Task, timeout);
                cancellationToken.ThrowIfCancellationRequested();
                if (completed != callbackCompletion.Task)
                    throw new TimeoutException("Timed out waiting for the Cognito sign-in callback.");

                string callbackUrl = await callbackCompletion.Task;
                if (!Uri.TryCreate(callbackUrl, UriKind.Absolute, out Uri callbackUri) ||
                    !IsCallbackUri(callbackUrl))
                    throw new CognitoAuthenticationException("Cognito returned an invalid callback URL.");
                return callbackUri;
            }
            finally
            {
                Application.deepLinkActivated -= handler;
            }
        }

        public Task<AccountIdentity> SignInWithGoogleAsync(CancellationToken cancellationToken)
        {
            return AuthorizeAsync(configuration.GoogleProviderName, null, cancellationToken);
        }

        private async Task<AccountIdentity> CreateIdentityAsync(
            CognitoTokenSet tokens, string expectedNonce, CancellationToken cancellationToken)
        {
            string[] parts = tokens.id_token.Split('.');
            if (parts.Length != 3)
                throw new CognitoAuthenticationException("Cognito returned a malformed ID token.");

            JwtHeader header;
            JwtClaims claims;
            try
            {
                header = JsonUtility.FromJson<JwtHeader>(
                    Encoding.UTF8.GetString(FromBase64Url(parts[0])));
                claims = JsonUtility.FromJson<JwtClaims>(
                    Encoding.UTF8.GetString(FromBase64Url(parts[1])));
            }
            catch (Exception exception) when (exception is FormatException || exception is ArgumentException)
            {
                throw new CognitoAuthenticationException("Cognito returned an unreadable ID token.", exception);
            }

            if (header == null || header.alg != "RS256" || string.IsNullOrWhiteSpace(header.kid))
                throw new CognitoAuthenticationException("Cognito returned an unsupported ID token signature.");
            if (claims == null || string.IsNullOrWhiteSpace(claims.sub) ||
                claims.token_use != "id" || claims.aud != configuration.ClientId)
                throw new CognitoAuthenticationException("The Cognito ID token claims are invalid.");
            if (claims.exp <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                throw new CognitoAuthenticationException("Cognito returned an expired ID token.");
            if (!string.IsNullOrEmpty(expectedNonce) && !FixedTimeEquals(expectedNonce, claims.nonce))
                throw new CognitoAuthenticationException("The Cognito ID token nonce did not match.");
            if (!await VerifyIdTokenSignatureAsync(header, claims.iss, parts, cancellationToken))
                throw new CognitoAuthenticationException("The Cognito ID token signature could not be verified.");

            string displayName = string.IsNullOrWhiteSpace(claims.name) ? claims.email : claims.name;
            return new AccountIdentity(claims.sub, displayName, claims.email);
        }

        private async Task<bool> VerifyIdTokenSignatureAsync(
            JwtHeader header, string issuer, string[] tokenParts, CancellationToken cancellationToken)
        {
            if (!Uri.TryCreate(issuer, UriKind.Absolute, out Uri issuerUri) ||
                issuerUri.Scheme != Uri.UriSchemeHttps ||
                !string.Equals(
                    issuerUri.Host,
                    "cognito-idp." + configuration.Region + ".amazonaws.com",
                    StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrEmpty(issuerUri.AbsolutePath) ||
                issuerUri.AbsolutePath == "/")
                throw new CognitoAuthenticationException("The Cognito ID token issuer is invalid.");
            string poolId = issuerUri.AbsolutePath.Trim('/');
            if (!poolId.StartsWith(configuration.Region + "_", StringComparison.Ordinal) ||
                poolId.IndexOf('/') >= 0)
                throw new CognitoAuthenticationException("The Cognito ID token is for an unexpected user pool.");

            if (!signingKeys.TryGetValue(header.kid, out RSAParameters signingKey))
            {
                string jwksUrl = issuer.TrimEnd('/') + "/.well-known/jwks.json";
                string json;
                using (var request = UnityWebRequest.Get(jwksUrl))
                {
                    await SendAsync(request, cancellationToken);
                    json = request.downloadHandler.text;
                }

                JwkSet keySet = JsonUtility.FromJson<JwkSet>(json);
                if (keySet == null || keySet.keys == null)
                    throw new CognitoAuthenticationException("Cognito returned an invalid signing-key set.");

                bool found = false;
                foreach (Jwk key in keySet.keys)
                {
                    if (key.kid != header.kid || key.kty != "RSA")
                        continue;
                    signingKey = new RSAParameters
                    {
                        Modulus = FromBase64Url(key.n),
                        Exponent = FromBase64Url(key.e)
                    };
                    signingKeys[header.kid] = signingKey;
                    found = true;
                    break;
                }
                if (!found)
                    throw new CognitoAuthenticationException("No Cognito signing key matched the ID token.");
            }

            byte[] signedData = Encoding.ASCII.GetBytes(tokenParts[0] + "." + tokenParts[1]);
            byte[] signature = FromBase64Url(tokenParts[2]);
            using (RSA rsa = RSA.Create())
            {
                rsa.ImportParameters(signingKey);
                return rsa.VerifyData(
                    signedData, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
        }

        private void PersistTokenSet(CognitoTokenSet tokens)
        {
            if (!string.IsNullOrWhiteSpace(tokens.refresh_token))
                secureStore.Set(RefreshTokenKey, tokens.refresh_token);
            CurrentTokens = tokens;
        }

        private bool HasUsableAccessToken()
        {
            return CurrentTokens != null &&
                   !string.IsNullOrWhiteSpace(CurrentTokens.access_token) &&
                   CurrentTokens.ExpiresAtUtc > DateTime.UtcNow.AddSeconds(60);
        }

        private bool IsCallbackUri(string value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out Uri candidate) &&
                   Uri.TryCreate(configuration.RedirectUri, UriKind.Absolute, out Uri expected) &&
                   string.Equals(candidate.Scheme, expected.Scheme, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(candidate.Host, expected.Host, StringComparison.OrdinalIgnoreCase) &&
                   candidate.Port == expected.Port &&
                   string.IsNullOrEmpty(candidate.UserInfo) &&
                   string.IsNullOrEmpty(candidate.Fragment) &&
                   string.Equals(candidate.AbsolutePath, expected.AbsolutePath, StringComparison.Ordinal);
        }

        private static Dictionary<string, string> ParseQuery(string query)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string field in query.TrimStart('?').Split('&'))
            {
                if (string.IsNullOrEmpty(field))
                    continue;
                int separator = field.IndexOf('=');
                string key = Uri.UnescapeDataString(separator < 0 ? field : field.Substring(0, separator));
                string value = separator < 0
                    ? string.Empty
                    : Uri.UnescapeDataString(field.Substring(separator + 1).Replace("+", " "));
                values[key] = value;
            }
            return values;
        }

        private static string EncodeForm(IDictionary<string, string> fields)
        {
            var encoded = new List<string>(fields.Count);
            foreach (KeyValuePair<string, string> field in fields)
                encoded.Add(Pair(field.Key, field.Value));
            return string.Join("&", encoded);
        }

        private static string Pair(string key, string value)
        {
            return Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(value ?? string.Empty);
        }

        private static string CreateRandomToken(int byteCount)
        {
            byte[] random = new byte[byteCount];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
                generator.GetBytes(random);
            return Base64Url(random);
        }

        private static string Base64Url(byte[] value)
        {
            return Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private static byte[] FromBase64Url(string value)
        {
            string base64 = value.Replace('-', '+').Replace('_', '/');
            switch (base64.Length % 4)
            {
                case 2: base64 += "=="; break;
                case 3: base64 += "="; break;
                case 1: throw new FormatException("Invalid Base64URL value.");
            }
            return Convert.FromBase64String(base64);
        }

        private static bool FixedTimeEquals(string left, string right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;
            int difference = 0;
            for (int i = 0; i < left.Length; i++)
                difference |= left[i] ^ right[i];
            return difference == 0;
        }

        [Serializable]
        private sealed class PendingAuthorization
        {
            public string Verifier;
            public string State;
            public string Nonce;
            public long CreatedAtUnixSeconds;
        }

        [Serializable]
        private sealed class JwtHeader
        {
            public string alg;
            public string kid;
        }

        [Serializable]
        private sealed class JwtClaims
        {
            public string sub;
            public string email;
            public string name;
            public string nonce;
            public string iss;
            public string aud;
            public string token_use;
            public long exp;
        }

        [Serializable]
        private sealed class JwkSet
        {
            public Jwk[] keys;
        }

        [Serializable]
        private sealed class Jwk
        {
            public string kid;
            public string kty;
            public string n;
            public string e;
        }

        [Serializable]
        private sealed class ForgotPasswordRequest
        {
            public string ClientId;
            public string Username;
        }

        [Serializable]
        private sealed class ConfirmForgotPasswordRequest
        {
            public string ClientId;
            public string Username;
            public string ConfirmationCode;
            public string Password;
        }
    }

    public sealed class CognitoAuthenticationException : Exception
    {
        public bool IsInvalidGrant { get; private set; }

        public CognitoAuthenticationException(string message, Exception innerException = null)
            : base(message, innerException)
        {
        }

        public static CognitoAuthenticationException FromResponse(
            long statusCode, string response, string transportError)
        {
            string message = "Cognito request failed (HTTP " + statusCode + ").";
            bool invalidGrant = false;
            if (!string.IsNullOrWhiteSpace(response))
            {
                try
                {
                    CognitoError error = JsonUtility.FromJson<CognitoError>(response);
                    if (error != null)
                    {
                        if (!string.IsNullOrWhiteSpace(error.message))
                            message = error.message;
                        string code = error.__type ?? error.code;
                        if (string.IsNullOrWhiteSpace(code))
                            code = error.error;
                        invalidGrant = code != null &&
                                       (code.IndexOf("invalid_grant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        code.IndexOf("NotAuthorized", StringComparison.OrdinalIgnoreCase) >= 0);
                    }
                }
                catch (ArgumentException)
                {
                    message += " " + response;
                }
            }
            else if (!string.IsNullOrWhiteSpace(transportError))
            {
                message += " " + transportError;
            }

            return new CognitoAuthenticationException(message) { IsInvalidGrant = invalidGrant };
        }

        [Serializable]
        private sealed class CognitoError
        {
            public string message;
            public string __type;
            public string code;
            public string error;
        }
    }
}