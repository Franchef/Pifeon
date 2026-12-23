using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pifeon.App.Resources;
using Pifeon.Core.Abstractions;

namespace Pifeon.App.ViewModels;

public partial class ReceiverViewModel : TransferViewModel
{
    private const string CodeAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    public ReceiverViewModel(Func<string?, IPifeonServer> serverFactory, Func<string?> serverUrl, AppStrings? text = null)
        : base(serverFactory, serverUrl, text)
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
            Status = Text.CheckDetails;
            Error = Text.InvalidCode;
            return;
        }
        if (!Directory.Exists(DestinationPath))
        {
            Status = Text.CheckDetails;
            Error = Text.ChooseExistingDestination;
            return;
        }
        if (!OverwriteAcknowledged)
        {
            Status = Text.CheckDetails;
            Error = Text.ConfirmOverwrite;
            return;
        }

        CancellationToken ct = Begin();
        try
        {
            Status = Text.ConnectingToSender;
            await using IPifeonServer server = ServerFactory(ServerUrl());
            await using IReceiverSession session = await server.JoinSessionHandleAsync(normalizedCode, ct);
            await using IReceiver receiver = await session.GetReceiverAsync(ct);
            Status = Text.WaitingForFileInfo;
            receiver.OnTransferProgressChanged += ReportProgress;
            await receiver.ConnectAndGetManifestAsync(normalizedCode, ct);
            await receiver.ReceiveToDirectoryAsync(DestinationPath, ct);
            ProgressPercent = 100;
            Status = Text.TransferComplete;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            Status = Text.Cancelled;
        }
        catch (OperationCanceledException)
        {
            Status = Text.Failed;
            Error = Text.Interrupted;
        }
        catch (Exception ex)
        {
            Status = Text.Failed;
            Error = Text.FormatError(ex);
        }
        finally
        {
            OverwriteAcknowledged = false;
            End();
        }
    }

    public Task StopAsync() => StopAsync(ReceiveCommand.ExecutionTask);
}
