using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;

namespace SecureGuard;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DropEvent, DropFile);
        AddHandler(DragDrop.DragOverEvent, DragOverFile);

        this.FindControl<Button>("BrowseFileButton")!.Click += BrowseFile;
        this.FindControl<Button>("ChooseFolderButton")!.Click += ChooseFolder;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void DragOverFile(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.Data.Contains(DataFormats.Files)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private void DropFile(object? sender, DragEventArgs e)
    {
        var file = e.Data.GetFiles()?.FirstOrDefault();
        var path = file?.TryGetLocalPath();
        if (DataContext is MainWindowViewModel viewModel)
            viewModel.SetPickedFile(path);
    }

    private async void BrowseFile(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Select a file",
        });

        var path = files.Count > 0 ? files[0].TryGetLocalPath() : null;
        if (DataContext is MainWindowViewModel viewModel)
            viewModel.SetPickedFile(path);
    }

    private async void ChooseFolder(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Choose output folder",
        });

        var path = folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        if (DataContext is MainWindowViewModel viewModel)
            viewModel.SetPickedOutputFolder(path);
    }
}

