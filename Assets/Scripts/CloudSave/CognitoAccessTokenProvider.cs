using System;
using System.Threading;
using System.Threading.Tasks;
using TamilNaduBusSimulator.Auth;

namespace TamilNaduBusSimulator.CloudSave
{
    public sealed class CognitoAccessTokenProvider : IAccessTokenProvider
    {
        private readonly AuthManager authManager;

        public CognitoAccessTokenProvider(AuthManager authManager)
        {
            this.authManager = authManager ?? throw new ArgumentNullException(nameof(authManager));
        }

        public string PlayerId
        {
            get
            {
                return authManager.CurrentIdentity == null
                    ? null
                    : authManager.CurrentIdentity.UserId;
            }
        }

        public Task<string> GetAccessTokenAsync(
            bool forceRefresh, CancellationToken cancellationToken)
        {
            if (authManager.CurrentIdentity == null ||
                string.IsNullOrWhiteSpace(authManager.CurrentIdentity.UserId) ||
                authManager.CurrentIdentity.UserId.StartsWith("guest:", StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "A signed-in Cognito user is required for cloud save access.");

            return authManager.GetAccessTokenAsync(forceRefresh, cancellationToken);
        }
    }
}
