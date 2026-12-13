using System.Threading;
using System.Threading.Tasks;

namespace TamilNaduBusSimulator.Services
{
    public sealed class AccountIdentity
    {
        public string UserId { get; private set; }
        public string DisplayName { get; private set; }
        public string Email { get; private set; }

        public AccountIdentity(string userId, string displayName, string email = null)
        {
            UserId = userId;
            DisplayName = displayName;
            Email = email;
        }
    }

    public interface IAuthenticationService
    {
        Task<AccountIdentity> SignInAsGuestAsync(CancellationToken cancellationToken);
        Task<AccountIdentity> SignUpWithEmailAsync(string email, string password, CancellationToken cancellationToken);
        Task<AccountIdentity> SignInWithEmailAsync(string email, string password, CancellationToken cancellationToken);
        Task SendPasswordResetAsync(string email, CancellationToken cancellationToken);
        Task SignOutAsync(CancellationToken cancellationToken);
    }

    public interface ICloudSaveService
    {
        Task SaveAsync(string userId, string json, CancellationToken cancellationToken);
        Task<string> LoadAsync(string userId, CancellationToken cancellationToken);
    }

    public interface IIdentityProvider
    {
        Task<string> GetProviderCredentialAsync(CancellationToken cancellationToken);
    }
}
