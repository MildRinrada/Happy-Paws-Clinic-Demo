using System.Security.Cryptography;

namespace HappyPaws.Domain.Common;

/// <summary>
/// Generates the contract's prefixed identifiers — <c>usr_8fA2</c>, <c>stf_204</c>,
/// <c>apt_24810</c>.
/// <para>
/// The body is time-ordered: the first 48 bits are a millisecond timestamp, the rest is random.
/// That keeps inserts appending to the right of the index instead of scattering across it, and it
/// makes the id itself a usable tiebreaker for cursor pagination.
/// </para>
/// <para>
/// Prefixes are visible in URLs and logs, which is the point — a support ticket quoting
/// <c>pet_...</c> is unambiguous in a way a bare UUID is not. They carry no secret: the random
/// tail is what makes an id unguessable.
/// </para>
/// </summary>
public static class EntityId
{
    /// <summary>Crockford base32 — no I, L, O or U, so ids cannot be misread aloud or in print.</summary>
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public const string User = "usr";
    public const string Staff = "stf";
    public const string Customer = "cus";
    public const string Session = "ses";
    public const string Role = "rol";
    public const string Branch = "brn";
    public const string Pet = "pet";
    public const string Ownership = "own";
    public const string Service = "svc";
    public const string Shift = "shf";
    public const string Appointment = "apt";
    public const string Hold = "hold";
    public const string QueueTicket = "tkt";
    public const string Allergy = "alg";
    public const string AuditEntry = "aud";

    public const string Holiday = "hol";
    public const string Contact = "cct";
    public const string Article = "art";
    public const string TimeOff = "tof";

    public const string PhoneVerification = "otp";
    public const string PasswordReset = "pwr";

    /// <summary>A waiting-room screen and its token (<c>docs/contract-extensions.md § 30</c>).</summary>
    public const string QueueDisplay = "dsp";

    public static string New(string prefix)
    {
        Span<byte> buffer = stackalloc byte[16];

        var timestamp = (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        for (var i = 5; i >= 0; i--)
        {
            buffer[i] = (byte)(timestamp & 0xFF);
            timestamp >>= 8;
        }

        RandomNumberGenerator.Fill(buffer[6..]);

        return string.Concat(prefix, "_", Encode(buffer));
    }

    private static string Encode(ReadOnlySpan<byte> bytes)
    {
        Span<char> chars = stackalloc char[26];
        var bitBuffer = 0;
        var bitCount = 0;
        var index = 0;

        foreach (var b in bytes)
        {
            bitBuffer = (bitBuffer << 8) | b;
            bitCount += 8;

            while (bitCount >= 5)
            {
                bitCount -= 5;
                chars[index++] = Alphabet[(bitBuffer >> bitCount) & 0x1F];
            }
        }

        if (bitCount > 0)
        {
            chars[index++] = Alphabet[(bitBuffer << (5 - bitCount)) & 0x1F];
        }

        return new string(chars[..index]);
    }
}
