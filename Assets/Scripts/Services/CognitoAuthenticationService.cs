using System;
using System.Threading;
using System.Threading.Tasks;
using TamilNaduBusSimulator.Auth;
using TamilNaduBusSimulator.Infrastructure;

namespace TamilNaduBusSimulator.Services
{
    public sealed class CognitoAuthenticationService : IAuthenticationService
    {
        private readonly CognitoService cognito;

        public CognitoAuthenticationService(CognitoConfiguration configuration, SecureTokenStore secureTokenStore)
        {
            cognito = new CognitoService(configuration, secureTokenStore);
        }

        public Task<AccountIdentity> SignInAsGuestAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(cognito.CreateGuest());
        }

        public Task<AccountIdentity> SignUpWithEmailAsync(
            string email, string password, CancellationToken cancellationToken)
        {
            ValidateEmail(email);
            cancellationToken.ThrowIfCancellationRequested();

            // Credentials are entered only on Cognito's system-browser Hosted UI.
            return cognito.AuthorizeAsync(null, email, cancellationToken);
        }

        public Task<AccountIdentity> SignInWithEmailAsync(
            string email, string password, CancellationToken cancellationToken)
        {
            ValidateEmail(email);
            cancellationToken.ThrowIfCancellationRequested();

            // The password parameter is intentionally not transmitted by the game client.
            return cognito.AuthorizeAsync(null, email, cancellationToken);
        }

        public Task SendPasswordResetAsync(string email, CancellationToken cancellationToken)
        {
            return cognito.SendPasswordResetAsync(email, cancellationToken);
        }

        public Task SignOutAsync(CancellationToken cancellationToken)
        {
            return cognito.SignOutAsync(cancellationToken);
        }

        public Task<AccountIdentity> SignInWithGoogleAsync(CancellationToken cancellationToken)
        {
            return cognito.SignInWithGoogleAsync(cancellationToken);
        }

        public async Task<AccountIdentity> RestoreSessionAsync(CancellationToken cancellationToken)
        {
            AccountIdentity callbackIdentity = await cognito.TryResumePendingAuthorizationAsync(
                UnityEngine.Application.absoluteURL, cancellationToken);
            if (callbackIdentity != null)
                return callbackIdentity;

            AccountIdentity identity = await cognito.RefreshSessionAsync(cancellationToken);
            return identity ?? cognito.RestoreGuest();
        }

        public Task ConfirmPasswordResetAsync(
            string email, string confirmationCode, string newPassword, CancellationToken cancellationToken)
        {
            return cognito.ConfirmPasswordResetAsync(
                email, confirmationCode, newPassword, cancellationToken);
        }

        public Task<string> GetAccessTokenAsync(
            bool forceRefresh, CancellationToken cancellationToken)
        {
            return cognito.GetAccessTokenAsync(forceRefresh, cancellationToken);
        }

        private static void ValidateEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                !email.Contains("@") ||
                email.TrimStart().StartsWith("@", StringComparison.Ordinal))
                throw new ArgumentException("Enter a valid email address.", nameof(email));
        }
    }
}
