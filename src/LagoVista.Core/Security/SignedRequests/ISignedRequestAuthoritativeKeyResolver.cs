using System.Threading;
using System.Threading.Tasks;

namespace LagoVista.Core.Security
{
    /// <summary>Request-scoped asynchronous key source. A claimed caller is authoritative:
    /// a missing key denies validation rather than falling back to the shared key set.
    /// This contract does not grant endpoint authorization.</summary>
    public interface ISignedRequestAuthoritativeKeyResolver
    {
        bool HandlesCaller(string callerId);
        Task<SignedRequestValidationKey> ResolveAsync(string callerId, string keyId, string algorithm,
            CancellationToken cancellationToken);
    }
}
