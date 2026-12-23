using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pifeon.App.Resources;
using Pifeon.Core.Abstractions;

namespace Pifeon.App.ViewModels;

public partial class SenderViewModel : TransferViewModel
{
    public SenderViewModel(Func<string?, IPifeonServer> serverFactory, Func<string?> serverUrl, AppStrings? text = null)
        : base(serverFactory, serverUrl, text)
    {
    }

    [ObservableProperty] private string _sourcePath = string.Empty;
    [ObservableProperty] private string _code = string.Empty;

    [RelayCommand]
    private async Task SendAsync()
    {
        if (!File.Exists(SourcePath) && !Directory.Exists(SourcePath))
        {
            Status = Text.CheckSelection;
            Error = Text.ChooseExistingSource;
            return;
        }

        CancellationToken ct = Begin();
        Code = string.Empty;
        try
        {
            Status = Text.CreatingSession;
            await using IPifeonServer server = ServerFactory(ServerUrl());
            await using ISenderSession session = await server.CreateSessionHandleAsync(ct);
            await using ISender sender = await session.GetSenderAsync(ct);
            Code = session.Code;
            Status = Text.WaitingForReceiver;
            sender.OnReceiverJoined += () => OnUiThread(() =>
            {
                if (Status == Text.WaitingForReceiver) Status = Text.Connected;
            });
            sender.OnTransferProgressChanged += ReportProgress;
            await sender.SendAsync(SourcePath, ct);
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
            Code = string.Empty;
            End();
        }
    }

    public Task StopAsync() => StopAsync(SendCommand.ExecutionTask);
}
