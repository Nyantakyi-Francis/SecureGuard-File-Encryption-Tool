using System.Threading;
using System.Threading.Tasks;
using SecureGuard.Crypto;

namespace SecureGuard;

public sealed class VaultManager
{
    private readonly CipherBase _cipher;

    public VaultManager()
    {
        _cipher = new AesCipher();
    }

    public Task<CryptoResult> ProcessAsync(
        string sourcePath,
        string password,
        CryptoMode mode,
        CryptoOptions options,
        CancellationToken cancellationToken)
    {
        return _cipher.ProcessAsync(sourcePath, password, mode, options, cancellationToken);
    }
}
