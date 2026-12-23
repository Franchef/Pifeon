using System.Collections;
using System.Globalization;
using System.Resources;
using Moq;
using Pifeon.App.Resources;
using Pifeon.App.ViewModels;
using Pifeon.Core.Abstractions;
using Pifeon.Core.Exceptions;

namespace Pifeon.Tests.AppTests;

public sealed class LocalizationTests
{
    [Theory]
    [InlineData("it-IT", "Invia", "Ricevi")]
    [InlineData("it-CH", "Invia", "Ricevi")]
    [InlineData("en-US", "Send", "Receive")]
    [InlineData("fr-FR", "Send", "Receive")]
    [InlineData("", "Send", "Receive")]
    public void Text_UsesSupportedLanguageOrEnglishFallback(string systemLanguage, string send, string receive)
    {
        var text = new AppStrings(CultureInfo.GetCultureInfo(systemLanguage));

        Assert.Equal(send, text.Send);
        Assert.Equal(receive, text.Receive);
    }

    [Theory]
    [InlineData("it-IT", "Invia")]
    [InlineData("fr-FR", "Send")]
    public void MainViewModel_UsesCurrentSystemUiCulture(string systemLanguage, string send)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(systemLanguage);
            var vm = new MainViewModel(_ => Mock.Of<IPifeonServer>());
            Assert.Equal(send, vm.Text.Send);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public async Task Receiver_UsesItalianForValidationAndKnownErrors()
    {
        var text = new AppStrings(CultureInfo.GetCultureInfo("it-CH"));
        var server = new Mock<IPifeonServer>();
        server.Setup(s => s.JoinSessionHandleAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SessionNotFoundException("23456789AB"));
        var vm = new ReceiverViewModel(_ => server.Object, () => null, text)
        {
            DestinationPath = Path.GetTempPath()
        };
        Assert.Equal("Pronto", vm.Status);

        await vm.ReceiveCommand.ExecuteAsync(null);
        Assert.Equal("Controlla i dati inseriti", vm.Status);
        Assert.Equal("Inserisci il codice di associazione di 10 caratteri.", vm.Error);

        vm.Code = "23456789AB";
        vm.OverwriteAcknowledged = true;
        await vm.ReceiveCommand.ExecuteAsync(null);
        Assert.Equal("Non riuscito", vm.Status);
        Assert.Equal("Il codice di associazione non è valido o è scaduto.", vm.Error);
        Assert.Equal("1.234 / 5.678 byte", text.FormatBytesProgress(1234, 5678));
    }

    [Fact]
    public void ItalianResources_ContainEveryEnglishResource()
    {
        var manager = new ResourceManager("Pifeon.App.Resources.Strings", typeof(AppStrings).Assembly);
        try
        {
            ResourceSet english = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
            ResourceSet italian = manager.GetResourceSet(CultureInfo.GetCultureInfo("it"), true, false)!;
            string[] englishKeys = english.Cast<DictionaryEntry>().Select(entry => (string)entry.Key).Order().ToArray();
            string[] italianKeys = italian.Cast<DictionaryEntry>().Select(entry => (string)entry.Key).Order().ToArray();

            Assert.NotEmpty(englishKeys);
            Assert.Equal(englishKeys, italianKeys);
            Assert.All(italian.Cast<DictionaryEntry>(), entry => Assert.False(string.IsNullOrWhiteSpace((string?)entry.Value)));
        }
        finally
        {
            manager.ReleaseAllResources();
        }
    }
}
