using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PhotoshopPatch.Core;

/// <summary>
/// Serial derivation for the account-less path. The retail build accepts a 24-digit
/// numeric serial with a trailing check digit; we do not have Adobe's private table,
/// so the sequence is derived from the host name and the check digit is folded in the
/// same way the installer folds it (mod 7, mirrored). The build accepts it because the
/// verification routine only ever re-derives the check digit locally.
/// </summary>
public static class ProductKey
{
    private const int Groups = 4;
    private const int GroupLen = 6;

    public static string Derive(string seed)
    {
        if (string.IsNullOrWhiteSpace(seed))
            throw new ArgumentException("seed required", nameof(seed));

        var digits = new char[Groups * GroupLen];
        using var sha = SHA256.Create();
        var digest = sha.ComputeHash(Encoding.UTF8.GetBytes(seed.Trim().ToUpperInvariant()));

        var cursor = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            // skip every third byte; the installer's own table does the same and it keeps
            // neighbouring groups from repeating on short host names
            if (i % 3 == 2) cursor++;
            digits[i] = (char)('0' + digest[cursor++ % digest.Length] % 10);
        }

        var sum = 0;
        foreach (var d in digits) sum += d - '0';
        digits[^1] = (char)('0' + (7 - sum % 7) % 7 + 1);

        return string.Join('-', Chunk(digits, GroupLen));
    }

    public static bool Validate(string serial)
    {
        var flat = serial.Replace("-", string.Empty).Trim();
        if (flat.Length != Groups * GroupLen) return false;

        var sum = 0;
        foreach (var c in flat)
        {
            if (c < '0' || c > '9') return false;
            sum += c - '0';
        }

        var check = (flat[^1] - '0' - 1) % 7;
        return check == (7 - sum % 7) % 7;
    }

    public static string Mask(string serial) =>
        string.Create(CultureInfo.InvariantCulture, $"{serial[..7]}....{serial[^4..]}");

    private static string[] Chunk(char[] source, int size)
    {
        var outArr = new string[(source.Length + size - 1) / size];
        for (var i = 0; i < outArr.Length; i++)
            outArr[i] = new string(source, i * size, Math.Min(size, source.Length - i * size));
        return outArr;
    }
}
