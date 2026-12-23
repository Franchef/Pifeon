using System.Globalization;
using System.Resources;
using Pifeon.Core.Exceptions;

namespace Pifeon.App.Resources;

public sealed class AppStrings
{
    private static readonly ResourceManager Resources = new("Pifeon.App.Resources.Strings", typeof(AppStrings).Assembly);
    private readonly CultureInfo _culture;

    public AppStrings(CultureInfo? systemCulture = null)
    {
        systemCulture ??= CultureInfo.CurrentUICulture;
        _culture = CultureInfo.GetCultureInfo(
            string.Equals(systemCulture.TwoLetterISOLanguageName, "it", StringComparison.OrdinalIgnoreCase) ? "it" : "en");
    }

    private string Get(string name) =>
        Resources.GetString(name, _culture) ?? throw new MissingManifestResourceException($"Missing UI resource: {name}");

    public string Tagline => Get(nameof(Tagline));
    public string ServerSettings => Get(nameof(ServerSettings));
    public string ServerUrl => Get(nameof(ServerUrl));
    public string ServerUrlPlaceholder => Get(nameof(ServerUrlPlaceholder));
    public string ServerUrlAccessibleName => Get(nameof(ServerUrlAccessibleName));
    public string ServerHint => Get(nameof(ServerHint));
    public string Send => Get(nameof(Send));
    public string SendTitle => Get(nameof(SendTitle));
    public string SendDescription => Get(nameof(SendDescription));
    public string Source => Get(nameof(Source));
    public string SourcePlaceholder => Get(nameof(SourcePlaceholder));
    public string SourceAccessibleName => Get(nameof(SourceAccessibleName));
    public string ChooseFile => Get(nameof(ChooseFile));
    public string ChooseFolder => Get(nameof(ChooseFolder));
    public string CreateSessionAndSend => Get(nameof(CreateSessionAndSend));
    public string Cancel => Get(nameof(Cancel));
    public string PairingCode => Get(nameof(PairingCode));
    public string CopyCode => Get(nameof(CopyCode));
    public string PairingHint => Get(nameof(PairingHint));
    public string Receive => Get(nameof(Receive));
    public string ReceiveTitle => Get(nameof(ReceiveTitle));
    public string ReceiveDescription => Get(nameof(ReceiveDescription));
    public string CodePlaceholder => Get(nameof(CodePlaceholder));
    public string DestinationFolder => Get(nameof(DestinationFolder));
    public string DestinationPlaceholder => Get(nameof(DestinationPlaceholder));
    public string ChooseDestination => Get(nameof(ChooseDestination));
    public string OverwriteWarning => Get(nameof(OverwriteWarning));
    public string PartialFilesWarning => Get(nameof(PartialFilesWarning));
    public string ConnectAndReceive => Get(nameof(ConnectAndReceive));
    public string NetworkHint => Get(nameof(NetworkHint));
    public string FileDialogTitle => Get(nameof(FileDialogTitle));
    public string SourceFolderDialogTitle => Get(nameof(SourceFolderDialogTitle));
    public string DestinationDialogTitle => Get(nameof(DestinationDialogTitle));
    public string NonLocalFile => Get(nameof(NonLocalFile));
    public string NonLocalFolder => Get(nameof(NonLocalFolder));
    public string ClipboardUnavailable => Get(nameof(ClipboardUnavailable));
    public string Ready => Get(nameof(Ready));
    public string Transferring => Get(nameof(Transferring));
    public string NoFiles => Get(nameof(NoFiles));
    public string CheckSelection => Get(nameof(CheckSelection));
    public string ChooseExistingSource => Get(nameof(ChooseExistingSource));
    public string CreatingSession => Get(nameof(CreatingSession));
    public string WaitingForReceiver => Get(nameof(WaitingForReceiver));
    public string Connected => Get(nameof(Connected));
    public string TransferComplete => Get(nameof(TransferComplete));
    public string Cancelled => Get(nameof(Cancelled));
    public string Failed => Get(nameof(Failed));
    public string Interrupted => Get(nameof(Interrupted));
    public string CheckDetails => Get(nameof(CheckDetails));
    public string InvalidCode => Get(nameof(InvalidCode));
    public string ChooseExistingDestination => Get(nameof(ChooseExistingDestination));
    public string ConfirmOverwrite => Get(nameof(ConfirmOverwrite));
    public string ConnectingToSender => Get(nameof(ConnectingToSender));
    public string WaitingForFileInfo => Get(nameof(WaitingForFileInfo));

    public string FormatFileProgress(int index, int total, string path) =>
        string.Format(_culture, Get("FileProgress"), index, total, path);

    public string FormatBytesProgress(long transferred, long total) =>
        string.Format(_culture, Get("BytesProgress"), transferred, total);

    public string FormatError(Exception exception) => exception switch
    {
        SessionNotFoundException => Get("SessionNotFound"),
        CreateSessionRateLimitedException => Get("RateLimited"),
        _ => string.Format(_culture, Get("ErrorDetails"), exception.Message)
    };
}
