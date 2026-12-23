using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pifeon.Core.Abstractions;

namespace Pifeon.App.ViewModels;

public partial class ReceiverViewModel : TransferViewModel
{
    private const string CodeAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    public ReceiverViewModel(Func<string?, IPifeonServer> serverFactory, Func<string?> serverUrl)
        : base(serverFactory, serverUrl)
    {
    }

    [ObservableProperty] private string _code = string.Empty;
    [ObservableProperty] private string _destinationPath = string.Empty;
    [ObservableProperty] private bool _overwriteAcknowledged;

    [RelayCommand]
    private async Task ReceiveAsync()
    {
        string normalizedCode = Code.Trim().ToUpperInvariant();
        if (normalizedCode.Length != 10 || normalizedCode.Any(c => !CodeAlphabet.Contains(c)))
        {
            Status = "Check your details";
            Error = "Enter the 10-character pairing code.";
            return;
        }
        if (!Directory.Exists(DestinationPath))
        {
            Status = "Check your details";
            Error = "Choose an existing destination folder.";
            return;
        }
        if (!OverwriteAcknowledged)
        {
            Status = "Check your details";
            Error = "Confirm that existing files may be overwritten.";
            return;
        }

        CancellationToken ct = Begin();
        try
        {
            Status = "Connecting to sender";
            await using IPifeonServer server = ServerFactory(ServerUrl());
            await using IReceiverSession session = await server.JoinSessionHandleAsync(normalizedCode, ct);
            await using IReceiver receiver = await session.GetReceiverAsync(ct);
            Status = "Waiting for file information";
            receiver.OnTransferProgressChanged += ReportProgress;
            await receiver.ConnectAndGetManifestAsync(normalizedCode, ct);
            await receiver.ReceiveToDirectoryAsync(DestinationPath, ct);
            ProgressPercent = 100;
            Status = "Transfer complete";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            Status = "Cancelled";
        }
        catch (OperationCanceledException)
        {
            Status = "Failed";
            Error = "The session timed out or the connection was interrupted. Try again.";
        }
        catch (Exception ex)
        {
            Status = "Failed";
            Error = ex.Message;
        }
        finally
        {
            OverwriteAcknowledged = false;
            End();
        }
    }

    public Task StopAsync() => StopAsync(ReceiveCommand.ExecutionTask);
}
