using System.Security.Cryptography;

namespace Hms.Api.Security;

/// <summary>
/// Patient access codes are printed on the admission slip. They use letters and digits that
/// can't be mistaken for each other when read aloud or typed from paper.
/// </summary>
public static class AccessCodes
{
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public static string Generate()
    {
        Span<char> chars = stackalloc char[8];
        for (var i = 0; i < chars.Length; i++) chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return $"{chars[..4]}-{chars[4..]}";
    }

    /// <summary>Accepts the code with or without the dash, any case, with stray spaces.</summary>
    public static string Normalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return "";
        var compact = new string(code.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
        return compact.Length == 8 ? $"{compact[..4]}-{compact[4..]}" : compact;
    }
}
