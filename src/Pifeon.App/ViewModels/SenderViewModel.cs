using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pifeon.Core.Abstractions;

namespace Pifeon.App.ViewModels;

public partial class SenderViewModel : TransferViewModel
{
    public SenderViewModel(Func<string?, IPifeonServer> serverFactory, Func<string?> serverUrl)
        : base(serverFactory, serverUrl)
    {
    }

    [ObservableProperty] private string _sourcePath = string.Empty;
    [ObservableProperty] private string _code = string.Empty;

    [RelayCommand]
    private async Task SendAsync()
    {
        if (!File.Exists(SourcePath) && !Directory.Exists(SourcePath))
        {
            Status = "Check your selection";
            Error = "Choose an existing file or folder to send.";
            return;
        }

        CancellationToken ct = Begin();
        Code = string.Empty;
        try
        {
            Status = "Creating session";
            await using IPifeonServer server = ServerFactory(ServerUrl());
            await using ISenderSession session = await server.CreateSessionHandleAsync(ct);
            await using ISender sender = await session.GetSenderAsync(ct);
            Code = session.Code;
            Status = "Waiting for receiver";
            sender.OnReceiverJoined += () => OnUiThread(() =>
            {
                if (Status == "Waiting for receiver") Status = "Connected";
            });
            sender.OnTransferProgressChanged += ReportProgress;
            await sender.SendAsync(SourcePath, ct);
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
            Code = string.Empty;
            End();
        }
    }

    public Task StopAsync() => StopAsync(SendCommand.ExecutionTask);
}
