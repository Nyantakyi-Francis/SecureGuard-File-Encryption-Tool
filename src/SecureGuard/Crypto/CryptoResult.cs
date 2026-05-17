namespace SecureGuard.Crypto;

public readonly struct CryptoResult
{
    public CryptoResult(
        bool success,
        string sourcePath,
        string outputPath,
        long bytesProcessed,
        long durationMs,
        string message)
    {
        Success = success;
        SourcePath = sourcePath;
        OutputPath = outputPath;
        BytesProcessed = bytesProcessed;
        DurationMs = durationMs;
        Message = message;
    }

    public bool Success { get; }
    public string SourcePath { get; }
    public string OutputPath { get; }
    public long BytesProcessed { get; }
    public long DurationMs { get; }
    public string Message { get; }
}

