using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Threading;
using SecureGuard.Crypto;

namespace SecureGuard;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private const int RecentFileLimit = 8;
    private readonly VaultManager _vaultManager = new();
    private readonly AsyncCommand _encryptCommand;
    private readonly AsyncCommand _decryptCommand;
    private string _filePath = string.Empty;
    private string? _selectedRecentFile;
    private string _outputFolder = string.Empty;
    private string _secretKey = string.Empty;
    private string _statusText = "Ready.";
    private double _progressValue;
    private bool _showSecretKey;
    private bool _allowOverwrite;
    private bool _preserveTimestamps = true;
    private bool _isBusy;

    public MainWindowViewModel()
    {
        _encryptCommand = new AsyncCommand(() => RunAsync(CryptoMode.Encrypt), () => !_isBusy);
        _decryptCommand = new AsyncCommand(() => RunAsync(CryptoMode.Decrypt), () => !_isBusy);
        LoadRecentFiles();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<string> RecentFiles { get; } = new();

    public string FilePath
    {
        get => _filePath;
        set
        {
            if (SetField(ref _filePath, value))
                SelectedRecentFile = RecentFiles.FirstOrDefault(file => string.Equals(file, value, StringComparison.OrdinalIgnoreCase));
        }
    }

    public string? SelectedRecentFile
    {
        get => _selectedRecentFile;
        set
        {
            if (!SetField(ref _selectedRecentFile, value) || string.IsNullOrWhiteSpace(value))
                return;

            if (!string.Equals(FilePath, value, StringComparison.OrdinalIgnoreCase))
                FilePath = value;
        }
    }

    public string OutputFolder
    {
        get => _outputFolder;
        set => SetField(ref _outputFolder, value);
    }

    public string SecretKey
    {
        get => _secretKey;
        set
        {
            if (SetField(ref _secretKey, value))
                OnPropertyChanged(nameof(PasswordStrengthText));
        }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public double ProgressValue
    {
        get => _progressValue;
        set => SetField(ref _progressValue, value);
    }

    public bool ShowSecretKey
    {
        get => _showSecretKey;
        set
        {
            if (SetField(ref _showSecretKey, value))
                OnPropertyChanged(nameof(HideSecretKey));
        }
    }

    public bool HideSecretKey => !ShowSecretKey;

    public bool AllowOverwrite
    {
        get => _allowOverwrite;
        set => SetField(ref _allowOverwrite, value);
    }

    public bool PreserveTimestamps
    {
        get => _preserveTimestamps;
        set => SetField(ref _preserveTimestamps, value);
    }

    public string BusyText => _isBusy ? "Working..." : string.Empty;
    public string PasswordStrengthText => $"Password strength: {GetPasswordStrength(SecretKey)}";

    public AsyncCommand EncryptCommand => _encryptCommand;
    public AsyncCommand DecryptCommand => _decryptCommand;

    public void SetPickedFile(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            FilePath = path;
    }

    public void SetPickedOutputFolder(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            OutputFolder = path;
    }

    private async Task RunAsync(CryptoMode mode)
    {
        if (_isBusy)
            return;

        if (string.IsNullOrWhiteSpace(FilePath))
        {
            StatusText = "Error: Please provide a file path.";
            return;
        }

        if (!File.Exists(FilePath))
        {
            StatusText = $"Error: File not found: {FilePath}";
            return;
        }

        if (string.IsNullOrWhiteSpace(SecretKey))
        {
            StatusText = "Error: Please provide a secret key/password.";
            return;
        }

        try
        {
            _isBusy = true;
            ProgressValue = 0;
            OnPropertyChanged(nameof(BusyText));
            _encryptCommand.NotifyCanExecuteChanged();
            _decryptCommand.NotifyCanExecuteChanged();

            var options = new CryptoOptions
            {
                OutputFolder = OutputFolder,
                AllowOverwrite = AllowOverwrite,
                PreserveTimestamps = PreserveTimestamps,
                Progress = new Progress<double>(value => Dispatcher.UIThread.Post(() => ProgressValue = value)),
            };

            var result = await _vaultManager.ProcessAsync(FilePath, SecretKey, mode, options, CancellationToken.None);
            StatusText = result.Success
                ? $"Success: {result.Message}\nOutput: {result.OutputPath}\nBytes: {result.BytesProcessed}\nDuration: {result.DurationMs} ms"
                : $"Error: {result.Message}";

            if (result.Success)
                AddRecentFile(FilePath);
        }
        finally
        {
            _isBusy = false;
            OnPropertyChanged(nameof(BusyText));
            _encryptCommand.NotifyCanExecuteChanged();
            _decryptCommand.NotifyCanExecuteChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        if (propertyName is nameof(_isBusy))
            OnPropertyChanged(nameof(BusyText));
        return true;
    }

    private void AddRecentFile(string path)
    {
        var existing = RecentFiles.FirstOrDefault(file => string.Equals(file, path, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            RecentFiles.Remove(existing);

        RecentFiles.Insert(0, path);
        while (RecentFiles.Count > RecentFileLimit)
            RecentFiles.RemoveAt(RecentFiles.Count - 1);

        SaveRecentFiles();
        SelectedRecentFile = path;
    }

    private void LoadRecentFiles()
    {
        var path = GetRecentFilesPath();
        if (!File.Exists(path))
            return;

        foreach (var file in File.ReadLines(path).Where(File.Exists).Take(RecentFileLimit))
            RecentFiles.Add(file);
    }

    private void SaveRecentFiles()
    {
        var path = GetRecentFilesPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllLines(path, RecentFiles);
    }

    private static string GetRecentFilesPath()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(folder, "SecureGuard", "recent-files.txt");
    }

    private static string GetPasswordStrength(string password)
    {
        if (string.IsNullOrEmpty(password))
            return "None";

        var score = 0;
        if (password.Length >= 8)
            score++;
        if (password.Length >= 12)
            score++;
        if (password.Any(char.IsUpper) && password.Any(char.IsLower))
            score++;
        if (password.Any(char.IsDigit))
            score++;
        if (password.Any(ch => !char.IsLetterOrDigit(ch)))
            score++;

        return score switch
        {
            <= 1 => "Weak",
            2 or 3 => "Medium",
            4 => "Strong",
            _ => "Very strong",
        };
    }
}

public sealed class AsyncCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool> _canExecute;

    public AsyncCommand(Func<Task> execute, Func<bool> canExecute)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute();

    public async void Execute(object? parameter)
    {
        await _execute();
        NotifyCanExecuteChanged();
    }

    public void NotifyCanExecuteChanged()
        => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
