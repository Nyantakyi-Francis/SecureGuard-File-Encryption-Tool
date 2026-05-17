# Overview

SecureGuard is a lightweight desktop file-encryption utility that focuses on practical, real-world cryptography and clean Object-Oriented design. The goal of this project is to deepen my C# skills by building a complete app end-to-end: a GUI, a small crypto core library, and robust file I/O with solid error handling.

The application encrypts and decrypts files using AES-256. Users provide a file path and a password, then SecureGuard produces an encrypted `.locked` file or decrypts a `.locked` file back to the original.

I wrote this software to practice professional C# patterns such as abstraction, inheritance, structs, async streaming I/O, and event-driven UI state. The cryptographic logic is separated from the interface so future algorithms can be added without changing the app workflow.

[Software Demo Video](youtube.com/watch?v=OmgsDvMmlig&feature=youtu.be)

# Features

- Encrypts files into `.locked` outputs and decrypts them with the same password.
- Supports drag-and-drop file selection, file browsing, and recent file history.
- Shows a progress bar while large files are processed in chunks.
- Includes a password strength label and a show password toggle.
- Lets the user choose an output folder, block accidental overwrites, or intentionally overwrite existing output.
- Preserves source file timestamps on encrypted/decrypted output files.

# Development Environment

Tools:
- Visual Studio Code
- .NET SDK (recommended: .NET 8)
- Avalonia UI (XAML)
- Windows Desktop Runtime

Language/Libraries:
- C# (.NET)
- `System.IO` for streaming file access
- `System.Security.Cryptography` for AES + SHA-256 key derivation
- Avalonia (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`) for the cross-platform GUI

Build/Run:
- `dotnet restore`
- `dotnet build`
- `dotnet run --project src/SecureGuard`

# Useful Websites

- [Avalonia Documentation](https://docs.avaloniaui.net/)
- [Microsoft: AES Class (System.Security.Cryptography)](https://learn.microsoft.com/dotnet/api/system.security.cryptography.aes)
- [Microsoft: CryptoStream Class](https://learn.microsoft.com/dotnet/api/system.security.cryptography.cryptostream)
- [Microsoft: SHA256 Class](https://learn.microsoft.com/dotnet/api/system.security.cryptography.sha256)
- [Microsoft: FileStream Class](https://learn.microsoft.com/dotnet/api/system.io.filestream)

# Future Work

- Use a salted KDF such as PBKDF2 or Argon2 instead of raw SHA-256 for stronger password-based keys.
- Add automated tests for encryption/decryption round trips and overwrite behavior.
- Add cancel support for long-running file operations.

