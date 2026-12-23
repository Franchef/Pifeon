using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pifeon.App.Resources;
using Pifeon.Core.Abstractions;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Pifeon.App.ViewModels;

[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable",
    Justification = "The cancellation source is disposed when the transfer finishes.")]
public abstract partial class TransferViewModel : ObservableObject
{
    private CancellationTokenSource? _cancellation;
    private SynchronizationContext? _context;
    private int _operationId;
    private long _lastProgressTimestamp;

    protected TransferViewModel(Func<string?, IPifeonServer> serverFactory, Func<string?> serverUrl, AppStrings? text)
    {
        ServerFactory = serverFactory;
        ServerUrl = serverUrl;
        Text = text ?? new AppStrings();
        Status = Text.Ready;
    }

    protected Func<string?, IPifeonServer> ServerFactory { get; }
    protected Func<string?> ServerUrl { get; }
    protected AppStrings Text { get; }

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _status = string.Empty;
    [ObservableProperty] private string _error = string.Empty;
    [ObservableProperty] private string _currentFile = string.Empty;
    [ObservableProperty] private string _progressText = string.Empty;
    [ObservableProperty] private double _progressPercent;
    [ObservableProperty] private string _fileProgressText = string.Empty;
    [ObservableProperty] private double _fileProgressPercent;

    protected CancellationToken Begin()
    {
        _context = SynchronizationContext.Current;
        _operationId++;
        Interlocked.Exchange(ref _lastProgressTimestamp, 0);
        _cancellation = new CancellationTokenSource();
        IsBusy = true;
        Error = string.Empty;
        CurrentFile = string.Empty;
        ProgressText = string.Empty;
        ProgressPercent = 0;
        FileProgressText = string.Empty;
        FileProgressPercent = 0;
        return _cancellation.Token;
    }

    protected void End()
    {
        IsBusy = false;
        _cancellation?.Dispose();
        _cancellation = null;
    }

    protected void OnUiThread(Action action)
    {
        int operationId = _operationId;
        if (_context is null || SynchronizationContext.Current == _context)
        {
            if (IsBusy && operationId == _operationId) action();
        }
        else
        {
            _context.Post(_ => { if (IsBusy && operationId == _operationId) action(); }, null);
        }
    }

    protected void ReportProgress(TransferProgress progress)
    {
        long now = Stopwatch.GetTimestamp();
        long previous = Interlocked.Read(ref _lastProgressTimestamp);
        if (!progress.IsTransferCompleted && previous != 0 &&
            Stopwatch.GetElapsedTime(previous, now) < TimeSpan.FromMilliseconds(100))
            return;
        Interlocked.Exchange(ref _lastProgressTimestamp, now);

        OnUiThread(() =>
        {
            Status = Text.Transferring;
            CurrentFile = progress.TotalFiles == 0
                ? Text.NoFiles
                : Text.FormatFileProgress(progress.FileIndex, progress.TotalFiles, progress.RelativePath);
            ProgressText = Text.FormatBytesProgress(progress.TotalBytesTransferred, progress.TotalSizeBytes);
            ProgressPercent = progress.TotalSizeBytes == 0
                ? (progress.IsTransferCompleted ? 100 : 0)
                : Math.Clamp(100d * progress.TotalBytesTransferred / progress.TotalSizeBytes, 0, 100);
            FileProgressText = Text.FormatBytesProgress(progress.FileBytesTransferred, progress.FileSizeBytes);
            FileProgressPercent = progress.FileSizeBytes == 0
                ? (progress.IsFileCompleted ? 100 : 0)
                : Math.Clamp(100d * progress.FileBytesTransferred / progress.FileSizeBytes, 0, 100);
        });
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        if (_cancellation is { } cancellation)
            await cancellation.CancelAsync();
    }

    protected async Task StopAsync(Task? operation)
    {
        await CancelAsync();
        if (operation is not null)
        {
            await operation;
        }
    }
}
