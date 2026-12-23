using Pifeon.App.ViewModels;

namespace Pifeon.IntegrationTests;

public sealed class DesktopTransferTests : IClassFixture<DirectTransferServerFixture>
{
    private readonly DirectTransferServerFixture _factory;

    public DesktopTransferTests(DirectTransferServerFixture factory) => _factory = factory;

    [Fact]
    public async Task ViewModels_TransferFolderThroughRealServerAndDirectConnection()
    {
        string root = Path.Combine(Path.GetTempPath(), $"pifeon_desktop_{Guid.NewGuid():N}");
        string source = Path.Combine(root, "source");
        string destination = Path.Combine(root, "destination");
        Directory.CreateDirectory(Path.Combine(source, "nested"));
        Directory.CreateDirectory(destination);
        try
        {
            CancellationToken testToken = TestContext.Current.CancellationToken;
            byte[] data = [1, 2, 3, 4, 5];
            await File.WriteAllBytesAsync(Path.Combine(source, "nested", "file.bin"), data, testToken);
            await File.WriteAllBytesAsync(Path.Combine(source, "empty.txt"), [], testToken);
            using HttpClient client = _factory.CreateClient();
            var serverUrl = new UriBuilder(client.BaseAddress!) { Scheme = "ws" }.Uri.ToString();
            var sender = new MainViewModel { ServerUrl = serverUrl };
            var receiver = new MainViewModel { ServerUrl = serverUrl };
            sender.Sender.SourcePath = source;
            receiver.Receiver.DestinationPath = destination;
            receiver.Receiver.OverwriteAcknowledged = true;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(testToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));

            Task send = sender.Sender.SendCommand.ExecuteAsync(null);
            try
            {
                while (string.IsNullOrEmpty(sender.Sender.Code) && !send.IsCompleted)
                    await Task.Delay(10, timeout.Token);
                Assert.False(string.IsNullOrEmpty(sender.Sender.Code), sender.Sender.Error);
                receiver.Receiver.Code = sender.Sender.Code;
                Task receive = receiver.Receiver.ReceiveCommand.ExecuteAsync(null);
                await Task.WhenAll(send, receive).WaitAsync(timeout.Token);
            }
            finally
            {
                await Task.WhenAll(sender.StopAsync(), receiver.StopAsync());
            }

            Assert.Equal("Transfer complete", sender.Sender.Status);
            Assert.Equal("Transfer complete", receiver.Receiver.Status);
            Assert.Equal(data, await File.ReadAllBytesAsync(Path.Combine(destination, "nested", "file.bin"), testToken));
            Assert.Empty(await File.ReadAllBytesAsync(Path.Combine(destination, "empty.txt"), testToken));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
