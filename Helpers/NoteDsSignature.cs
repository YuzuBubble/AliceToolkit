using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AliceToolkit.Models;

namespace AliceToolkit.Helpers;

public static class NoteDsSignature
{
    private const string SimpleAlphabet = "abcdefghijklmnopqrstuvwxyz0123456789";

    public static string Create(NoteSignatureMode mode, string salt, string query, DateTimeOffset timestamp)
    {
        var random = mode == NoteSignatureMode.Ds2
            ? RandomNumberGenerator.GetInt32(100000, 200001).ToString(CultureInfo.InvariantCulture)
            : string.Create(6, 0, static (buffer, _) =>
            {
                foreach (ref var character in buffer)
                {
                    character = SimpleAlphabet[RandomNumberGenerator.GetInt32(SimpleAlphabet.Length)];
                }
            });
        return Format(mode, salt, query, timestamp.ToUnixTimeSeconds(), random);
    }

    public static string Format(NoteSignatureMode mode, string salt, string query, long unixSeconds, string random)
    {
        var time = unixSeconds.ToString(CultureInfo.InvariantCulture);
        var input = mode switch
        {
            NoteSignatureMode.Ds2 => $"salt={salt}&t={time}&r={random}&b=&q={query}",
            NoteSignatureMode.Ds => $"salt={salt}&t={time}&r={random}",
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        var digest = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();
        return $"{time},{random},{digest}";
    }
}
