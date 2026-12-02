using System.Security.Cryptography;

namespace Jiper.SemanticIds;

/// <summary>Rules for the parts of a semantic ID, shared by the base type, the generator's checks and integrations.</summary>
public static class SemanticIdFormat
{
    /// <summary>The default separator between the prefix and the local part, as RavenDB uses it.</summary>
    public const char DefaultSeparator = '/';

    /// <summary>Returns why <paramref name="prefix"/> is not a valid prefix, or <see langword="null"/> when it is.</summary>
    public static string? ValidatePrefix(string? prefix, char separator)
    {
        if (string.IsNullOrEmpty(prefix))
        {
            return "The prefix must not be empty.";
        }

        if (prefix.Contains(separator, StringComparison.Ordinal))
        {
            return $"The prefix '{prefix}' must not contain the separator '{separator}'.";
        }

        return HasWhiteSpaceOrControl(prefix) ? $"The prefix '{prefix}' must not contain white space." : null;
    }

    /// <summary>Returns why <paramref name="localId"/> is not a valid local part, or <see langword="null"/> when it is.</summary>
    public static string? ValidateLocalId(ReadOnlySpan<char> localId, char separator)
    {
        if (localId.IsEmpty)
        {
            return "The local part of the ID must not be empty.";
        }

        if (localId.Contains(separator))
        {
            return $"The local part '{localId}' must not contain the separator '{separator}'.";
        }

        return HasWhiteSpaceOrControl(localId) ? $"The local part '{localId}' must not contain white space." : null;
    }

    /// <summary>A new time-ordered local part: a version 7 GUID as 32 lowercase hex digits.</summary>
    public static string NewSortableLocalId() => CreateVersion7Guid().ToString("N");

    private static bool HasWhiteSpaceOrControl(ReadOnlySpan<char> value)
    {
        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                return true;
            }
        }

        return false;
    }

#if NET9_0_OR_GREATER
    private static Guid CreateVersion7Guid() => Guid.CreateVersion7();
#else
    // .NET 8 has no Guid.CreateVersion7: 48 bits of Unix milliseconds, then random bits with the version and variant set
    private static Guid CreateVersion7Guid()
    {
        Span<byte> bytes = stackalloc byte[16];
        RandomNumberGenerator.Fill(bytes);
        var milliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        for (var i = 0; i < 6; i++)
        {
            bytes[i] = (byte)(milliseconds >> (8 * (5 - i)));
        }

        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x70);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes, bigEndian: true);
    }
#endif
}
