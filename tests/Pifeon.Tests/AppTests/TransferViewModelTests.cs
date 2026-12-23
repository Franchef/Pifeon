using Moq;
using System.Globalization;
using Pifeon.App.Resources;
using Pifeon.App.ViewModels;
using Pifeon.Core.Abstractions;

namespace Pifeon.Tests.AppTests;

public sealed class TransferViewModelTests
{
    private static readonly AppStrings English = new(CultureInfo.GetCultureInfo("en"));

    [Fact]
    public async Task Receive_RejectsInvalidCodeAndUnconfirmedOverwrite()
    {
        var server = new Mock<IPifeonServer>(MockBehavior.Strict);
        var vm = new ReceiverViewModel(_ => server.Object, () => null, English)
        {
            Code = "invalid",
            DestinationPath = Path.GetTempPath()
        };

        await vm.ReceiveCommand.ExecuteAsync(null);
        Assert.Contains("10-character", vm.Error);

        vm.Code = "23456789AB";
        await vm.ReceiveCommand.ExecuteAsync(null);
        Assert.Contains("overwritten", vm.Error);
        server.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Receive_NormalizesCodeAndReadsManifestBeforeWriting()
    {
        var calls = new List<string>();
        var receiver = new Mock<IReceiver>();
        var session = new Mock<IReceiverSession>();
        var server = new Mock<IPifeonServer>();
        var manifest = new TransferManifest(0, 0, []);
        server.Setup(s => s.JoinSessionHandleAsync("23456789AB", It.IsAny<CancellationToken>()))
            .ReturnsAsync(session.Object);
        session.Setup(s => s.GetReceiverAsync(It.IsAny<CancellationToken>())).ReturnsAsync(receiver.Object);
        receiver.Setup(r => r.ConnectAndGetManifestAsync("23456789AB", It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("manifest"))
            .ReturnsAsync(manifest);
        receiver.Setup(r => r.ReceiveToDirectoryAsync(Path.GetTempPath(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("receive"))
            .Returns(Task.CompletedTask);
        var vm = new ReceiverViewModel(_ => server.Object, () => null, English)
        {
            Code = " 23456789ab ",
            DestinationPath = Path.GetTempPath(),
            OverwriteAcknowledged = true
        };

        await vm.ReceiveCommand.ExecuteAsync(null);

        Assert.Collection(calls, call => Assert.Equal("manifest", call), call => Assert.Equal("receive", call));
        Assert.Equal("Transfer complete", vm.Status);
        Assert.Equal(100, vm.ProgressPercent);
        Assert.False(vm.IsBusy);
        receiver.Verify(r => r.DisposeAsync(), Times.Once);
        session.Verify(s => s.DisposeAsync(), Times.Once);
        server.Verify(s => s.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task Send_DisplaysCodeAndProgressThenCancelsAndDisposes()
    {
        var sender = new Mock<ISender>();
        var session = new Mock<ISenderSession>();
        var server = new Mock<IPifeonServer>();
        session.SetupGet(s => s.Code).Returns("23456789AB");
        session.Setup(s => s.GetSenderAsync(It.IsAny<CancellationToken>())).ReturnsAsync(sender.Object);
        server.Setup(s => s.CreateSessionHandleAsync(It.IsAny<CancellationToken>())).ReturnsAsync(session.Object);
        sender.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken ct) => Task.Delay(Timeout.InfiniteTimeSpan, ct));
        var vm = new SenderViewModel(_ => server.Object, () => null, English) { SourcePath = Path.GetTempPath() };

        Task operation = vm.SendCommand.ExecuteAsync(null);
        Assert.True(vm.IsBusy);
        Assert.Equal("23456789AB", vm.Code);
        RaiseProgress(sender, new TransferProgress(1, 2, "one.txt", 5, 10, 5, 20, false, false));
        Assert.Equal(25, vm.ProgressPercent);
        Assert.Equal(50, vm.FileProgressPercent);
        RaiseProgress(sender, new TransferProgress(2, 2, "two.txt", 10, 10, 20, 20, true, true));
        Assert.Equal(100, vm.ProgressPercent);
        Assert.Equal(100, vm.FileProgressPercent);

        await vm.CancelCommand.ExecuteAsync(null);
        await operation;

        Assert.Equal("Cancelled", vm.Status);
        Assert.Empty(vm.Code);
        Assert.False(vm.IsBusy);
        sender.Verify(s => s.DisposeAsync(), Times.Once);
        session.Verify(s => s.DisposeAsync(), Times.Once);
        server.Verify(s => s.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task Receive_ShowsConnectionErrors()
    {
        var server = new Mock<IPifeonServer>();
        server.Setup(s => s.JoinSessionHandleAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Session expired"));
        var vm = new ReceiverViewModel(_ => server.Object, () => null, English)
        {
            Code = "23456789AB",
            DestinationPath = Path.GetTempPath(),
            OverwriteAcknowledged = true
        };

        await vm.ReceiveCommand.ExecuteAsync(null);

        Assert.Equal("Failed", vm.Status);
        Assert.Equal("Error: Session expired", vm.Error);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Stop_CancelsPendingConnectionAndDisposesResources()
    {
        var session = new Mock<IReceiverSession>();
        var server = new Mock<IPifeonServer>();
        server.Setup(s => s.JoinSessionHandleAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(session.Object);
        session.Setup(s => s.GetReceiverAsync(It.IsAny<CancellationToken>()))
            .Returns(async (CancellationToken ct) =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                throw new InvalidOperationException("The delay should have been cancelled.");
            });
        var vm = new ReceiverViewModel(_ => server.Object, () => null, English)
        {
            Code = "23456789AB",
            DestinationPath = Path.GetTempPath(),
            OverwriteAcknowledged = true
        };

        Task operation = vm.ReceiveCommand.ExecuteAsync(null);
        Assert.True(vm.IsBusy);
        await vm.StopAsync();
        await operation;

        Assert.Equal("Cancelled", vm.Status);
        Assert.False(vm.IsBusy);
        session.Verify(s => s.DisposeAsync(), Times.Once);
        server.Verify(s => s.DisposeAsync(), Times.Once);
    }

    private static void RaiseProgress(Mock<ISender> sender, TransferProgress progress) =>
        sender.Raise(s => s.OnTransferProgressChanged += null, progress);
}
