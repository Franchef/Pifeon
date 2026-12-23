using CommunityToolkit.Mvvm.ComponentModel;
using Pifeon.Core;
using Pifeon.Core.Abstractions;

namespace Pifeon.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _serverUrl = string.Empty;

    public SenderViewModel Sender { get; }
    public ReceiverViewModel Receiver { get; }

    public MainViewModel() : this(url => new PifeonServer(customUrl: url))
    {
    }

    public MainViewModel(Func<string?, IPifeonServer> serverFactory)
    {
        Sender = new SenderViewModel(serverFactory, () => ServerUrl);
        Receiver = new ReceiverViewModel(serverFactory, () => ServerUrl);
    }

    public async Task StopAsync()
    {
        await Task.WhenAll(Sender.StopAsync(), Receiver.StopAsync());
    }
}
