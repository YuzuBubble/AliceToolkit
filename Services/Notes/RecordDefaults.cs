using AliceToolkit.Models;

namespace AliceToolkit.Services.Notes;

internal static class RecordDefaults
{
    // Starward GameRecordClientBase ae5fcf9. User overrides take precedence.
    public const string MainlandVersion = "2.119.2";
    private const string OverseasVersion = "4.24.0";

    public static NoteApiParameters Resolve(NoteRegion region, NoteApiParameters input)
    {
        var options = NoteSettingsService.NormalizeParameters(input);
        if (options.Endpoint == NoteEndpoint.Activity)
        {
            if (options.AppVersion.Length == 0)
                options = options with { AppVersion = region == NoteRegion.Mainland ? MainlandVersion : OverseasVersion };
            if (options.Salt.Length == 0 && options.ClientType.Length == 0 && options.SignatureMode == NoteSignatureMode.Ds2)
                options = options with { SignatureMode = NoteSignatureMode.None };
        }
        if (options.AppVersion.Length == 0 ||
            (options.Endpoint == NoteEndpoint.App && options.ClientType.Length == 0) ||
            (options.SignatureMode != NoteSignatureMode.None && (options.Salt.Length == 0 || options.ClientType.Length == 0)))
            throw new ArgumentException("自定义接口参数不完整。可切换至活动接口，选择不签名并清空 Client Type 和 Salt。");
        return options;
    }
}
