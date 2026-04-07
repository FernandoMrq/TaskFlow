using Isopoh.Cryptography.Argon2;
using TaskManager.Application.Interfaces;

namespace TaskManager.Infrastructure.Security;

/// <summary>
/// Argon2id password hashing via Isopoh (<see cref="Argon2Type.HybridAddressing"/> = Argon2id).
/// </summary>
/// <remarks>
/// <para>
/// <b>Stored format:</b> opaque string produced by Isopoh <c>Argon2.Hash</c> convenience overloads.
/// The encoding is self-describing / PHC-style: it embeds algorithm id (argon2id), Argon2 version v=19,
/// parameters m (memory in KiB), t (time/iteration cost), p (parallelism), salt, and raw tag bytes.
/// </para>
/// <para>
/// <b>Parameters for new hashes:</b> Argon2 version 19; memory <see cref="MemoryCostKib"/> KiB; time cost <see cref="TimeCost"/>;
/// parallelism <see cref="Parallelism"/>; tag length <see cref="HashLengthBytes"/> bytes.
/// Aligned with common OWASP-oriented defaults for interactive login (high memory cost, moderate iterations).
/// </para>
/// <para>
/// <b>Thread-safety:</b> no mutable instance state; safe to register as a singleton.
/// </para>
/// <para>
/// Verification uses the library&apos;s <c>Argon2.Verify</c> which recomputes
/// the hash and compares with a fixed-time comparison on the digest.
/// </para>
/// </remarks>
public sealed class Argon2idPasswordHasher : IPasswordHasher
{
    /// <summary>Time cost (iterations / passes).</summary>
    public const int TimeCost = 3;

    /// <summary>Memory cost in KiB (e.g. 65536 = 64 MiB).</summary>
    public const int MemoryCostKib = 65536;

    /// <summary>Parallelism (lanes).</summary>
    public const int Parallelism = 4;

    /// <summary>Raw Argon2 output length in bytes.</summary>
    public const int HashLengthBytes = 32;

    private static readonly Argon2Type Argon2IdVariant = Argon2Type.HybridAddressing;

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        return Argon2.Hash(
            password,
            TimeCost,
            MemoryCostKib,
            Parallelism,
            Argon2IdVariant,
            HashLengthBytes);
    }

    public bool Verify(string password, string passwordHash)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(passwordHash);
        return Argon2.Verify(passwordHash, password);
    }
}
