using System.Threading;
using System.Threading.Tasks;

namespace TamilNaduBusSimulator.CloudSave
{
    public interface IAccessTokenProvider
    {
        string PlayerId { get; }
        Task<string> GetAccessTokenAsync(bool forceRefresh, CancellationToken cancellationToken);
    }
}
