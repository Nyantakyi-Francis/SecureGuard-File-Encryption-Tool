using System;

namespace SecureGuard.Crypto;

public sealed class CryptoOptions
{
    public string? OutputFolder { get; init; }
    public bool AllowOverwrite { get; init; }
    public bool PreserveTimestamps { get; init; } = true;
    public IProgress<double>? Progress { get; init; }
}

