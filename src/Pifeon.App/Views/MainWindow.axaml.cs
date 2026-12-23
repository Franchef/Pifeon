using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Pifeon.App.ViewModels;

namespace Pifeon.App.Views;

public partial class MainWindow : Window
{
    private bool _closing;
    private bool _allowClose;

    public MainWindow()
    {
        InitializeComponent();
        Closing += OnClosing;
    }

    private async void ChooseFile_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        try
        {
            IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = vm.Text.FileDialogTitle,
                AllowMultiple = false
            });
            if (files.Count > 0)
                vm.Sender.SourcePath = files[0].TryGetLocalPath() ?? throw new InvalidOperationException(vm.Text.NonLocalFile);
        }
        catch (Exception ex) { vm.Sender.Error = vm.Text.FormatError(ex); }
    }

    private async void ChooseSourceFolder_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        try
        {
            IReadOnlyList<IStorageFolder> folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = vm.Text.SourceFolderDialogTitle,
                AllowMultiple = false
            });
            if (folders.Count > 0)
                vm.Sender.SourcePath = folders[0].TryGetLocalPath() ?? throw new InvalidOperationException(vm.Text.NonLocalFolder);
        }
        catch (Exception ex) { vm.Sender.Error = vm.Text.FormatError(ex); }
    }

    private async void ChooseDestination_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        try
        {
            IReadOnlyList<IStorageFolder> folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = vm.Text.DestinationDialogTitle,
                AllowMultiple = false
            });
            if (folders.Count > 0)
            {
                vm.Receiver.DestinationPath = folders[0].TryGetLocalPath() ?? throw new InvalidOperationException(vm.Text.NonLocalFolder);
                vm.Receiver.OverwriteAcknowledged = false;
            }
        }
        catch (Exception ex) { vm.Receiver.Error = vm.Text.FormatError(ex); }
    }

    private async void CopyCode_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || string.IsNullOrEmpty(vm.Sender.Code)) return;
        try
        {
            if (Clipboard is null) throw new InvalidOperationException(vm.Text.ClipboardUnavailable);
            await Clipboard.SetTextAsync(vm.Sender.Code);
        }
        catch (Exception ex) { vm.Sender.Error = vm.Text.FormatError(ex); }
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose || DataContext is not MainViewModel vm || (!vm.Sender.IsBusy && !vm.Receiver.IsBusy)) return;
        e.Cancel = true;
        if (_closing) return;
        _closing = true;
        await vm.StopAsync();
        _allowClose = true;
        Close();
    }
}
