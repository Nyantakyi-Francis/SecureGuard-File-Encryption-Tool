using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SecureGuard.Crypto;

public sealed class AesCipher : CipherBase
{
    private const int IvSizeBytes = 16;
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("SGFT1");

    public override async Task<CryptoResult> ProcessAsync(
        string sourcePath,
        string password,
        CryptoMode mode,
        CryptoOptions options,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            options.Progress?.Report(0);
            var outputPath = GetOutputPath(sourcePath, mode, options.OutputFolder);

            if (mode == CryptoMode.Decrypt && string.Equals(sourcePath, outputPath, StringComparison.OrdinalIgnoreCase))
                return new CryptoResult(false, sourcePath, outputPath, 0, 0, "Refusing to overwrite source file.");

            if (File.Exists(outputPath) && !options.AllowOverwrite)
                return new CryptoResult(false, sourcePath, outputPath, 0, 0, "Output file already exists. Enable overwrite or choose another output folder.");

            var key = DeriveKey(password);

            await using var input = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            await using var output = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
            var inputLength = input.Length;

            if (mode == CryptoMode.Encrypt)
            {
                using var aes = CreateAes(key, iv: null);
                var iv = aes.IV;
                await output.WriteAsync(Magic, cancellationToken);
                await output.WriteAsync(iv, cancellationToken);

                await using var cryptoStream = new CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write, leaveOpen: true);
                var bytes = await CopyAsync(input, cryptoStream, inputLength, options.Progress, cancellationToken);
                await cryptoStream.FlushAsync(cancellationToken);

                stopwatch.Stop();
                ApplyTimestamps(sourcePath, outputPath, options.PreserveTimestamps);
                options.Progress?.Report(100);
                return new CryptoResult(true, sourcePath, outputPath, bytes, stopwatch.ElapsedMilliseconds, "File encrypted.");
            }
            else
            {
                var header = new byte[Magic.Length + IvSizeBytes];
                await ReadExactlyAsync(input, header, cancellationToken);

                for (var i = 0; i < Magic.Length; i++)
                {
                    if (header[i] != Magic[i])
                        return new CryptoResult(false, sourcePath, outputPath, 0, 0, "This file is not a SecureGuard .locked file.");
                }

                var iv = new byte[IvSizeBytes];
                Array.Copy(header, Magic.Length, iv, 0, IvSizeBytes);

                using var aes = CreateAes(key, iv);
                await using var cryptoStream = new CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read, leaveOpen: true);
                var payloadLength = Math.Max(0, inputLength - header.Length);
                var bytes = await CopyAsync(cryptoStream, output, payloadLength, options.Progress, cancellationToken);

                stopwatch.Stop();
                ApplyTimestamps(sourcePath, outputPath, options.PreserveTimestamps);
                options.Progress?.Report(100);
                return new CryptoResult(true, sourcePath, outputPath, bytes, stopwatch.ElapsedMilliseconds, "File decrypted.");
            }
        }
        catch (CryptographicException)
        {
            stopwatch.Stop();
            return new CryptoResult(false, sourcePath, string.Empty, 0, stopwatch.ElapsedMilliseconds, "Decryption failed. Incorrect password or corrupt file.");
        }
        catch (EndOfStreamException)
        {
            stopwatch.Stop();
            return new CryptoResult(false, sourcePath, string.Empty, 0, stopwatch.ElapsedMilliseconds, "Invalid or corrupt file header.");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new CryptoResult(false, sourcePath, string.Empty, 0, stopwatch.ElapsedMilliseconds, ex.Message);
        }
    }

    private static string GetOutputPath(string sourcePath, CryptoMode mode, string? outputFolder)
    {
        var folder = string.IsNullOrWhiteSpace(outputFolder)
            ? Path.GetDirectoryName(sourcePath) ?? string.Empty
            : outputFolder;

        var fileName = mode == CryptoMode.Encrypt
            ? $"{Path.GetFileName(sourcePath)}.locked"
            : GetDecryptedFileName(sourcePath);

        return Path.Combine(folder, fileName);
    }

    private static string GetDecryptedFileName(string sourcePath)
    {
        if (sourcePath.EndsWith(".locked", StringComparison.OrdinalIgnoreCase))
            return Path.GetFileName(sourcePath[..^".locked".Length]);
        return $"{Path.GetFileName(sourcePath)}.unlocked";
    }

    private static byte[] DeriveKey(string password)
    {
        var bytes = Encoding.UTF8.GetBytes(password);
        return SHA256.HashData(bytes);
    }

    private static Aes CreateAes(byte[] key, byte[]? iv)
    {
        var aes = Aes.Create();
        aes.KeySize = 256;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = key;
        if (iv is null)
            aes.GenerateIV();
        else
            aes.IV = iv;
        return aes;
    }

    private static async Task<long> CopyAsync(
        Stream input,
        Stream output,
        long expectedBytes,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[1024 * 1024];
        long total = 0;
        while (true)
        {
            var read = await input.ReadAsync(buffer, cancellationToken);
            if (read <= 0)
                break;
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            total += read;
            if (expectedBytes > 0)
                progress?.Report(Math.Min(99, total * 100d / expectedBytes));
        }

        return total;
    }

    private static void ApplyTimestamps(string sourcePath, string outputPath, bool preserveTimestamps)
    {
        if (!preserveTimestamps)
            return;

        File.SetCreationTimeUtc(outputPath, File.GetCreationTimeUtc(sourcePath));
        File.SetLastWriteTimeUtc(outputPath, File.GetLastWriteTimeUtc(sourcePath));
        File.SetLastAccessTimeUtc(outputPath, File.GetLastAccessTimeUtc(sourcePath));
    }

    private static async Task ReadExactlyAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, buffer.Length - offset), cancellationToken);
            if (read <= 0)
                throw new EndOfStreamException();
            offset += read;
        }
    }
}
