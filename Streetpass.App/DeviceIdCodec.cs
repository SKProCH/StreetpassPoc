using System.Security.Cryptography;

namespace Streetpass.App;

public static class DeviceIdCodec
{
    public const int PrefixLength = 9;
    public const int SuffixLength = 4;
    public const int TotalLength = PrefixLength + SuffixLength;
    public const int ByteLength = 8;

    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const ulong MaxPrefixValue = 101_559_956_668_416UL; // 36^9

    public static bool IsPrefixChar(char c)
    {
        return (c >= '0' && c <= '9') ||
               (c >= 'A' && c <= 'Z') ||
               (c >= 'a' && c <= 'z');
    }

    public static string FilterPrefix(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        Span<char> buffer = stackalloc char[PrefixLength];
        var len = 0;
        foreach (var ch in value)
        {
            if (!IsPrefixChar(ch))
                continue;

            buffer[len++] = char.ToUpperInvariant(ch);
            if (len == PrefixLength)
                break;
        }

        return new string(buffer[..len]);
    }

    public static string GenerateRandomPrefix(int length = PrefixLength)
    {
        if (length <= 0)
            return "";

        Span<char> buffer = stackalloc char[length];
        for (var i = 0; i < length; i++)
            buffer[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return new string(buffer);
    }

    public static string GenerateRandomId(string? existingSuffix = null)
    {
        var suffix = existingSuffix is { Length: SuffixLength } && existingSuffix.All(Uri.IsHexDigit)
            ? existingSuffix.ToUpperInvariant()
            : Convert.ToHexString(RandomNumberGenerator.GetBytes(2));
        return GenerateRandomPrefix() + suffix;
    }

    public static bool IsValid(string? id)
    {
        if (id is not { Length: TotalLength })
            return false;

        for (var i = 0; i < PrefixLength; i++)
            if (!IsPrefixChar(id[i]))
                return false;

        for (var i = PrefixLength; i < TotalLength; i++)
            if (!Uri.IsHexDigit(id[i]))
                return false;

        return true;
    }

    public static void Encode(string id, Span<byte> destination)
    {
        if (destination.Length < ByteLength)
            throw new ArgumentException("Destination buffer is too small.", nameof(destination));
        if (!IsValid(id))
            throw new ArgumentException("Invalid device ID.", nameof(id));

        ulong value = 0;
        for (var i = 0; i < PrefixLength; i++)
        {
            var c = char.ToUpperInvariant(id[i]);
            var digit = c <= '9' ? (ulong)(c - '0') : (ulong)(c - 'A' + 10);
            value = value * 36 + digit;
        }

        for (var i = 5; i >= 0; i--)
        {
            destination[i] = (byte)(value & 0xFF);
            value >>= 8;
        }

        Convert.FromHexString(id.AsSpan(PrefixLength, SuffixLength), destination.Slice(6, 2), out _, out _);
    }

    public static bool TryDecode(ReadOnlySpan<byte> bytes, out string id)
    {
        if (bytes.Length != ByteLength)
        {
            id = "";
            return false;
        }

        ulong value = 0;
        for (var i = 0; i < 6; i++)
            value = (value << 8) | bytes[i];

        if (value >= MaxPrefixValue)
        {
            id = "";
            return false;
        }

        Span<char> chars = stackalloc char[TotalLength];
        for (var i = PrefixLength - 1; i >= 0; i--)
        {
            chars[i] = Alphabet[(int)(value % 36)];
            value /= 36;
        }

        var suffix = Convert.ToHexString(bytes.Slice(6, 2));
        suffix.AsSpan().CopyTo(chars[PrefixLength..]);
        id = new string(chars);
        return true;
    }

    public static string Format(string id)
    {
        return IsValid(id) ? $"{id[..PrefixLength]}-{id[PrefixLength..]}" : id;
    }
}