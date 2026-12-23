using CommunityToolkit.Mvvm.ComponentModel;
using Pifeon.App.Resources;
using Pifeon.Core;
using Pifeon.Core.Abstractions;

namespace Pifeon.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _serverUrl = string.Empty;

    public SenderViewModel Sender { get; }
    public ReceiverViewModel Receiver { get; }
    public AppStrings Text { get; }

    public MainViewModel() : this(url => new PifeonServer(customUrl: url))
    {
    }

    public MainViewModel(Func<string?, IPifeonServer> serverFactory, AppStrings? text = null)
    {
        Text = text ?? new AppStrings();
        Sender = new SenderViewModel(serverFactory, () => ServerUrl, Text);
        Receiver = new ReceiverViewModel(serverFactory, () => ServerUrl, Text);
    }

    public async Task StopAsync()
    {
        await Task.WhenAll(Sender.StopAsync(), Receiver.StopAsync());
    }
}
