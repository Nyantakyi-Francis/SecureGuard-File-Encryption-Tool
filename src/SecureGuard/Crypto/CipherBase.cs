using System.Threading;
using System.Threading.Tasks;

namespace SecureGuard.Crypto;

public abstract class CipherBase
{
    public abstract Task<CryptoResult> ProcessAsync(
        string sourcePath,
        string password,
        CryptoMode mode,
        CryptoOptions options,
        CancellationToken cancellationToken);
}
