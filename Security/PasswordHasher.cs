// File: Security/PasswordHasher.cs
using System;
using System.Security.Cryptography;

namespace Brasa.Security;

/// <summary>
/// PBKDF2-HMAC-SHA256 password hashing and constant-time verification helper.
/// </summary>
public static class PasswordHasher
{
    /// <summary>Number of PBKDF2 iterations used when deriving password hashes.</summary>
    public const int Iterations = 100_000;

    /// <summary>Cryptographic salt length in bytes (128-bit).</summary>
    public const int SaltSizeBytes = 16;

    /// <summary>Derived hash length in bytes (256-bit).</summary>
    public const int HashSizeBytes = 32;

    /// <summary>
    /// Generates a fresh random cryptographic salt and derives the PBKDF2-SHA256 hash for <paramref name="password"/>.
    /// </summary>
    public static (string Hash, string Salt) Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        byte[] saltBytes = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        string saltBase64 = Convert.ToBase64String(saltBytes);
        string hashBase64 = HashWithSalt(password, saltBytes);
        return (hashBase64, saltBase64);
    }

    /// <summary>
    /// Derives the deterministic Base64 PBKDF2-SHA256 hash using an existing Base64 salt.
    /// Useful for seed generation and verification.
    /// </summary>
    public static string HashWithSalt(string password, string saltBase64)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(saltBase64);

        byte[] saltBytes = Convert.FromBase64String(saltBase64);
        return HashWithSalt(password, saltBytes);
    }

    /// <summary>
    /// Verifies <paramref name="password"/> against a stored Base64 hash and salt using constant-time comparison.
    /// </summary>
    public static bool Verify(string password, string storedHashBase64, string storedSaltBase64)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(storedHashBase64) ||
            string.IsNullOrWhiteSpace(storedSaltBase64))
        {
            return false;
        }

        try
        {
            byte[] saltBytes = Convert.FromBase64String(storedSaltBase64);
            byte[] storedHashBytes = Convert.FromBase64String(storedHashBase64);

            byte[] computedHashBytes = Rfc2898DeriveBytes.Pbkdf2(
                password,
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                storedHashBytes.Length);

            return CryptographicOperations.FixedTimeEquals(computedHashBytes, storedHashBytes);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string HashWithSalt(string password, byte[] saltBytes)
    {
        byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            password,
            saltBytes,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSizeBytes);

        return Convert.ToBase64String(hashBytes);
    }
}
